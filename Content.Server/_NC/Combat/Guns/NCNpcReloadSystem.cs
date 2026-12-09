// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Content.Server.Weapons.Ranged.Systems;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.Inventory;
using Content.Shared.Storage;
using Content.Shared.Weapons.Ranged;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Events;
using Content.Shared.Weapons.Ranged.Systems;
using Content.Shared.Whitelist;

namespace Content.Server._NC.Combat.Guns;

/// <summary>
/// Lets NPCs reload the gun in their hands from what they carry: a fresh magazine swapped in for the empty one
/// (which drops to the floor), or rounds from loose cartridges, ammunition boxes and speedloaders pushed into a tube
/// or a revolver cylinder after the spent casings come out. Driven by <see cref="NCCanReloadPrecondition"/> and
/// <see cref="NCReloadGunOperator"/>.
/// </summary>
public sealed partial class NCNpcReloadSystem : EntitySystem
{
    /// <summary>How deep into bags and pouches an NPC looks for ammunition.</summary>
    private const int SearchDepth = 2;

    /// <summary>Rounds pushed in one at a time are capped so a reload always ends.</summary>
    private const int MaxRounds = 64;

    private static readonly TimeSpan MagazineTime = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan SpeedloaderTime = TimeSpan.FromSeconds(1.5);
    private static readonly TimeSpan RoundTime = TimeSpan.FromSeconds(0.4);
    private static readonly TimeSpan MaxRoundsTime = TimeSpan.FromSeconds(4);

    [Dependency] private GunSystem _gun = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private ItemSlotsSystem _itemSlots = default!;
    [Dependency] private EntityWhitelistSystem _whitelist = default!;

    /// <summary>The gun the NPC holds, when it is one that can be reloaded by hand and is empty.</summary>
    public bool TryGetEmptyGun(EntityUid npc, out EntityUid gun)
    {
        gun = default;
        if (!_gun.TryGetGun(npc, out var held) || held.Owner == npc || GetAmmo(held) > 0)
            return false;

        gun = held;
        return IsMagazineGun(gun) ||
               HasComp<BallisticAmmoProviderComponent>(gun) ||
               HasComp<RevolverAmmoProviderComponent>(gun);
    }

    /// <summary>Finds something the NPC carries that would load <paramref name="gun"/>.</summary>
    public bool TryFindReload(EntityUid npc, EntityUid gun, out EntityUid source)
    {
        source = default;
        foreach (var item in EnumerateCarried(npc))
        {
            if (item == gun || !Fits(npc, gun, item))
                continue;

            source = item;
            return true;
        }

        return false;
    }

    /// <summary>How long reloading <paramref name="gun"/> from <paramref name="source"/> takes.</summary>
    public TimeSpan GetReloadTime(EntityUid gun, EntityUid source)
    {
        if (IsMagazineGun(gun))
            return MagazineTime;
        if (HasComp<SpeedLoaderComponent>(source))
            return SpeedloaderTime;

        var missing = 1;
        if (TryComp<BallisticAmmoProviderComponent>(gun, out var tube))
            missing = Math.Max(1, tube.Capacity - tube.Count);
        else if (TryComp<RevolverAmmoProviderComponent>(gun, out var revolver))
            missing = revolver.Capacity;

        var time = RoundTime * missing;
        return time > MaxRoundsTime ? MaxRoundsTime : time;
    }

    /// <summary>Reloads the gun the NPC holds from what it carries. Returns whether any ammunition went in.</summary>
    public bool TryReload(EntityUid npc)
    {
        if (!TryGetEmptyGun(npc, out var gun) || !TryFindReload(npc, gun, out var source))
            return false;

        if (IsMagazineGun(gun))
            return SwapMagazine(npc, gun, source);

        if (TryComp<RevolverAmmoProviderComponent>(gun, out var revolver))
        {
            _gun.EmptyRevolver((gun, revolver), npc);
            return LoadRounds(npc, gun, source);
        }

        return LoadRounds(npc, gun, source);
    }

    private bool SwapMagazine(EntityUid npc, EntityUid gun, EntityUid magazine)
    {
        if (!TryComp<ItemSlotsComponent>(gun, out var slots) ||
            !_itemSlots.TryGetSlot(gun, SharedGunSystem.MagazineSlot, out var slot, slots))
        {
            return false;
        }

        // The empty magazine drops where the NPC stands.
        if (slot.HasItem && !_itemSlots.TryEject(gun, slot, npc, out _))
            return false;

        return _itemSlots.TryInsert(gun, slot, magazine, npc);
    }

    /// <summary>Pushes rounds into a tube or a cylinder until it is full or the NPC carries no more that fit.</summary>
    private bool LoadRounds(EntityUid npc, EntityUid gun, EntityUid source)
    {
        var loaded = false;
        for (var i = 0; i < MaxRounds; i++)
        {
            if (!LoadOne(npc, gun, source))
            {
                // This source is spent or full of the wrong rounds: try the next thing carried.
                if (!TryFindReload(npc, gun, out source) || !LoadOne(npc, gun, source))
                    break;
            }

            loaded = true;
            if (IsFull(gun))
                break;
        }

        return loaded;
    }

    private bool LoadOne(EntityUid npc, EntityUid gun, EntityUid source)
    {
        if (TerminatingOrDeleted(source) || IsFull(gun))
            return false;

        // A speedloader fills the whole cylinder at once.
        if (HasComp<SpeedLoaderComponent>(source) && TryComp<RevolverAmmoProviderComponent>(gun, out var cylinder))
            return _gun.TryRevolverInsert((gun, cylinder), source, npc);

        if (!TryComp<BallisticAmmoProviderComponent>(source, out var box))
            return Insert(npc, gun, source);

        if (box.Count <= 0)
            return false;

        var taken = new List<(EntityUid? Entity, IShootable Shootable)>();
        RaiseLocalEvent(source, new TakeAmmoEvent(1, taken, Transform(npc).Coordinates, npc));
        foreach (var (round, _) in taken)
        {
            if (round is not { } roundUid)
                continue;

            if (Insert(npc, gun, roundUid))
                return true;

            // Not a round this gun takes: back in the box it goes.
            if (!_gun.TryBallisticInsert((source, box), roundUid, npc, suppressInsertionSound: true))
                QueueDel(roundUid);
        }

        return false;
    }

    private bool Insert(EntityUid npc, EntityUid gun, EntityUid round)
    {
        if (TryComp<RevolverAmmoProviderComponent>(gun, out var revolver))
            return _gun.TryRevolverInsert((gun, revolver), round, npc);

        return TryComp<BallisticAmmoProviderComponent>(gun, out var tube) &&
               _gun.TryBallisticInsert((gun, tube), round, npc);
    }

    private bool IsFull(EntityUid gun)
    {
        if (TryComp<BallisticAmmoProviderComponent>(gun, out var tube))
            return _gun.IsFull((gun, tube));

        if (!TryComp<RevolverAmmoProviderComponent>(gun, out var revolver))
            return true;

        for (var i = 0; i < revolver.Capacity; i++)
        {
            if (revolver.AmmoSlots[i] == null && revolver.Chambers[i] == null)
                return false;
        }

        return true;
    }

    /// <summary>Whether <paramref name="item"/> would load <paramref name="gun"/>.</summary>
    private bool Fits(EntityUid npc, EntityUid gun, EntityUid item)
    {
        if (HasComp<GunComponent>(item) && !HasComp<BallisticAmmoProviderComponent>(item))
            return false;

        if (IsMagazineGun(gun))
        {
            return HasComp<BallisticAmmoProviderComponent>(item) &&
                   GetAmmo(item) > 0 &&
                   TryComp<ItemSlotsComponent>(gun, out var slots) &&
                   _itemSlots.TryGetSlot(gun, SharedGunSystem.MagazineSlot, out var slot, slots) &&
                   _itemSlots.CanInsert(gun, item, npc, slot, swap: true);
        }

        EntityWhitelist? whitelist;
        if (TryComp<RevolverAmmoProviderComponent>(gun, out var revolver))
            whitelist = revolver.Whitelist;
        else if (TryComp<BallisticAmmoProviderComponent>(gun, out var tube))
            whitelist = tube.Whitelist;
        else
            return false;

        // A loose round.
        if (TryComp<CartridgeAmmoComponent>(item, out var cartridge))
            return !cartridge.Spent && _whitelist.IsWhitelistPassOrNull(whitelist, item);

        // A box, a speedloader or a magazine whose rounds fit.
        if (!TryComp<BallisticAmmoProviderComponent>(item, out var box) || box.Count <= 0)
            return false;

        if (box.Entities.Count > 0)
            return _whitelist.IsWhitelistPassOrNull(whitelist, box.Entities[^1]);

        // An unopened box: its rounds are those the gun spawns with, or of a kind the gun takes.
        var gunProto = revolver != null
            ? revolver.FillPrototype
            : CompOrNull<BallisticAmmoProviderComponent>(gun)?.Proto?.Id;
        if (box.Proto is { } boxProto && boxProto.Id == gunProto)
            return true;

        return whitelist?.Tags is { } gunTags && box.Whitelist?.Tags is { } boxTags &&
               boxTags.Exists(gunTags.Contains);
    }

    /// <summary>A gun that takes a whole magazine (the chambered kind registers as its own component).</summary>
    private bool IsMagazineGun(EntityUid gun)
    {
        return HasComp<MagazineAmmoProviderComponent>(gun) || HasComp<ChamberMagazineAmmoProviderComponent>(gun);
    }

    private int GetAmmo(EntityUid uid)
    {
        var ev = new GetAmmoCountEvent();
        RaiseLocalEvent(uid, ref ev);
        return ev.Count;
    }

    /// <summary>What the NPC holds and wears, and what lies in its bags and pouches.</summary>
    private IEnumerable<EntityUid> EnumerateCarried(EntityUid npc)
    {
        foreach (var item in _inventory.GetHandOrInventoryEntities(npc))
        {
            yield return item;
            foreach (var inner in EnumerateStorage(item, SearchDepth))
                yield return inner;
        }
    }

    private IEnumerable<EntityUid> EnumerateStorage(EntityUid uid, int depth)
    {
        if (depth <= 0 || !TryComp<StorageComponent>(uid, out var storage))
            yield break;

        foreach (var item in storage.Container.ContainedEntities)
        {
            yield return item;
            foreach (var inner in EnumerateStorage(item, depth - 1))
                yield return inner;
        }
    }
}

// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Content.Shared.Inventory;
using Content.Shared.Stacks;
using Robust.Shared.Containers;

namespace Content.Server._NC.Bank;

/// <summary>Cash a body carries: counted and taken from its hands, worn slots and everything nested in them.</summary>
public sealed partial class NCBankSystem
{
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private SharedContainerSystem _containers = default!;

    /// <summary>The cash stacks a body carries, in the hands, worn slots and containers inside them.</summary>
    private IEnumerable<Entity<StackComponent>> EnumerateCash(EntityUid body)
    {
        var pending = new Stack<EntityUid>();
        foreach (var held in _hands.EnumerateHeld(body))
            pending.Push(held);
        var slots = _inventory.GetSlotEnumerator(body);
        while (slots.NextItem(out var item))
            pending.Push(item);

        var seen = new HashSet<EntityUid>();
        while (pending.TryPop(out var item))
        {
            if (!seen.Add(item))
                continue;

            if (TryComp<StackComponent>(item, out var stack) && stack.StackTypeId == Configuration.CurrencyStack)
                yield return (item, stack);

            if (!TryComp<ContainerManagerComponent>(item, out var containers))
                continue;
            foreach (var container in _containers.GetAllContainers(item, containers))
            {
                foreach (var inner in container.ContainedEntities)
                    pending.Push(inner);
            }
        }
    }

    /// <summary>How much cash the body carries.</summary>
    public long CountCash(EntityUid body)
    {
        long total = 0;
        foreach (var cash in EnumerateCash(body))
            total += cash.Comp.Count;
        return total;
    }

    /// <summary>Takes up to the amount in cash from everything the body carries. Returns what was taken.</summary>
    public long TakeCash(EntityUid body, long amount)
    {
        long taken = 0;
        foreach (var cash in EnumerateCash(body).ToList())
        {
            if (taken >= amount)
                break;

            var take = (int) Math.Min(amount - taken, cash.Comp.Count);
            if (take > 0 && _stacks.TryUse(cash.AsNullable(), take))
                taken += take;
        }

        return taken;
    }

    /// <summary>Takes exactly the amount in cash, or nothing when the body carries less. No fee, no change.</summary>
    public bool TryPayCash(EntityUid body, long amount)
    {
        if (amount <= 0 || CountCash(body) < amount)
            return false;

        return TakeCash(body, amount) == amount;
    }
}

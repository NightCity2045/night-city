// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Server._NC.Identity;
using Content.Server.CartridgeLoader;
using Content.Server.Radio;
using Content.Shared._NC.Radio;
using Content.Shared.CartridgeLoader;
using Content.Shared.Chat;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Radio.Components;
using Robust.Shared.Containers;
using Robust.Shared.Network;
using Robust.Shared.Player;

namespace Content.Server._NC.Radio;

/// <summary>
/// Private lines: the PDA program tunes the PDA to a code. Whoever carries a tuned PDA in hand or in the ID slot
/// speaks on the private line channel (<c>:k</c>) to every PDA on the same code and hears them; the PDA needs no key.
/// </summary>
public sealed partial class NCRadioSystem
{
    [Dependency] private INetManager _net = default!;
    [Dependency] private SharedContainerSystem _containers = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private CartridgeLoaderSystem _cartridgeLoader = default!;
    [Dependency] private NCAcquaintanceSystem _acquaintances = default!;

    private void InitializePrivateLines()
    {
        SubscribeLocalEvent<EntitySpokeEvent>(OnSpoke);
        SubscribeLocalEvent<NCPrivateLineComponent, RadioReceiveEvent>(OnPrivateReceive);
        SubscribeLocalEvent<NCPrivateLineCartridgeComponent, CartridgeUiReadyEvent>(OnCartridgeReady);
        SubscribeLocalEvent<NCPrivateLineCartridgeComponent, CartridgeMessageEvent>(OnCartridgeMessage);
    }

    /// <summary>Speech on the private line goes out through the speaker's tuned PDA.</summary>
    private void OnSpoke(EntitySpokeEvent args)
    {
        if (args.Channel is not { } channel || channel.ID != PrivateLine.Id)
            return;

        args.Channel = null;
        if (TunedPda(args.Source) is not { } pda)
        {
            _popup.PopupEntity(() => Loc.GetString("nc-private-line-no-pda"), args.Source, args.Source);
            return;
        }

        _radio.SendRadioMessage(args.Source, args.Message, channel, pda);
    }

    /// <summary>A tuned PDA the person carries in the ID slot or in hand.</summary>
    private EntityUid? TunedPda(EntityUid body)
    {
        if (_inventory.TryGetSlotEntity(body, "id", out var id) && IsTuned(id.Value))
            return id;

        foreach (var held in _hands.EnumerateHeld(body))
        {
            if (IsTuned(held))
                return held;
        }

        return null;
    }

    private bool IsTuned(EntityUid pda)
    {
        return TryComp<NCPrivateLineComponent>(pda, out var line) && !string.IsNullOrEmpty(line.Code);
    }

    private bool SameLine(EntityUid source, EntityUid receiver)
    {
        return TryComp<NCPrivateLineComponent>(source, out var from) && !string.IsNullOrEmpty(from.Code) &&
               TryComp<NCPrivateLineComponent>(receiver, out var to) && to.Code == from.Code;
    }

    /// <summary>The PDA's carrier hears the line when the PDA is in hand or in the ID slot.</summary>
    private void OnPrivateReceive(Entity<NCPrivateLineComponent> pda, ref RadioReceiveEvent args)
    {
        var holder = Transform(pda).ParentUid;
        if (!holder.IsValid() || !TryComp<ActorComponent>(holder, out var actor) || TunedPda(holder) != pda.Owner)
            return;

        var wrapped = _acquaintances.RadioWrapped(args, holder);
        var message = wrapped == args.ChatMsg.Message.WrappedMessage
            ? args.ChatMsg
            : new MsgChatMessage { Message = new ChatMessage(args.ChatMsg.Message) { WrappedMessage = wrapped } };
        _net.ServerSendMessage(message, actor.PlayerSession.Channel);
    }

    #region Program

    private void OnCartridgeReady(EntityUid uid, NCPrivateLineCartridgeComponent component, CartridgeUiReadyEvent args)
    {
        UpdateProgram(args.Loader);
    }

    private void OnCartridgeMessage(EntityUid uid, NCPrivateLineCartridgeComponent component, CartridgeMessageEvent args)
    {
        if (args is not NCPrivateLineSetMessage set)
            return;

        _hints.TryShow(args.Actor, "NCHintPrivateLine");

        var pda = GetEntity(args.LoaderUid);
        TrySetLine(pda, set.Code);
        UpdateProgram(pda);
    }

    /// <summary>Tunes a PDA's private line to a code; an empty code switches it off.</summary>
    public bool TrySetLine(EntityUid pda, string code)
    {
        code = code.Trim().ToUpperInvariant();
        if (code.Length > NCPrivateLineComponent.MaximumCode)
            code = code[..NCPrivateLineComponent.MaximumCode];

        var line = EnsureComp<NCPrivateLineComponent>(pda);
        line.Code = code.Length == 0 ? null : code;
        Dirty(pda, line);

        // The PDA listens on the line only while it is tuned.
        if (line.Code != null)
        {
            EnsureComp<ActiveRadioComponent>(pda).Channels.Add(PrivateLine);
        }
        else if (TryComp<ActiveRadioComponent>(pda, out var radio))
        {
            radio.Channels.Remove(PrivateLine);
            if (radio.Channels.Count == 0 && !radio.ReceiveAllChannels)
                RemComp<ActiveRadioComponent>(pda);
        }

        return true;
    }

    private void UpdateProgram(EntityUid pda)
    {
        var code = TryComp<NCPrivateLineComponent>(pda, out var line) ? line.Code : null;
        _cartridgeLoader.UpdateCartridgeUiState(pda, new NCPrivateLineUiState(code));
    }

    #endregion
}

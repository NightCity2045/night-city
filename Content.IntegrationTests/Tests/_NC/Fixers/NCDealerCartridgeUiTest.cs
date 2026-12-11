// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

#nullable enable annotations

using System.Collections.Generic;
using System.Linq;
using Content.Client._NC.Fixers.Dealer;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Shared._NC.Fixers;
using Content.Shared._NC.Fixers.Dealer;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._NC.Fixers;

/// <summary>The Dealer PDA program builds from its state, lists the pools, and asks twice before an irreversible pick.</summary>
[TestFixture]
public sealed class NCDealerCartridgeUiTest : GameTest
{
    public override PoolSettings PoolSettings => new() { Connected = true };

    private static IEnumerable<T> All<T>(Robust.Client.UserInterface.Control root) where T : Robust.Client.UserInterface.Control
    {
        foreach (var child in root.Children)
        {
            if (child is T match)
                yield return match;
            foreach (var inner in All<T>(child))
                yield return inner;
        }
    }

    /// <summary>Presses a button the way a click does: the pressed event is raised with the button.</summary>
    private static void Click(BaseButton button)
    {
        var field = typeof(BaseButton).GetField("OnPressed", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var handler = (Action<BaseButton.ButtonEventArgs>?) field.GetValue(button);
        handler?.Invoke(new BaseButton.ButtonEventArgs(button, null!));
    }

    [Test]
    [RunOnSide(Side.Client)]
    public void ProgramShowsPoolsAndConfirmsAChoice()
    {
        var loc = Client.ResolveDependency<Robust.Shared.Localization.ILocalizationManager>();
        var fragment = new NCDealerCartridgeUiFragment();
        var chosen = new List<ProtoId<NCFixerPrototype>>();
        var taken = new List<(ProtoId<NCFixerPrototype>, int)>();
        fragment.OnChoose += fixer => chosen.Add(fixer);
        fragment.OnAccept += (fixer, slot) => taken.Add((fixer, slot));

        var offers = new List<NCFixerOffer> { new(0, "NCFixerVladPush", false) };
        fragment.UpdateState(new NCDealerCartridgeUiState(true, 2,
            [new NCDealerFixerView("NCFixerVlad", offers)],
            ["NCFixerFeng"], null, false));

        var buttons = All<Button>(fragment).ToList();
        var take = buttons.First(button => !button.Disabled && button.Text == loc.GetString("nc-fixer-accept"));
        Click(take);
        Assert.That(taken, Is.EqualTo(new[] { ((ProtoId<NCFixerPrototype>) "NCFixerVlad", 0) }));

        // The pick is for good: the first press only asks.
        var choose = All<Button>(fragment).First(button => button.Text == loc.GetString("nc-fixer-feng-name"));
        Click(choose);
        Assert.That(chosen, Is.Empty);
        var yes = All<Button>(fragment).First(button => button.Text == loc.GetString("nc-dealer-choose-yes"));
        Click(yes);
        Assert.That(chosen, Is.EqualTo(new[] { (ProtoId<NCFixerPrototype>) "NCFixerFeng" }));

        // With a job running, nothing can be taken.
        fragment.UpdateState(new NCDealerCartridgeUiState(true, 1,
            [new NCDealerFixerView("NCFixerVlad", offers)], [], "NCFixerVladPush", false));
        Assert.That(All<Button>(fragment).Where(button => button.Text == loc.GetString("nc-fixer-accept")).All(button => button.Disabled), Is.True);
    }
}

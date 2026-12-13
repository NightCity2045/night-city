// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

#nullable enable annotations

using System.Collections.Generic;
using System.Numerics;
using System.Reflection;
using Content.Client._NC.City.Map;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Shared._NC.City.Map;
using Robust.Client.UserInterface.Controls;

namespace Content.IntegrationTests.Tests._NC.City;

/// <summary>
/// The city map window takes places and the player's marks, toggles layers and puts and takes away marks. It
/// cannot show how the map looks, only that it builds and reacts.
/// </summary>
[TestFixture]
public sealed class NCCityMapWindowTest : GameTest
{
    public override PoolSettings PoolSettings => new() { Connected = true };

    [Test]
    [RunOnSide(Side.Client)]
    public void MarksArePutAndTakenAwayAndLayersToggle()
    {
        var window = new NCCityMapWindow();
        var places = new List<NCCityMapPlace>
        {
            new("NCMapPlaceShopGuns", string.Empty, string.Empty, "net", 0, new Vector2(1, 1)),
            new("NCMapPlaceFixer", string.Empty, "Vlad", "net", 0, new Vector2(4, 4)),
        };
        Assert.DoesNotThrow(() => window.ApplySnapshot(new NCCityMapSnapshotEvent(
            "net", 0, Vector2.Zero, [], [], string.Empty, false, places)));

        var marks = new List<NCCityMapMark>();
        var changed = 0;
        window.SetMarks(marks);
        window.OnMarksChanged += () => changed++;
        window.OpenCentered();

        foreach (var name in new[] { "ShopsButton", "ServicesButton", "OrganizationsButton", "UnderworldButton", "MarksButton" })
        {
            var toggle = window.FindControl<Button>(name);
            Assert.That(toggle.Pressed, Is.True, $"{name} starts on");
        }

        var place = typeof(NCCityMapWindow).GetMethod("PlaceOrRemoveMark", BindingFlags.Instance | BindingFlags.NonPublic)!;
        window.FindControl<LineEdit>("MarkNameEdit").Text = "Stash";
        place.Invoke(window, [new Vector2(10, 10)]);
        Assert.That(marks, Has.Count.EqualTo(1));
        Assert.That(marks[0].Label, Is.EqualTo("Stash"));
        Assert.That(marks[0].NetworkId, Is.EqualTo("net"));

        place.Invoke(window, [new Vector2(10, 10)]);
        Assert.That(marks, Is.Empty, "Clicking a mark takes it away.");
        Assert.That(changed, Is.EqualTo(2), "Every change is saved.");
        window.Close();
    }
}

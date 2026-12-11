// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.IntegrationTests.Fixtures;
using Content.Server._NC.City.Map;
using Content.Server._NC.ZLevels.Core;
using Content.Shared._NC.City.Map;
using Content.Shared._NC.Coordinates.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._NC.City;

/// <summary>Shops, fixers and offices are sent with the city map, each with a kind the client can draw.</summary>
[TestFixture]
public sealed class NCCityMapPlacesTest : GameTest
{
    [Test]
    public async Task PlacesOfTheCityAreSentWithTheMap()
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var zLevels = Server.System<NCZLevelsSystem>();
            var network = zLevels.CreateMapNetwork();
            Assert.That(zLevels.TryAddMapsIntoNetwork(network, new Dictionary<EntityUid, int> { [map.MapUid] = 0 }), Is.True);

            var shop = SEntMan.SpawnEntity("NCShopGunsVendomat", map.GridCoords);
            SEntMan.SpawnEntity("NCFixerVlad", map.GridCoords.Offset(new Vector2(1, 0)));
            SEntMan.SpawnEntity("NCBankTerminalMilitech", map.GridCoords.Offset(new Vector2(2, 0)));
            // A street vendor is a person, not a place.
            SEntMan.SpawnEntity("NCMobHumanStreetVendorFood", map.GridCoords.Offset(new Vector2(3, 0)));

            Assert.That(Server.System<NCMapCoordinatesSystem>().TryGetCoordinates(shop, out var at), Is.True);
            var places = Server.System<NCCityMapSystem>().CollectPlaces(at.NetworkId);

            Assert.That(places.Select(p => p.Kind),
                Is.EquivalentTo(new[] { "NCMapPlaceShopGuns", "NCMapPlaceFixer", "NCMapPlaceOffice" }));
            Assert.That(places.Single(p => p.Kind == "NCMapPlaceFixer").Name, Is.Not.Empty, "A fixer is shown by name.");
            Assert.That(places.Single(p => p.Kind == "NCMapPlaceOffice").Label, Is.EqualTo("nc-map-place-office-militech"));
        });
    }

    [Test]
    public async Task EveryPlaceKindIsWellFormed()
    {
        var loc = Server.ResolveDependency<ILocalizationManager>();
        await Server.WaitAssertion(() =>
        {
            foreach (var kind in SProtoMan.EnumeratePrototypes<NCMapPlaceKindPrototype>())
            {
                Assert.That(kind.Glyph, Is.Not.Empty, kind.ID);
                Assert.That(loc.HasString(kind.Name), Is.True, kind.ID);
            }

            foreach (var prototype in SProtoMan.EnumeratePrototypes<EntityPrototype>())
            {
                if (prototype.Abstract || !prototype.TryGetComponent<NCMapPlaceComponent>(out var place, SEntMan.ComponentFactory))
                    continue;

                Assert.That(SProtoMan.HasIndex(place.Kind), Is.True, prototype.ID);
                if (place.Label is { } label)
                    Assert.That(loc.HasString(label), Is.True, prototype.ID);
            }
        });
    }
}

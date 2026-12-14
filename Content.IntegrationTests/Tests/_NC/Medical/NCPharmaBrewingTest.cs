// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

#nullable enable annotations

using System.Numerics;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Shared.Chemistry.Components;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Chemistry.Reagent;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._NC.Medical;

/// <summary>
/// The hand-made routes players brew in a beaker (routes.yml): a step must make its intermediate in its window, not
/// when cold, decay into murk when overheated, lose its matter to acid sludge left in a warm mix, and a tier-one drug's
/// crude must come straight from ordinary medicines. Integration tests run only on the owner's request.
/// </summary>
[TestFixture]
public sealed class NCPharmaBrewingTest : GameTest
{
    private static readonly ProtoId<ReagentPrototype> AmineBase = "NCPharmaAmineBase";
    private static readonly ProtoId<ReagentPrototype> AcidSludge = "NCPharmaAcidSludge";
    private static readonly ProtoId<ReagentPrototype> Murk = "NCPharmaMurk";
    private static readonly ProtoId<ReagentPrototype> CrudeAnalgesic = "NCPharmaCrudeTraumaAnalgesic";

    [SidedDependency(Side.Server)] private SharedSolutionContainerSystem _solutions = default!;
    [SidedDependency(Side.Server)] private SharedMapSystem _maps = default!;

    public override PoolSettings PoolSettings => new() { Connected = false };

    private Entity<SolutionComponent> Beaker()
    {
        _maps.CreateMap(out var map);
        var beaker = SEntMan.SpawnEntity("Beaker", new MapCoordinates(Vector2.Zero, map));
        Assert.That(_solutions.TryGetSolution(beaker, "beaker", out var soln, out _), Is.True);
        return soln!.Value;
    }

    private void AddAmineMix(Entity<SolutionComponent> soln)
    {
        Assert.That(_solutions.TryAddReagent(soln, "Ammonia", 20), Is.True);
        Assert.That(_solutions.TryAddReagent(soln, "Carbon", 10), Is.True);
        Assert.That(_solutions.TryAddReagent(soln, "Phosphorus", 10), Is.True);
    }

    [Test]
    [RunOnSide(Side.Server)]
    public void AStepMakesItsIntermediateInItsWindow()
    {
        var soln = Beaker();
        _solutions.SetTemperature(soln, 330f);
        AddAmineMix(soln);

        Assert.That((float) soln.Comp.Solution.GetTotalPrototypeQuantity(AmineBase), Is.EqualTo(30f).Within(1f),
            "two parts ammonia, one carbon and one phosphorus make three parts amine base");
    }

    [Test]
    [RunOnSide(Side.Server)]
    public void AColdStepDoesNothing()
    {
        var soln = Beaker();
        _solutions.SetTemperature(soln, 293f);
        AddAmineMix(soln);

        Assert.That((float) soln.Comp.Solution.GetTotalPrototypeQuantity(AmineBase), Is.EqualTo(0f));
    }

    [Test]
    [RunOnSide(Side.Server)]
    public void AnOverheatedIntermediateDecaysIntoMurk()
    {
        var soln = Beaker();
        _solutions.SetTemperature(soln, 330f);
        AddAmineMix(soln);

        _solutions.SetTemperature(soln, 420f);
        _solutions.UpdateChemicals(soln);

        var solution = soln.Comp.Solution;
        Assert.Multiple(() =>
        {
            Assert.That((float) solution.GetTotalPrototypeQuantity(Murk), Is.GreaterThan(0f));
            Assert.That((float) solution.GetTotalPrototypeQuantity(AmineBase), Is.LessThan(30f));
        });
    }

    [Test]
    [RunOnSide(Side.Server)]
    public void AcidSludgeEatsOrganicMatterInAWarmMix()
    {
        var soln = Beaker();
        _solutions.SetTemperature(soln, 340f);
        Assert.That(_solutions.TryAddReagent(soln, AmineBase, 10), Is.True);
        Assert.That(_solutions.TryAddReagent(soln, AcidSludge, 5), Is.True);

        var solution = soln.Comp.Solution;
        Assert.Multiple(() =>
        {
            Assert.That((float) solution.GetTotalPrototypeQuantity(AmineBase), Is.EqualTo(5f).Within(0.5f));
            Assert.That((float) solution.GetTotalPrototypeQuantity(Murk), Is.EqualTo(10f).Within(0.5f));
        });
    }

    [Test]
    [RunOnSide(Side.Server)]
    public void ATierOneCrudeComesFromOrdinaryMedicines()
    {
        var soln = Beaker();
        _solutions.SetTemperature(soln, 320f);
        Assert.That(_solutions.TryAddReagent(soln, "Inaprovaline", 20), Is.True);
        Assert.That(_solutions.TryAddReagent(soln, "Bicaridine", 10), Is.True);
        Assert.That(_solutions.TryAddReagent(soln, "Ethanol", 10), Is.True);

        Assert.That((float) soln.Comp.Solution.GetTotalPrototypeQuantity(CrudeAnalgesic), Is.EqualTo(40f).Within(1f));
    }
}

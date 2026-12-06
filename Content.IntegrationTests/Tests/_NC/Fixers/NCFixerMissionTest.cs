// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Collections.Generic;
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server._NC.Fixers;
using Content.Server._NC.Identity;
using Content.Shared._NC.Factions;
using Content.Shared._NC.Fixers;
using Content.Shared._NC.Identity;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.Storage.EntitySystems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests._NC.Fixers;

[TestFixture]
[TestOf(typeof(NCFixerMissionSystem))]
[NonParallelizable]
public sealed class NCFixerMissionTest : GameTest
{
    // A beating job on a bare mob without NC medicine, so the test can set the outcome directly.
    [TestPrototypes]
    private const string Prototypes = @"
- type: ncFixerMission
  id: NCTestFixerVladBeating
  fixer: NCFixerVlad
  tier: NCMissionTierModerate
  kind: Beating
  name: nc-fixer-mission-vlad-debtor
  owner: Neutral
  item: NCTestBeatingDummy
  reward: 100
  reputationGain: 3
  reputationLoss: 4
  weight: 0

- type: entity
  id: NCTestBeatingDummy
  components:
  - type: MobState
    allowedStates: [ Alive, Critical, Dead ]
";

    public override PoolSettings PoolSettings => new()
    {
        Connected = false,
        Dirty = true,
    };

    [Test]
    public async Task MissionPrototypesAreConsistent()
    {
        await Server.WaitAssertion(() =>
        {
            foreach (var mission in SProtoMan.EnumeratePrototypes<NCFixerMissionPrototype>())
            {
                Assert.That(mission.Reward, Is.GreaterThan(0), mission.ID);
                Assert.That(SProtoMan.HasIndex(mission.Fixer), mission.ID);
                if (mission.Kind == NCFixerMissionKind.Collection)
                    Assert.That(mission.Requirements, Is.Not.Empty, mission.ID);
                else if (mission.Kind == NCFixerMissionKind.Recon)
                    Assert.That(mission.Owner, Is.Not.Null, mission.ID);
                else if (mission.Kind == NCFixerMissionKind.Laundering)
                    Assert.That(mission.LaunderAmount > 0 && mission.LaunderAccount != null, mission.ID);
                else if (mission.Kind == NCFixerMissionKind.Investigation)
                    Assert.That(mission.Owner, Is.Not.Null, mission.ID);
                else if (mission.Kind == NCFixerMissionKind.Tail)
                    Assert.That(mission.Item != null && mission.Owner != null && mission.TailDestination != null, mission.ID);
                else if (mission.TargetDepartments.Count == 0)
                    Assert.That(mission.Item, Is.Not.Null, mission.ID);

                if (mission.Terminal != null)
                    Assert.That(mission.Kind, Is.EqualTo(NCFixerMissionKind.Retrieval), mission.ID);
                // Goods the fixer hands over go somewhere else: to a buyer at a dead drop marker, or to another
                // fixer's drop (one fixer sending the taker to another, as Feng does with Marianne).
                if (mission.ItemFromFixer)
                {
                    Assert.That(mission.Kind, Is.EqualTo(NCFixerMissionKind.Delivery), mission.ID);
                    Assert.That(mission.DropAtMarker || mission.DropFixer is { } other && other != mission.Fixer,
                        $"{mission.ID} hands goods over but has nowhere else to take them");
                    if (mission.DropFixer is { } dropFixer)
                        Assert.That(SProtoMan.HasIndex(dropFixer), mission.ID);
                }
            }
        });
    }

    /// <summary>
    /// Every story hangs together: chapter links lead somewhere, its jobs stay out of the random pools, a choice
    /// names each way, a call has a single way forward, and an employer's story keeps to that employer.
    /// </summary>
    [Test]
    public async Task StorylinesAreConsistent()
    {
        await Server.WaitAssertion(() =>
        {
            foreach (var story in SProtoMan.EnumeratePrototypes<Content.Shared._NC.Fixers.Story.NCStorylinePrototype>())
            {
                Assert.That(story.Chapters, Is.Not.Empty, story.ID);
                var ids = story.Chapters.Select(chapter => chapter.Id).ToList();
                Assert.That(ids, Is.Unique, story.ID);
                var employers = new HashSet<string>();
                foreach (var chapter in story.Chapters)
                {
                    Assert.That(chapter.Options, Is.Not.Empty, $"{story.ID}/{chapter.Id}");
                    if (chapter.Start == Content.Shared._NC.Fixers.Story.NCStoryStart.Call)
                        Assert.That(chapter.Options, Has.Count.EqualTo(1), $"{story.ID}/{chapter.Id}: a call gives one job");

                    foreach (var option in chapter.Options)
                    {
                        var where = $"{story.ID}/{chapter.Id}/{option.Mission}";
                        Assert.That(SProtoMan.TryIndex(option.Mission, out var mission), Is.True, where);
                        Assert.That(mission!.Weight, Is.EqualTo(0f), $"{where}: story jobs stay out of random pools");
                        employers.Add(SProtoMan.Index(mission.Fixer).Employer?.Id);
                        if (chapter.Options.Count > 1)
                            Assert.That(option.Choice, Is.Not.Null, $"{where}: a choice names each way");
                        if (option.Next is { } next)
                            Assert.That(ids, Does.Contain(next), where);
                        if (option.OnFail == Content.Shared._NC.Fixers.Story.NCStoryFailure.Branch)
                            Assert.That(option.FailNext is { } failNext && ids.Contains(failNext), where);
                    }
                }

                // A story with an employer's contacts is theirs alone: no street fixer hands out its chapters.
                if (employers.Any(employer => employer != null))
                    Assert.That(employers, Has.Count.EqualTo(1), $"{story.ID} mixes employers");
            }
        });
    }

    private (EntityUid Worker, int Profile) SpawnWorker(EntityCoordinates coords, int profile)
    {
        var minds = Server.System<SharedMindSystem>();
        var worker = SEntMan.SpawnEntity("MobHuman", coords);
        SEntMan.EnsureComponent<MindContainerComponent>(worker);
        var mind = minds.CreateMind(null).Owner;
        minds.TransferTo(mind, worker);
        SEntMan.EnsureComponent<NCCharacterIdentityComponent>(mind).CharacterId = new NCCharacterId(profile);
        return (worker, profile);
    }

    /// <summary>Reputation changes reach the character's body, where the character window reads them.</summary>
    [Test]
    public async Task ReputationIsMirroredOnTheBody()
    {
        var reputation = Server.System<NCStreetReputationSystem>();
        var map = await Pair.CreateTestMap();

        await Server.WaitAssertion(() =>
        {
            var (worker, profile) = SpawnWorker(map.GridCoords, 990077);
            reputation.AddReputation(profile, 12);
            Assert.That(SEntMan.GetComponent<NCStreetReputationComponent>(worker).Reputation,
                Is.EqualTo(reputation.GetReputation(profile)));
            reputation.AddReputation(profile, -5);
            Assert.That(SEntMan.GetComponent<NCStreetReputationComponent>(worker).Reputation,
                Is.EqualTo(reputation.GetReputation(profile)));
        });
    }

    /// <summary>
    /// Vlad's push: the brick goes straight into the courier's hands, the buyer's drop appears at a dead drop
    /// marker, and Vlad pays cash in person when the courier comes back.
    /// </summary>
    [Test]
    public async Task PushPaysInPerson()
    {
        var missions = Server.System<NCFixerMissionSystem>();
        var reputation = Server.System<NCStreetReputationSystem>();
        var hands = Server.System<Content.Shared.Hands.EntitySystems.SharedHandsSystem>();
        var map = await Pair.CreateTestMap();
        Entity<NCFixerComponent> fixer = default;
        EntityUid worker = default;
        var profile = 0;

        await Server.WaitAssertion(() =>
        {
            var coords = map.GridCoords;
            var fixerUid = SEntMan.SpawnEntity("NCFixerVlad", coords);
            SEntMan.SpawnEntity("NCMissionMarkerDeadDropNeutral", coords.Offset(new System.Numerics.Vector2(4, 0)));
            (worker, profile) = SpawnWorker(coords, 900001);
            fixer = new Entity<NCFixerComponent>(fixerUid, SEntMan.GetComponent<NCFixerComponent>(fixerUid));

            Assert.That(missions.TrySetOffer("NCFixerVlad", worker, 0, "NCFixerVladPush"), Is.True);
            Assert.That(missions.TryAccept(fixer, 0, worker), Is.True);
            Assert.That(missions.TryAccept(fixer, 1, worker), Is.False, "One job at a time.");

            var spawned = missions.GetMissionEntities(profile);
            var brick = spawned.First(uid => SEntMan.GetComponent<MetaDataComponent>(uid).EntityPrototype?.ID == "NCMissionDrugBrick");
            Assert.That(hands.IsHolding(worker, brick), "Vlad hands the brick over.");
            var drop = spawned.First(uid => SEntMan.HasComponent<NCFixerDeadDropComponent>(uid));
            Assert.That(Server.System<SharedEntityStorageSystem>().Insert(brick, drop), Is.True);
        });

        await Pair.RunSeconds(2);

        await Server.WaitAssertion(() =>
        {
            Assert.That(missions.TryGetActiveMission(profile, out _, out var status), Is.True);
            Assert.That(status, Is.EqualTo(NCFixerMissionStatus.AwaitingPayment));
            Assert.That(missions.TryCollectPayment(fixer, worker), Is.True);
            Assert.That(missions.TryGetActiveMission(profile, out _, out _), Is.False);
            Assert.That(reputation.GetReputation(profile), Is.EqualTo(2));
        });
    }

    /// <summary>
    /// An Insider hacking job behind a reputation gate: a terminal and its guards appear, hacking gives the
    /// shard, and the shard in the Insider's drop completes the job.
    /// </summary>
    [Test]
    public async Task HackedShardCompletesRetrieval()
    {
        var missions = Server.System<NCFixerMissionSystem>();
        var reputation = Server.System<NCStreetReputationSystem>();
        var map = await Pair.CreateTestMap();
        EntityUid drop = default;
        EntityUid shard = default;
        var profile = 0;

        await Server.WaitAssertion(() =>
        {
            var coords = map.GridCoords;
            var fixerUid = SEntMan.SpawnEntity("NCFixerInsider", coords);
            drop = SEntMan.SpawnEntity("NCFixerDeadDropInsider", coords.Offset(new System.Numerics.Vector2(1, 0)));
            SEntMan.SpawnEntity("NCMissionMarkerObjectiveTygerClaws", coords.Offset(new System.Numerics.Vector2(6, 0)));
            (var worker, profile) = SpawnWorker(coords, 900002);
            var fixer = new Entity<NCFixerComponent>(fixerUid, SEntMan.GetComponent<NCFixerComponent>(fixerUid));

            Assert.That(missions.TrySetOffer("NCFixerInsider", worker, 0, "NCFixerInsiderTygerNames"), Is.True);
            Assert.That(missions.TryAccept(fixer, 0, worker), Is.False, "Not trusted without street reputation.");
            reputation.AddReputation(profile, 10);
            Assert.That(missions.TryAccept(fixer, 0, worker), Is.True);

            var spawned = missions.GetMissionEntities(profile);
            Assert.That(spawned.Count(uid => SEntMan.HasComponent<NCMissionGuardComponent>(uid)), Is.GreaterThan(0), "The terminal is guarded.");
            var terminal = spawned.First(uid => SEntMan.HasComponent<NCMissionTerminalComponent>(uid));
            var terminalEnt = new Entity<NCMissionTerminalComponent>(terminal, SEntMan.GetComponent<NCMissionTerminalComponent>(terminal));
            Assert.That(missions.CompleteHack(terminalEnt, worker), Is.True);
            Assert.That(missions.CompleteHack(terminalEnt, worker), Is.False, "A terminal gives one shard.");

            shard = missions.GetMissionEntities(profile).First(uid => SEntMan.GetComponent<MetaDataComponent>(uid).EntityPrototype?.ID == "NCMissionDataShard");
            Assert.That(Server.System<SharedEntityStorageSystem>().Insert(shard, drop), Is.True);
        });

        await Pair.RunSeconds(2);

        await Server.WaitAssertion(() =>
        {
            // No bank account in a test: the wire fails and the Insider owes the money until it can be collected.
            Assert.That(missions.TryGetActiveMission(profile, out _, out var status), Is.True);
            Assert.That(status, Is.EqualTo(NCFixerMissionStatus.AwaitingPayment));
            Assert.That(reputation.GetReputation(profile), Is.EqualTo(14));
            Assert.That(SEntMan.Deleted(shard) || SEntMan.IsQueuedForDeletion(shard), "The shard is taken.");
        });
    }

    /// <summary>
    /// Vlad's sabotage of the Medical Technologies limb farm: the vat controller appears at the objective with
    /// armed staff at the guard posts, and destroying it completes the job.
    /// </summary>
    [Test]
    public async Task DestroyedVatControllerCompletesSabotage()
    {
        var missions = Server.System<NCFixerMissionSystem>();
        var reputation = Server.System<NCStreetReputationSystem>();
        var map = await Pair.CreateTestMap();
        var profile = 0;

        await Server.WaitAssertion(() =>
        {
            var coords = map.GridCoords;
            var fixerUid = SEntMan.SpawnEntity("NCFixerVlad", coords);
            SEntMan.SpawnEntity("NCMissionMarkerObjectiveMedicalTechnologies", coords.Offset(new System.Numerics.Vector2(6, 0)));
            SEntMan.SpawnEntity("NCMissionMarkerGuardMedicalTechnologies", coords.Offset(new System.Numerics.Vector2(6, 3)));
            SEntMan.SpawnEntity("NCMissionMarkerGuardMedicalTechnologies", coords.Offset(new System.Numerics.Vector2(9, 0)));
            (var worker, profile) = SpawnWorker(coords, 900004);
            var fixer = new Entity<NCFixerComponent>(fixerUid, SEntMan.GetComponent<NCFixerComponent>(fixerUid));

            Assert.That(missions.TrySetOffer("NCFixerVlad", worker, 0, "NCFixerVladMedTechVats"), Is.True);
            Assert.That(missions.TryAccept(fixer, 0, worker), Is.False, "Not trusted without street reputation.");
            reputation.AddReputation(profile, 50);
            Assert.That(missions.TryAccept(fixer, 0, worker), Is.True);

            var spawned = missions.GetMissionEntities(profile);
            Assert.That(spawned.Count(uid => SEntMan.HasComponent<NCMissionGuardComponent>(uid)), Is.GreaterThanOrEqualTo(7),
                "The lab staff hold the place.");
            var controller = spawned.First(uid => SEntMan.GetComponent<MetaDataComponent>(uid).EntityPrototype?.ID == "NCMedTechVatController");
            SEntMan.DeleteEntity(controller);
        });

        await Pair.RunSeconds(2);

        await Server.WaitAssertion(() =>
        {
            // Vlad pays in person once the saboteur comes back.
            Assert.That(missions.TryGetActiveMission(profile, out _, out var status), Is.True);
            Assert.That(status, Is.EqualTo(NCFixerMissionStatus.AwaitingPayment));
            Assert.That(reputation.GetReputation(profile), Is.EqualTo(58), "50 to be trusted plus the job's 8.");
        });
    }

    /// <summary>A beating counts when the debtor is down but alive; killing the debtor fails the job.</summary>
    [Test]
    public async Task BeatingNeedsTheDebtorAlive()
    {
        var missions = Server.System<NCFixerMissionSystem>();
        var reputation = Server.System<NCStreetReputationSystem>();
        var mobState = Server.System<Content.Shared.Mobs.Systems.MobStateSystem>();
        var map = await Pair.CreateTestMap();
        var profiles = new int[2];

        await Server.WaitAssertion(() =>
        {
            var coords = map.GridCoords;
            var fixerUid = SEntMan.SpawnEntity("NCFixerVlad", coords);
            SEntMan.SpawnEntity("NCMissionMarkerObjectiveNeutral", coords.Offset(new System.Numerics.Vector2(8, 0)));
            var fixer = new Entity<NCFixerComponent>(fixerUid, SEntMan.GetComponent<NCFixerComponent>(fixerUid));

            for (var i = 0; i < 2; i++)
            {
                var (worker, profile) = SpawnWorker(coords, 900010 + i);
                profiles[i] = profile;
                reputation.AddReputation(profile, 10);
                Assert.That(missions.TrySetOffer("NCFixerVlad", worker, 0, "NCTestFixerVladBeating"), Is.True);
                Assert.That(missions.TryAccept(fixer, 0, worker), Is.True);
                mobState.ChangeMobState(missions.GetMissionEntities(profile).First(), i == 0
                    ? Content.Shared.Mobs.MobState.Critical
                    : Content.Shared.Mobs.MobState.Dead);
            }
        });

        await Pair.RunSeconds(2);

        await Server.WaitAssertion(() =>
        {
            Assert.That(missions.TryGetActiveMission(profiles[0], out _, out var status), Is.True);
            Assert.That(status, Is.EqualTo(NCFixerMissionStatus.AwaitingPayment), "Down but alive: done.");
            Assert.That(reputation.GetReputation(profiles[0]), Is.EqualTo(13));
            Assert.That(missions.TryGetActiveMission(profiles[1], out _, out _), Is.False, "Dead debtor: the job failed.");
            Assert.That(reputation.GetReputation(profiles[1]), Is.EqualTo(6));
        });
    }

    /// <summary>The debtor itself is a human whose state NC medicine drives; it must at least spawn as a guard.</summary>
    [Test]
    public async Task DebtorSpawnsAsTarget()
    {
        var missions = Server.System<NCFixerMissionSystem>();
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var coords = map.GridCoords;
            var fixerUid = SEntMan.SpawnEntity("NCFixerVlad", coords);
            SEntMan.SpawnEntity("NCMissionMarkerObjectiveNeutral", coords.Offset(new System.Numerics.Vector2(8, 0)));
            var (worker, profile) = SpawnWorker(coords, 900020);
            var fixer = new Entity<NCFixerComponent>(fixerUid, SEntMan.GetComponent<NCFixerComponent>(fixerUid));
            Assert.That(missions.TrySetOffer("NCFixerVlad", worker, 0, "NCFixerVladDebtor"), Is.True);
            Assert.That(missions.TryAccept(fixer, 0, worker), Is.True);
            var debtor = missions.GetMissionEntities(profile).First();
            Assert.That(SEntMan.GetComponent<MetaDataComponent>(debtor).EntityPrototype?.ID, Is.EqualTo("NCMobHumanDebtor"));
            Assert.That(SEntMan.HasComponent<NCMissionGuardComponent>(debtor), "The debtor fights back when beaten.");
        });
    }

    /// <summary>Guards warn an unarmed visitor and turn hostile, as a group, on someone holding a weapon.</summary>
    /// <summary>
    /// Guards act on the visitor's standing with their faction: a neutral stranger walks by, a neutral one with a
    /// drawn gun is warned, a wary one is warned on approach, and a wary one with a gun has the whole group on them.
    /// </summary>
    [Test]
    public async Task GuardsWarnFirstAndFightArmedVisitors()
    {
        var missions = Server.System<NCFixerMissionSystem>();
        var reputation = Server.System<NCStreetReputationSystem>();
        var standing = Server.System<Content.Server._NC.Factions.NCFactionStandingSystem>();
        var hands = Server.System<Content.Shared.Hands.EntitySystems.SharedHandsSystem>();
        var map = await Pair.CreateTestMap();
        EntityUid stranger = default;
        EntityUid wary = default;
        EntityUid armedStranger = default;
        EntityUid armedWary = default;
        List<EntityUid> guards = new();

        await Server.WaitAssertion(() =>
        {
            var coords = map.GridCoords;
            var fixerUid = SEntMan.SpawnEntity("NCFixerInsider", coords);
            SEntMan.SpawnEntity("NCFixerDeadDropInsider", coords.Offset(new System.Numerics.Vector2(1, 0)));
            SEntMan.SpawnEntity("NCMissionMarkerObjectiveTygerClaws", coords.Offset(new System.Numerics.Vector2(10, 0)));
            var (worker, profile) = SpawnWorker(coords, 900003);
            reputation.AddReputation(profile, 10);
            var fixer = new Entity<NCFixerComponent>(fixerUid, SEntMan.GetComponent<NCFixerComponent>(fixerUid));
            Assert.That(missions.TrySetOffer("NCFixerInsider", worker, 0, "NCFixerInsiderTygerNames"), Is.True);
            Assert.That(missions.TryAccept(fixer, 0, worker), Is.True);
            guards = missions.GetMissionEntities(profile).Where(uid => SEntMan.HasComponent<NCMissionGuardComponent>(uid)).ToList();
            Assert.That(guards, Is.Not.Empty);

            var post = SEntMan.GetComponent<TransformComponent>(guards[0]).Coordinates;
            (stranger, _) = SpawnWorker(post.Offset(new System.Numerics.Vector2(0, 3)), 900004);
            (wary, _) = SpawnWorker(post.Offset(new System.Numerics.Vector2(0, -3)), 900005);
            (armedStranger, _) = SpawnWorker(post.Offset(new System.Numerics.Vector2(3, 0)), 900006);
            (armedWary, _) = SpawnWorker(post.Offset(new System.Numerics.Vector2(-3, 0)), 900007);
            standing.ChangeStanding(wary, "TygerClaws", -40, ripple: false);
            standing.ChangeStanding(armedWary, "TygerClaws", -40, ripple: false);

            foreach (var holder in new[] { armedStranger, armedWary })
            {
                var gun = SEntMan.SpawnEntity("NCWeaponPistolStreetmaster", SEntMan.GetComponent<TransformComponent>(holder).Coordinates);
                Assert.That(hands.TryPickupAnyHand(holder, gun), Is.True);
            }
        });

        await Pair.RunSeconds(1);

        await Server.WaitAssertion(() =>
        {
            var guard = SEntMan.GetComponent<NCMissionGuardComponent>(guards[0]);
            Assert.Multiple(() =>
            {
                Assert.That(guard.Warned.ContainsKey(stranger), Is.False, "A neutral stranger with empty hands walks by.");
                Assert.That(guard.Warned.ContainsKey(wary), "A wary visitor is warned on approach.");
                Assert.That(guard.Hostile.Contains(wary), Is.False, "Warned, not attacked yet.");
                Assert.That(guard.Warned.ContainsKey(armedStranger), "A drawn gun gets a neutral stranger warned.");
                Assert.That(guard.Hostile.Contains(armedStranger), Is.False, "Before the guard's patience runs out.");
            });

            foreach (var uid in guards)
            {
                Assert.That(SEntMan.GetComponent<NCMissionGuardComponent>(uid).Hostile.Contains(armedWary),
                    "The whole group turns on an armed visitor they already distrust.");
            }
        });
    }

    /// <summary>
    /// The people at a talk are the other side of the job, not its opponents: a crew member they distrust still
    /// walks right up to the partner and stands there unharmed past the guards' patience, and only a drawn weapon
    /// gets them warned and then attacked.
    /// </summary>
    [Test]
    public async Task TalkGuardsLetTheCrewWalkUpUnarmed()
    {
        var missions = Server.System<NCFixerMissionSystem>();
        var guardSystem = Server.System<NCMissionGuardSystem>();
        var reputation = Server.System<NCStreetReputationSystem>();
        var standing = Server.System<Content.Server._NC.Factions.NCFactionStandingSystem>();
        var hands = Server.System<Content.Shared.Hands.EntitySystems.SharedHandsSystem>();
        var transform = Server.System<SharedTransformSystem>();
        var map = await Pair.CreateTestMap();
        EntityUid worker = default;
        var profile = 0;
        List<EntityUid> guards = new();

        await Server.WaitAssertion(() =>
        {
            var coords = map.GridCoords;
            var fixerUid = SEntMan.SpawnEntity("NCFixerHarry", coords);
            SEntMan.SpawnEntity("NCMissionMarkerObjectiveRedlineBar", coords.Offset(new System.Numerics.Vector2(10, 0)));
            SEntMan.SpawnEntity("NCMissionMarkerGuardRedlineBar", coords.Offset(new System.Numerics.Vector2(11, 1)));
            (worker, profile) = SpawnWorker(coords, 900021);
            reputation.AddReputation(profile, 20);
            // Distrusted by Maelstrom: away from a talk this alone gets them warned and attacked up close.
            standing.ChangeStanding(worker, "Maelstrom", -40, ripple: false);

            var fixer = new Entity<NCFixerComponent>(fixerUid, SEntMan.GetComponent<NCFixerComponent>(fixerUid));
            Assert.That(missions.TryAcceptMission(fixer, "NCHopeMeet", worker), Is.True);
            guards = missions.GetMissionEntities(profile)
                .Where(uid => SEntMan.HasComponent<NCMissionGuardComponent>(uid))
                .ToList();
            var partner = guards.Single(uid =>
                SEntMan.HasComponent<Content.Shared._NC.Fixers.Conversation.NCConversationComponent>(uid));
            Assert.That(guards, Has.Count.GreaterThan(1), "Ripper has his crowd around him.");

            // Right next to Ripper, unarmed, as anyone who wants to talk to him has to stand.
            transform.SetCoordinates(worker, SEntMan.GetComponent<TransformComponent>(partner).Coordinates
                .Offset(new System.Numerics.Vector2(1, 0)));
            foreach (var uid in guards)
            {
                Assert.That(guardSystem.GetAttitude((uid, SEntMan.GetComponent<NCMissionGuardComponent>(uid)), worker),
                    Is.EqualTo(NCFactionAttitude.Neutral), "The crew came to talk.");
            }
        });

        // Well past the guards' patience.
        await Pair.RunSeconds(8);

        await Server.WaitAssertion(() =>
        {
            foreach (var uid in guards)
            {
                Assert.That(SEntMan.GetComponent<NCMissionGuardComponent>(uid).Hostile.Contains(worker), Is.False,
                    "Standing at the talk unarmed is no reason to shoot.");
            }

            Assert.That(missions.GetMissionEntities(profile), Is.Not.Empty, "The talk is still on.");

            var gun = SEntMan.SpawnEntity("NCWeaponPistolStreetmaster", SEntMan.GetComponent<TransformComponent>(worker).Coordinates);
            Assert.That(hands.TryPickupAnyHand(worker, gun), Is.True);
        });

        // Warned for the drawn gun, then attacked once the patience runs out.
        await Pair.RunSeconds(8);

        await Server.WaitAssertion(() =>
        {
            Assert.That(guards.Any(uid => SEntMan.GetComponent<NCMissionGuardComponent>(uid).Hostile.Contains(worker)),
                "A gun kept out at the talk still starts a fight.");
        });
    }

    /// <summary>Every defender of every encounter spawns with its gear.</summary>
    [Test]
    public async Task EncounterMobsSpawn()
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            foreach (var encounter in SProtoMan.EnumeratePrototypes<NCFixerEncounterPrototype>())
            {
                foreach (var entry in encounter.Entries)
                {
                    var mob = SEntMan.SpawnEntity(entry.Mob, map.GridCoords);
                    Assert.That(SEntMan.HasComponent<Content.Shared.NPC.Components.NpcFactionMemberComponent>(mob), $"{encounter.ID}: {entry.Mob}");
                    SEntMan.DeleteEntity(mob);
                }
            }
        });
    }

    /// <summary>Recon completes only once someone has stood at every point of the gang's ground.</summary>
    [Test]
    public async Task ReconNeedsEveryPoint()
    {
        var missions = Server.System<NCFixerMissionSystem>();
        var reputation = Server.System<NCStreetReputationSystem>();
        var transform = Server.System<SharedTransformSystem>();
        var map = await Pair.CreateTestMap();
        var points = new List<EntityUid>();
        EntityUid scout = default;
        var profile = 0;

        await Server.WaitAssertion(() =>
        {
            var coords = map.GridCoords;
            var fixerUid = SEntMan.SpawnEntity("NCFixerTabitha", coords);
            for (var i = 0; i < 3; i++)
                points.Add(SEntMan.SpawnEntity("NCMissionMarkerObjectiveBozos", coords.Offset(new System.Numerics.Vector2(8 + i * 6, 0))));
            (scout, profile) = SpawnWorker(coords, 900030);
            var fixer = new Entity<NCFixerComponent>(fixerUid, SEntMan.GetComponent<NCFixerComponent>(fixerUid));
            Assert.That(missions.TrySetOffer("NCFixerTabitha", scout, 0, "NCFixerTabithaTurfBozos"), Is.True);
            // A tier II job: the scout needs some street reputation first.
            reputation.AddReputation(profile, 10);
            Assert.That(missions.TryAccept(fixer, 0, scout), Is.True);
            transform.SetCoordinates(scout, SEntMan.GetComponent<TransformComponent>(points[0]).Coordinates);
            transform.SetCoordinates(SpawnWorker(coords, 900031).Worker, SEntMan.GetComponent<TransformComponent>(points[1]).Coordinates);
        });

        await Pair.RunSeconds(2);
        await Server.WaitAssertion(() =>
        {
            Assert.That(missions.TryGetActiveMission(profile, out _, out var status), Is.True);
            Assert.That(status, Is.EqualTo(NCFixerMissionStatus.Active), "One point is still unscouted.");
            transform.SetCoordinates(scout, SEntMan.GetComponent<TransformComponent>(points[2]).Coordinates);
        });

        await Pair.RunSeconds(2);
        await Server.WaitAssertion(() =>
        {
            Assert.That(missions.TryGetActiveMission(profile, out _, out var status), Is.True);
            Assert.That(status, Is.EqualTo(NCFixerMissionStatus.AwaitingPayment), "All three points scouted.");
        });
    }

    /// <summary>
    /// The Militech operations board takes only Militech staff, and a finished job funds the field office and HQ
    /// instead of paying the taker.
    /// </summary>
    [Test]
    public async Task EmployerBoardFundsTheCorporation()
    {
        var missions = Server.System<NCFixerMissionSystem>();
        var transform = Server.System<SharedTransformSystem>();
        var bank = Server.System<Content.Server._NC.Bank.NCBankSystem>();
        await PoolManager.WaitUntil(Server, () => bank.Ready);
        bank.TryGetDepartmentAccount("Militech", out var office);
        bank.TryGetDepartmentAccount("MilitechHQ", out var hq);
        var officeStart = office.Balance;
        var hqStart = hq.Balance;
        var map = await Pair.CreateTestMap();
        var points = new List<EntityUid>();
        EntityUid scout = default;
        var profile = 0;

        await Server.WaitAssertion(() =>
        {
            var coords = map.GridCoords;
            var fixerUid = SEntMan.SpawnEntity("NCFixerMilitechOps", coords);
            for (var i = 0; i < 3; i++)
                points.Add(SEntMan.SpawnEntity("NCMissionMarkerObjectiveArasakaRemnant", coords.Offset(new System.Numerics.Vector2(8 + i * 6, 0))));
            (scout, profile) = SpawnWorker(coords, 900040);
            var fixer = new Entity<NCFixerComponent>(fixerUid, SEntMan.GetComponent<NCFixerComponent>(fixerUid));
            Assert.That(missions.TrySetOffer("NCFixerMilitechOps", scout, 0, "NCMilitechContractVaultRecon"), Is.True);
            Assert.That(missions.TryAccept(fixer, 0, scout), Is.False, "Only Militech staff take board jobs.");

            var minds = Server.System<SharedMindSystem>();
            Assert.That(minds.TryGetMind(scout, out var mindId, out _), Is.True);
            Server.System<Content.Shared.Roles.SharedRoleSystem>().MindAddJobRole(mindId, jobPrototype: "MilitechOperative");
            Assert.That(missions.TryAccept(fixer, 0, scout), Is.True);
        });

        foreach (var point in points)
        {
            await Server.WaitPost(() => transform.SetCoordinates(scout, SEntMan.GetComponent<TransformComponent>(point).Coordinates));
            await Pair.RunSeconds(2);
        }

        await Server.WaitAssertion(() =>
        {
            Assert.That(missions.TryGetActiveMission(profile, out _, out _), Is.False, "Paid on completion, nothing to collect.");
            Assert.That(office.Balance, Is.EqualTo(officeStart + 6000), "Half to the field office.");
            Assert.That(hq.Balance, Is.EqualTo(hqStart + 6000), "Half to HQ.");
        });
    }

    /// <summary>A peace offering job fails the moment the gang turns hostile.</summary>
    [Test]
    public async Task TruceFailsWhenTheGangTurns()
    {
        var missions = Server.System<NCFixerMissionSystem>();
        var reputation = Server.System<NCStreetReputationSystem>();
        var map = await Pair.CreateTestMap();
        var profile = 0;

        await Server.WaitAssertion(() =>
        {
            var coords = map.GridCoords;
            var fixerUid = SEntMan.SpawnEntity("NCFixerTabitha", coords);
            SEntMan.SpawnEntity("NCMissionMarkerDeadDropValentinos", coords.Offset(new System.Numerics.Vector2(10, 0)));
            var (worker, p) = SpawnWorker(coords, 900040);
            profile = p;
            reputation.AddReputation(profile, 10);
            var fixer = new Entity<NCFixerComponent>(fixerUid, SEntMan.GetComponent<NCFixerComponent>(fixerUid));
            Assert.That(missions.TrySetOffer("NCFixerTabitha", worker, 0, "NCFixerTabithaTruceValentinos"), Is.True);
            Assert.That(missions.TryAccept(fixer, 0, worker), Is.True);
            var guard = missions.GetMissionEntities(profile).First(uid => SEntMan.HasComponent<NCMissionGuardComponent>(uid));
            SEntMan.GetComponent<NCMissionGuardComponent>(guard).Hostile.Add(worker);
        });

        await Pair.RunSeconds(2);
        await Server.WaitAssertion(() =>
        {
            Assert.That(missions.TryGetActiveMission(profile, out _, out _), Is.False, "The truce is off.");
            Assert.That(reputation.GetReputation(profile), Is.EqualTo(10 - 6));
        });
    }

    /// <summary>The gang fighting a stranger is no fault of the crew: the truce holds.</summary>
    [Test]
    public async Task TruceHoldsWhenTheGangTurnsOnAStranger()
    {
        var missions = Server.System<NCFixerMissionSystem>();
        var reputation = Server.System<NCStreetReputationSystem>();
        var map = await Pair.CreateTestMap();
        var profile = 0;

        await Server.WaitAssertion(() =>
        {
            var coords = map.GridCoords;
            var fixerUid = SEntMan.SpawnEntity("NCFixerTabitha", coords);
            SEntMan.SpawnEntity("NCMissionMarkerDeadDropValentinos", coords.Offset(new System.Numerics.Vector2(10, 0)));
            var (worker, p) = SpawnWorker(coords, 900041);
            profile = p;
            var (stranger, _) = SpawnWorker(coords.Offset(new System.Numerics.Vector2(10, 2)), 900042);
            reputation.AddReputation(profile, 10);
            var fixer = new Entity<NCFixerComponent>(fixerUid, SEntMan.GetComponent<NCFixerComponent>(fixerUid));
            Assert.That(missions.TrySetOffer("NCFixerTabitha", worker, 0, "NCFixerTabithaTruceValentinos"), Is.True);
            Assert.That(missions.TryAccept(fixer, 0, worker), Is.True);
            var guard = missions.GetMissionEntities(profile).First(uid => SEntMan.HasComponent<NCMissionGuardComponent>(uid));
            SEntMan.GetComponent<NCMissionGuardComponent>(guard).Hostile.Add(stranger);
        });

        await Pair.RunSeconds(2);
        await Server.WaitAssertion(() =>
        {
            Assert.That(missions.TryGetActiveMission(profile, out _, out _), Is.True, "The truce still stands.");
        });
    }

    /// <summary>Money wired to a fee-free shell company arrives whole and the payer pays no fee.</summary>
    [Test]
    public async Task ShellCompanyTransfersCarryNoFee()
    {
        var bank = Server.System<Content.Server._NC.Bank.NCBankSystem>();
        await PoolManager.WaitUntil(Server, () => bank.Ready);
        bank.TryGetDepartmentAccount("NCPD", out var ncpd);
        bank.TryGetDepartmentAccount("NCFixerVanceShell", out var shell);
        var ncpdStart = ncpd.Balance;
        var shellStart = shell.Balance;

        Content.Server._NC.Bank.NCBankTransferResult? result = null;
        await Server.WaitPost(async () => result = await bank.TryTransferAsync(ncpd, shell.Number, 1000, null));
        await PoolManager.WaitUntil(Server, () => result != null);
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(Content.Server._NC.Bank.NCBankTransferResult.Success));
            Assert.That(ncpd.Balance, Is.EqualTo(ncpdStart - 1000), "No fee on the way to the shell company.");
            Assert.That(shell.Balance, Is.EqualTo(shellStart + 1000));
        });
    }
}

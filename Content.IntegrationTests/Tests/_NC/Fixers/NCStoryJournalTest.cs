// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server._NC.Fixers;
using Content.Server._NC.Fixers.Story;
using Content.Server._NC.Identity;
using Content.Shared._NC.Fixers;
using Content.Shared._NC.Fixers.Story;
using Content.Shared._NC.Identity;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests._NC.Fixers;

/// <summary>
/// A story stays in the character's job window from chapter to chapter: it says whom to meet and where, the
/// meeting starts the chapter's job by itself, and a choice names every way forward with its fixer.
/// </summary>
[TestFixture]
[TestOf(typeof(NCStorylineSystem))]
[NonParallelizable]
public sealed class NCStoryJournalTest : GameTest
{
    [TestPrototypes]
    private const string Prototypes = @"
- type: ncFixerMission
  id: NCTestStoryBeatingVlad
  fixer: NCFixerVlad
  tier: NCMissionTierModerate
  kind: Beating
  name: nc-fixer-mission-vlad-debtor
  owner: Neutral
  item: NCTestStoryDummy
  reward: 100
  weight: 0

- type: ncFixerMission
  id: NCTestStoryBeatingVladAgain
  fixer: NCFixerVlad
  tier: NCMissionTierModerate
  kind: Beating
  name: nc-fixer-mission-vlad-debtor
  owner: Neutral
  item: NCTestStoryDummy
  reward: 100
  weight: 0

- type: ncFixerMission
  id: NCTestStoryBeatingTabitha
  fixer: NCFixerTabitha
  tier: NCMissionTierModerate
  kind: Beating
  name: nc-fixer-mission-vlad-debtor
  owner: Neutral
  item: NCTestStoryDummy
  reward: 100
  weight: 0

- type: entity
  id: NCTestStoryDummy
  components:
  - type: MobState
    allowedStates: [ Alive, Critical, Dead ]

- type: ncStoryline
  id: NCTestStory
  name: nc-story-hope-ripper-name
  chapters:
  - id: meet
    title: nc-story-hope-chapter-intro
    options:
    - mission: NCTestStoryBeatingVlad
      next: fork
  - id: fork
    title: nc-story-hope-chapter-choice
    options:
    - mission: NCTestStoryBeatingVladAgain
      choice: nc-story-hope-choice-con
    - mission: NCTestStoryBeatingTabitha
      choice: nc-story-hope-choice-bullets
";

    // Stories count active world time, and the world clock only runs in a real round.
    public override PoolSettings PoolSettings => new()
    {
        DummyTicker = false,
        Connected = false,
        InLobby = true,
        Dirty = true,
    };

    [Test]
    public async Task TheStoryStaysInTheJournalAndAMeetingStartsTheJob()
    {
        var stories = Server.System<NCStorylineSystem>();
        var missions = Server.System<NCFixerMissionSystem>();
        var minds = Server.System<SharedMindSystem>();
        const int profile = 990311;

        Server.CfgMan.SetCVar(Content.Shared.CCVar.CCVars.GameMap, "NCALifeTest");
        var ticker = Server.System<Content.Server.GameTicking.GameTicker>();
        await Server.WaitPost(() => ticker.StartRound());
        var clock = Server.System<Content.Server._NC.LivingCity.Time.NCActiveWorldTimeSystem>();
        for (var i = 0; i < 40 && !clock.IsReady; i++)
            await Pair.RunTicksSync(15);
        Assert.That(clock.IsReady, Is.True, "the world clock runs in a round");
        var map = await Pair.CreateTestMap();

        await Server.WaitAssertion(() =>
        {
            var coords = map.GridCoords;
            var vladUid = SEntMan.SpawnEntity("NCFixerVlad", coords);
            SEntMan.SpawnEntity("NCFixerTabitha", coords.Offset(new System.Numerics.Vector2(2, 0)));
            SEntMan.SpawnEntity("NCMissionMarkerObjectiveNeutral", coords.Offset(new System.Numerics.Vector2(8, 0)));
            var worker = SEntMan.SpawnEntity("MobHuman", coords);
            SEntMan.EnsureComponent<MindContainerComponent>(worker);
            var mind = minds.CreateMind(null).Owner;
            minds.TransferTo(mind, worker);
            SEntMan.EnsureComponent<NCCharacterIdentityComponent>(mind).CharacterId = new NCCharacterId(profile);
            var vlad = new Entity<NCFixerComponent>(vladUid, SEntMan.GetComponent<NCFixerComponent>(vladUid));

            stories.LoadEmptyState(profile);
            Assert.That(stories.BuildJournal(profile), Is.Empty, "A story not begun is not in the journal.");

            Assert.That(stories.TrySetChapter(profile, "NCTestStory", "meet"), Is.True);
            var meeting = stories.BuildJournal(profile).Single();
            Assert.Multiple(() =>
            {
                Assert.That(meeting.Step, Is.EqualTo(NCStoryStep.Meeting));
                Assert.That(meeting.Options.Single().Fixer.Id, Is.EqualTo("NCFixerVlad"));
                Assert.That(meeting.Options.Single().Place, Is.Not.Null, "The journal says where the fixer stands.");
            });

            // Opening the fixer's window is the meeting: the chapter's job starts without picking it from a list.
            SEntMan.EventBus.RaiseEvent(EventSource.Local, new NCFixerOpenedEvent(vlad, worker));
            Assert.That(missions.TryGetCurrentMission(profile, out var taken, out _), Is.True);
            Assert.That(taken.Id, Is.EqualTo("NCTestStoryBeatingVlad"));
            Assert.That(stories.BuildJournal(profile).Single().Step, Is.EqualTo(NCStoryStep.Working));

            // The next chapter is a choice: both fixers are named, but not what each way is.
            Assert.That(stories.TrySetChapter(profile, "NCTestStory", "fork"), Is.True);
            var choice = stories.BuildJournal(profile).Single();
            Assert.Multiple(() =>
            {
                Assert.That(choice.Step, Is.EqualTo(NCStoryStep.Choice));
                Assert.That(choice.Options.Select(option => option.Fixer.Id),
                    Is.EquivalentTo(new[] { "NCFixerVlad", "NCFixerTabitha" }));
                Assert.That(choice.Busy, Is.True, "The job still running is called out.");
            });
        });
    }

    /// <summary>
    /// The NCPD case is the precinct's own: Olivia pitches it to an officer and not to a passer-by, and an
    /// officer who is off the force this round sees the chapter as off duty.
    /// </summary>
    [Test]
    public async Task ThePrecinctStoryIsForNcpdOnly()
    {
        var stories = Server.System<NCStorylineSystem>();
        var minds = Server.System<SharedMindSystem>();
        const int officerProfile = 990321;
        const int civilianProfile = 990322;

        Server.CfgMan.SetCVar(Content.Shared.CCVar.CCVars.GameMap, "NCALifeTest");
        var ticker = Server.System<Content.Server.GameTicking.GameTicker>();
        await Server.WaitPost(() => ticker.StartRound());
        var clock = Server.System<Content.Server._NC.LivingCity.Time.NCActiveWorldTimeSystem>();
        for (var i = 0; i < 40 && !clock.IsReady; i++)
            await Pair.RunTicksSync(15);
        Assert.That(clock.IsReady, Is.True, "the world clock runs in a round");
        var map = await Pair.CreateTestMap();

        await Server.WaitAssertion(() =>
        {
            var coords = map.GridCoords;
            SEntMan.SpawnEntity("NCFixerOlivia", coords);

            EntityUid Spawn(int profile, string job)
            {
                var body = SEntMan.SpawnEntity("MobHuman", coords);
                SEntMan.EnsureComponent<MindContainerComponent>(body);
                var mind = minds.CreateMind(null).Owner;
                minds.TransferTo(mind, body);
                SEntMan.EnsureComponent<NCCharacterIdentityComponent>(mind).CharacterId = new NCCharacterId(profile);
                if (job != null)
                    Server.System<Content.Shared.Roles.SharedRoleSystem>().MindAddJobRole(mind, jobPrototype: job);
                stories.LoadEmptyState(profile);
                return body;
            }

            var officer = Spawn(officerProfile, "NCPDInspector");
            var civilian = Spawn(civilianProfile, null);

            var officerOffers = new NCFixerCollectStoryOffersEvent("NCFixerOlivia", officer);
            SEntMan.EventBus.RaiseEvent(EventSource.Local, officerOffers);
            Assert.That(officerOffers.Offers.Any(offer => offer.Storyline.Id == "NCStoryNCPDTwoAm" && offer.Chapter == "scene"),
                Is.True, "an officer is offered the case");

            var civilianOffers = new NCFixerCollectStoryOffersEvent("NCFixerOlivia", civilian);
            SEntMan.EventBus.RaiseEvent(EventSource.Local, civilianOffers);
            Assert.That(civilianOffers.Offers, Is.Empty, "a passer-by is not");

            // Someone who started the case on the force and comes back as a civilian finds it waiting.
            Assert.That(stories.TrySetChapter(civilianProfile, "NCStoryNCPDTwoAm", "depot"), Is.True);
            Assert.That(stories.BuildJournal(civilianProfile, civilian).Single().Step, Is.EqualTo(NCStoryStep.OffDuty));
            Assert.That(stories.TrySetChapter(officerProfile, "NCStoryNCPDTwoAm", "depot"), Is.True);
            Assert.That(stories.BuildJournal(officerProfile, officer).Single().Step, Is.EqualTo(NCStoryStep.Meeting));
        });
    }

    /// <summary>
    /// A story runs once per round: the one who begins it holds it with their team, and for anyone else it is
    /// gone until the next round or until an admin resets it.
    /// </summary>
    [Test]
    public async Task AStoryBegunThisRoundBelongsToItsTeam()
    {
        var stories = Server.System<NCStorylineSystem>();
        var minds = Server.System<SharedMindSystem>();
        const int firstProfile = 990331;
        const int secondProfile = 990332;

        Server.CfgMan.SetCVar(Content.Shared.CCVar.CCVars.GameMap, "NCALifeTest");
        var ticker = Server.System<Content.Server.GameTicking.GameTicker>();
        await Server.WaitPost(() => ticker.StartRound());
        var clock = Server.System<Content.Server._NC.LivingCity.Time.NCActiveWorldTimeSystem>();
        for (var i = 0; i < 40 && !clock.IsReady; i++)
            await Pair.RunTicksSync(15);
        Assert.That(clock.IsReady, Is.True, "the world clock runs in a round");
        var map = await Pair.CreateTestMap();

        await Server.WaitAssertion(() =>
        {
            var coords = map.GridCoords;
            SEntMan.SpawnEntity("NCFixerOlivia", coords);

            EntityUid Spawn(int profile)
            {
                var body = SEntMan.SpawnEntity("MobHuman", coords);
                SEntMan.EnsureComponent<MindContainerComponent>(body);
                var mind = minds.CreateMind(null).Owner;
                minds.TransferTo(mind, body);
                SEntMan.EnsureComponent<NCCharacterIdentityComponent>(mind).CharacterId = new NCCharacterId(profile);
                Server.System<Content.Shared.Roles.SharedRoleSystem>().MindAddJobRole(mind, jobPrototype: "NCPDInspector");
                stories.LoadEmptyState(profile);
                return body;
            }

            bool Offered(EntityUid body, string chapter)
            {
                var offers = new NCFixerCollectStoryOffersEvent("NCFixerOlivia", body);
                SEntMan.EventBus.RaiseEvent(EventSource.Local, offers);
                return offers.Offers.Any(offer => offer.Storyline.Id == "NCStoryNCPDTwoAm" && offer.Chapter == chapter);
            }

            var first = Spawn(firstProfile);
            var second = Spawn(secondProfile);
            Assert.That(Offered(second, "call"), Is.True, "a story nobody has begun is open to anyone who may take it");

            Assert.That(stories.TrySetChapter(firstProfile, "NCStoryNCPDTwoAm", "scene"), Is.True);
            Assert.Multiple(() =>
            {
                Assert.That(Offered(first, "scene"), Is.True, "the team goes on with its chapter");
                Assert.That(Offered(second, "call"), Is.False, "an outsider cannot start it again this round");
                Assert.That(Offered(second, "scene"), Is.False, "nor take the team's chapter");
                Assert.That(stories.BuildJournal(secondProfile, second), Is.Empty, "an outsider has no journal entry");
            });

            Assert.That(stories.TryResetStory(firstProfile, "NCStoryNCPDTwoAm"), Is.True);
            Assert.That(Offered(second, "call"), Is.True, "a reset story is open again");
        });
    }
}

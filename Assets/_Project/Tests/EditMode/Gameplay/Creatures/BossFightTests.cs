using System.Collections.Generic;
using System.Linq;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Content;
using Novent.Gameplay.Creatures;
using Novent.Tests.Gameplay.Content;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Story;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Creatures
{
    public class BossFightTests
    {
        private const string North = "BS-1:NEO-N";

        private readonly List<CreatureHitEvent> _hits = new();
        private readonly List<BossDefeatedEvent> _defeats = new();
        private readonly HashSet<PlayerId> _home = new();
        private CreatureTestWorld _world;

        [SetUp]
        public void SetUp()
        {
            _home.Clear();
            _world = new CreatureTestWorld(isExact: true, useProjectTables: true, isHome: _home.Contains);
            _hits.Clear();
            _defeats.Clear();
            EventBus<CreatureHitEvent>.Subscribe(_hits.Add);
            EventBus<BossDefeatedEvent>.Subscribe(_defeats.Add);
        }

        [TearDown]
        public void TearDown()
        {
            _world.Dispose();
        }

        [Test]
        public void Boss_NobodyInTheRoom_Waits()
        {
            Start(38f, 6f);

            _world.Run(5f);

            Assert.That(_world.System.Boss.IsFighting, Is.False);
            Assert.That(_world.System.Active.Select(c => c.Id), Is.EquivalentTo(new[] { "BS-1", North, "BS-1:NEO-S", "BS-1:NEO-E" }));
        }

        [TestCase(1, 1f)]
        [TestCase(2, 1.6f)]
        public void Boss_FightStarts_ScalesCoreAndEveryAnchorByOutsideCrew(int crewCount, float scale)
        {
            Start(42f, 6f);
            if (crewCount == 2)
            {
                _world.AddPlayer(38f, 6f);
            }

            _world.Step();

            Assert.That(Fight.Body.MaxHp, Is.EqualTo(Fight.Definition.CoreHp * scale).Within(0.001f));
            Assert.That(Fight.Body.Hp, Is.EqualTo(Fight.Body.MaxHp));
            foreach (var anchor in Fight.Anchors)
            {
                Assert.That(anchor.MaxHp, Is.EqualTo(Fight.Definition.AnchorHp * scale).Within(0.001f));
                Assert.That(anchor.Hp, Is.EqualTo(anchor.MaxHp));
            }
        }

        [Test]
        public void Boss_SecondPlayerBoards_KeepsDamageAndScaleUntilNextFight()
        {
            var host = Start(42f, 6f);
            var guest = _world.AddPlayer(38f, 6f);
            _world.Hit(North, 5f);
            var coreMax = Fight.Body.MaxHp;
            var anchorHp = Target(North).Hp;
            var anchorMax = Target(North).MaxHp;

            // Boarding is recorded even while the remote flyer remains in the roster.
            _home.Add(guest.Owner);
            _world.Step();
            Assert.That(Fight.IsFighting, Is.True);
            Assert.That(Fight.Body.MaxHp, Is.EqualTo(coreMax));
            Assert.That(Target(North).Hp, Is.EqualTo(anchorHp));
            Assert.That(Target(North).MaxHp, Is.EqualTo(anchorMax));

            host.Position = new Vector2(38f, 6f);
            _world.Run(10.1f);
            Assert.That(Fight.IsFighting, Is.False);
            host.Position = new Vector2(42f, 6f);
            _world.Step();
            Assert.That(Fight.IsFighting, Is.True);
            Assert.That(Fight.Body.MaxHp, Is.EqualTo(Fight.Definition.CoreHp));
            Assert.That(Target(North).Hp, Is.EqualTo(Fight.Definition.AnchorHp));
        }

        [Test]
        public void Boss_NearestFlyerSuffocates_TargetsTeammateAndKeepsFightProgress()
        {
            var near = Start(46f, 6f);
            var teammate = _world.AddPlayer(42f, 6f);
            _world.Step();
            Assert.That(Fight.Target, Is.SameAs(near));
            _world.Hit(North, 999f);

            near.Oxygen = 0f;
            _world.Run(10.1f);

            Assert.That(Fight.Target, Is.SameAs(teammate));
            Assert.That(Fight.IsFighting, Is.True);
            Assert.That(Fight.AnchorsLeft, Is.EqualTo(2));
        }

        [Test]
        public void Anchor_HitByTheTether_LosesHpAndStartsTheFight()
        {
            Start(38f, 6f);

            _world.Hit(North, 5f);

            Assert.That(_world.System.Boss.IsFighting, Is.True);
            Assert.That(_hits[0].Amount, Is.EqualTo(5f));
        }

        [Test]
        public void Anchor_HitByAnotherTool_HasNoEffect()
        {
            Start(42f, 6f);

            _world.Hit(North, 5f, "TOL-000");

            Assert.That(_hits[0].Amount, Is.Zero);
            Assert.That(Target(North).Hp, Is.EqualTo(Target(North).MaxHp));
        }

        [Test]
        public void Body_Closed_IsNoTargetAndTakesNoDamage()
        {
            Start(42f, 6f);
            _world.Step();

            _world.Hit("BS-1", 50f);

            Assert.That(Target("BS-1").IsTargetable, Is.False);
            Assert.That(Target("BS-1").Hp, Is.EqualTo(Target("BS-1").MaxHp));
        }

        [Test]
        public void Boss_LastAnchorBreaks_CannotBeHurtUntilLoose()
        {
            Start(42f, 6f);
            _world.Step();

            BreakAnchors();

            Assert.That(_world.System.Boss.Phase, Is.EqualTo(2));
            Assert.That(_world.System.Active.Select(c => c.Id), Is.EqualTo(new[] { "BS-1" }));
            _world.Run(1.9f);
            Assert.That(Target("BS-1").Mood, Is.EqualTo(CreatureMood.Calm));
            Assert.That(_world.System.Boss.IsCoreOpen, Is.False);
            _world.Run(0.2f);
            Assert.That(Target("BS-1").Mood, Is.EqualTo(CreatureMood.Chasing));
        }

        [TestCase(3, 0, 3f)]
        [TestCase(2, 1, 3.4f)]
        [TestCase(1, 2, 3.8f)]
        public void Boss_AnchorsRemaining_ControlsTurnIntervalAndWhipsWithoutSummons(int anchors, int whips, float interval)
        {
            Start(42f, 6f).IsInvulnerable = true;
            foreach (var anchor in _world.System.Active.Where(part => part.Id != GameIds.Boss).Take(3 - anchors).ToArray())
            {
                _world.Hit(anchor.Id, 999f);
            }

            var attacks = new List<string>();
            var starts = new List<float>();
            Until(() =>
            {
                if (Run.Phase == AttackPhase.Telegraph && Run.Elapsed == 0f)
                {
                    attacks.Add(Run.Definition.Id);
                    starts.Add(_world.Time);
                }
                return attacks.Count == whips + 2;
            });
            Assert.That(attacks, Is.EqualTo(new[] { "scrapmaw_stab" }
                .Concat(Enumerable.Repeat("scrapmaw_whip", whips)).Append("scrapmaw_stab")));
            var comboSeconds = 1.75f + whips * 1.65f;
            Assert.That(starts.Last() - starts[0], Is.EqualTo(Mathf.Max(interval, comboSeconds)).Within(0.06f));
            Assert.That(Summoned(), Is.Empty);
        }

        [Test]
        public void Boss_AnchorBreaksDuringWarning_CancelsTheTurnAndRests()
        {
            Start(42f, 6f);
            Until(() => Run.Phase == AttackPhase.Telegraph);
            _world.Hit(North, 999f);

            Assert.That(Run.IsRunning, Is.False);
            Assert.That(Fight.AnchorBreakRestRemaining, Is.EqualTo(1.5f));
            _world.Run(1.5f);
            Assert.That(Run.IsRunning, Is.False);
            _world.Step();
            Assert.That(Run.Definition.Id, Is.EqualTo("scrapmaw_stab"));
        }

        [TestCase(6f, true)]
        [TestCase(7.3f, false)]
        public void Stab_AfterAimLocks_HitsOnlyInTheWarnedStrip(float z, bool hits)
        {
            var player = Start(42f, 6f);
            Until(() => Run.Phase == AttackPhase.Telegraph);
            Assert.That(Fight.Body.Attack.Value.Width, Is.EqualTo(1.6f));
            player.Position = new Vector2(42f, z);
            _world.Run(1.3f);
            Assert.That(player.Hits.Count, Is.EqualTo(hits ? 1 : 0));
        }

        [TestCase(TripOutcome.OutOfOxygen, 1, 1.05f)]
        [TestCase(TripOutcome.OutOfOxygen, 6, 1.25f)]
        [TestCase(TripOutcome.Abandoned, 1, 1f)]
        [TestCase(TripOutcome.Returned, 1, 1f)]
        public void Boss_TripEndsDuringFight_AddsWarningTimeOnlyForOxygenLoss(TripOutcome outcome, int attempts, float expected)
        {
            Start(42f, 6f);
            for (var i = 0; i < attempts; i++)
            {
                _world.Step();
                _world.System.EndTrip();
                _world.System.RecordTripOutcome(outcome);
                _world.StartTrip(CreatureTestWorld.Cinder());
            }
            Until(() => Run.Phase == AttackPhase.Telegraph);

            Assert.That(Run.TelegraphSeconds, Is.EqualTo(expected).Within(0.001f));
            Assert.That(Run.Definition.OxygenDamage, Is.EqualTo(9f));
            Assert.That(Fight.Body.MaxHp, Is.EqualTo(72f));
        }

        [Test]
        public void Boss_LossesSavedAndLoaded_KeepTheLongerWarning()
        {
            Start(42f, 6f);
            _world.Step();
            _world.System.EndTrip();
            _world.System.RecordTripOutcome(TripOutcome.OutOfOxygen);
            var saved = UnityEngine.JsonUtility.ToJson(_world.System.CaptureBossRetries());

            _world.System.RestoreBossRetries(UnityEngine.JsonUtility.FromJson<BossRetrySaveData>(saved));
            _world.StartTrip(CreatureTestWorld.Cinder());
            Until(() => Run.Phase == AttackPhase.Telegraph);

            Assert.That(Run.TelegraphSeconds, Is.EqualTo(1.05f).Within(0.001f));
        }

        [Test]
        public void Boss_TripFailsAfterFightHasReset_KeepsTheOriginalWarningTime()
        {
            var player = Start(42f, 6f);
            _world.Step();
            player.Position = new Vector2(38f, 6f);
            _world.Run(10.1f);
            Assert.That(Fight.IsFighting, Is.False);
            _world.System.EndTrip();
            _world.System.RecordTripOutcome(TripOutcome.OutOfOxygen);

            player.Position = new Vector2(42f, 6f);
            _world.StartTrip(CreatureTestWorld.Cinder());
            Until(() => Run.Phase == AttackPhase.Telegraph);
            Assert.That(Run.TelegraphSeconds, Is.EqualTo(1f));
        }

        [TestCase("scrapmaw_stab")]
        [TestCase("scrapmaw_whip")]
        public void Line_BeyondLengthFromCentre_WarningAndHitReachFromBodyEdge(string id)
        {
            var content = new ContentDatabase(ProjectContent.Read("Tables", "*.csv"));
            var attack = content.Attacks.Get(id);
            var body = new CreatureBody(new Vector2(10f, 20f), 2f, 0f, 0f);
            var player = _world.AddPlayer(body.Position.x + attack.Length + body.Radius + 0.1f, body.Position.y);
            var geometry = CreatureTestWorld.Belt().Geometry;
            var run = new AttackRun();
            run.Begin(attack, Vector2.right, ignoresSight: true);
            Assert.That(run.ToView(body).Value.Length, Is.EqualTo(attack.Length + body.Radius));

            run.Launch(body.Position);
            new FlyerStriker(_world.Flyers).Strike(run, body, geometry, GameIds.Boss);

            Assert.That(player.Hits, Has.Count.EqualTo(1));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Boss_RamIntoRoomLimit_OpensCoreAndRebounds(bool throughDoor)
        {
            StartLoose();
            Until(() => Run.Definition?.Id == "scrapmaw_charge_wall" && Run.Phase == AttackPhase.Active);
            // Lock in a direction that reaches the open door, or the arena limit just before its north wall.
            Fight.Body.Body.Position = new Vector2(43f, throughDoor ? 6f : 9.6f);
            Run.Direction = throughDoor ? Vector2.left : Vector2.up;
            if (!throughDoor)
            {
                // The room edge is at y=12. Probe the open section with the wall disabled.
                var wall = Fight.Geometry.Solids.Single(solid => solid.Center == new Vector2(48f, 12f));
                wall.IsBlocking = false;
            }

            Until(() => Fight.IsCoreOpen, 1f);

            Assert.That(Fight.IsRebounding, Is.True);
            Assert.That(Fight.LastImpact.Value.IsPillar, Is.False);
        }

        [Test]
        public void Boss_OpeningCharge_BrakesAtTheWallWithoutOpeningTheCore()
        {
            StartLoose();
            Until(() => Run.Definition?.Id == "scrapmaw_charge_long" && Run.Phase == AttackPhase.Active);
            Assert.That(Fight.BodyRadius, Is.EqualTo(2f));
            Assert.That(Fight.Body.Attack.Value.Width, Is.EqualTo(4f));

            Until(() => Run.Phase == AttackPhase.Recovery);

            Assert.That(Fight.Position.y, Is.EqualTo(8.3f).Within(0.09f));
            Assert.That(Fight.IsCoreOpen, Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Boss_FinalRamIntoSolid_OpensCoreAndRebounds(bool pillar)
        {
            var player = StartLoose();
            Until(() => Run.Phase == AttackPhase.Recovery);
            if (pillar)
            {
                Fight.Body.Body.Position = new Vector2(43f, 6f);
                player.Position = new Vector2(44.5f, 6f);
            }
            Until(() => Run.Definition?.Id == "scrapmaw_charge_wall");
            var start = Fight.Position;
            Until(() => Run.Phase == AttackPhase.Active);
            Assert.That(Vector2.Dot(Fight.Position - start, Run.Direction), Is.Negative, "short run needs a backstep");
            Until(() => Fight.IsCoreOpen);

            var impact = Fight.LastImpact.Value;
            Assert.That(impact.IsPillar, Is.EqualTo(pillar));
            Assert.That(Fight.CoreOpenRemaining, Is.EqualTo(5f));
            Assert.That(Fight.IsRebounding, Is.True);
            Assert.That(Fight.Body.HitRadius, Is.EqualTo(1.6f));
            Assert.That(Run.IsRunning, Is.False);
            Assert.That(Fight.RoomCoreAttack, Is.Null);
            var contact = Fight.Position;
            if (pillar)
            {
                Assert.That(Vector2.Distance(contact, Fight.RoomCorePosition), Is.EqualTo(3f).Within(0.09f));
            }
            else
            {
                Assert.That(contact.y, Is.EqualTo(9.8f).Within(0.09f));
            }
            _world.Run(0.3f);
            Assert.That(Vector2.Dot(Fight.Position - contact, impact.Direction), Is.LessThan(-0.05f));
        }

        [Test]
        public void Boss_RamHitsFlyer_CancelsRamAndClosesWithoutExposingCore()
        {
            var player = StartLoose();
            Until(() => Run.Definition?.Id == "scrapmaw_charge_wall");
            player.IsInvulnerable = false;
            Until(() => Run.Phase == AttackPhase.Recovery);

            Assert.That(player.Hits, Has.Count.EqualTo(1));
            Assert.That(Fight.LastImpact, Is.Null);
            Assert.That(Fight.IsCoreOpen, Is.False);
            Until(() => Run.Definition?.Id == "scrapmaw_tail");
            Assert.That(Fight.LastImpact, Is.Null);
        }

        [Test]
        public void Boss_LargeHitDuringOpening_StopsAtOneCrackAndStartsClosingAttack()
        {
            StartLoose();
            Until(() => Fight.IsCoreOpen);
            _world.Hit(GameIds.Boss, 999f);
            _world.Hit(GameIds.Boss, 999f);

            Assert.That(Fight.CoreCracks, Is.EqualTo(1));
            Assert.That(Fight.Body.Hp, Is.EqualTo(54f));
            Assert.That(Fight.IsCoreOpen, Is.False);
            Assert.That(Fight.Body.HitRadius, Is.EqualTo(2f));
            _world.Step();
            Assert.That(Run.Definition.Id, Is.EqualTo("scrapmaw_tail"));
        }

        [Test]
        public void Boss_RamAcrossTheRoom_ReachesTheWallBeforeActiveTimeEnds()
        {
            var player = StartLoose();
            Until(() => Run.Phase == AttackPhase.Recovery);
            Fight.Body.Body.Position = new Vector2(42.5f, 2.3f);
            player.Position = new Vector2(53.5f, 3.1f);

            Until(() => Run.Definition?.Id == "scrapmaw_charge_wall" && Run.Phase == AttackPhase.Active);
            var start = Fight.Position;
            var startedAt = _world.Time;
            var activeSeconds = Run.Definition.ActiveSeconds;
            Until(() => Fight.IsCoreOpen, activeSeconds + CreatureTestWorld.StepSeconds);

            Assert.That(Fight.Position.x - start.x, Is.GreaterThan(11f));
            Assert.That(Fight.Position.x, Is.EqualTo(53.8f).Within(0.09f));
            Assert.That(_world.Time - startedAt, Is.LessThanOrEqualTo(activeSeconds));
        }

        [TestCase(-1f)]
        [TestCase(1f)]
        public void Boss_FlyerBehindPillar_ChasesAroundEitherSideAndUsesStab(float side)
        {
            var player = StartLoose();
            player.Position = new Vector2(53f, 6f + 0.2f * side);
            _world.Run(0.5f);
            Assert.That((Fight.Position.y - 6f) * side, Is.GreaterThan(0.5f));
            Assert.That(Vector2.Distance(Fight.Position, Fight.RoomCorePosition), Is.GreaterThanOrEqualTo(2.95f));

            _world.Run(0.48f);
            Fight.Body.Body.Position = new Vector2(44.8f, 6f);
            Until(() => Run.IsRunning, 0.08f);
            Assert.That(Run.Definition.Id, Is.EqualTo("scrapmaw_stab"));
        }

        [Test]
        public void Boss_RamAimedThroughDoor_BrakesTwiceThenAimsAtFrame()
        {
            var player = StartLoose();
            Until(() => Run.Phase == AttackPhase.Recovery);
            Fight.Body.Body.Position = new Vector2(44.8f, 6f);
            player.Position = new Vector2(41f, 6f);
            var brakes = 0;
            Until(() =>
            {
                if (Run.Definition?.Id == "scrapmaw_charge_repeat" && Run.Phase == AttackPhase.Telegraph && Run.Elapsed == 0f)
                {
                    brakes++;
                }
                return Fight.IsCoreOpen;
            });

            Assert.That(brakes, Is.EqualTo(2));
            Assert.That(Fight.LastImpact.Value.IsPillar, Is.False);
            Assert.That(Mathf.Abs(Fight.LastImpact.Value.Point.y - 6f), Is.GreaterThan(0.5f));
        }

        [Test]
        public void Boss_HalfCore_RemainsClosedThroughTwoBrakesBeforeTheRam()
        {
            var player = StartLoose();
            for (var cracks = 0; cracks < 2; cracks++)
            {
                Until(() => Fight.IsCoreOpen);
                _world.Hit(GameIds.Boss, 999f);
            }
            Assert.That(Fight.Body.Hp, Is.EqualTo(36f));
            var charges = new List<string>();
            Until(() =>
            {
                if (Run.Definition?.Type == AttackShapes.Dash && Run.Phase == AttackPhase.Telegraph && Run.Elapsed == 0f)
                {
                    charges.Add(Run.Definition.Id);
                }
                return Fight.IsCoreOpen;
            });

            Assert.That(charges, Is.EqualTo(new[] { "scrapmaw_charge_long", "scrapmaw_charge_repeat", "scrapmaw_charge_wall" }));
            Assert.That(player.Hits, Is.Empty);
        }

        [Test]
        public void RoomCore_ScrapmawInRange_DischargesAtFlyersWithoutOpeningBoss()
        {
            var player = StartLoose();
            player.IsInvulnerable = false;
            player.Position = new Vector2(44.5f, 6f);
            Fight.Discharge.ChargeSeconds = 0f;
            _world.Run(1.5f);

            Assert.That(player.Hits.Any(hit => hit.Hit.SourceId == "BS-1:CORE"), Is.True);
            Assert.That(Fight.IsCoreOpen, Is.False);
        }

        [Test]
        public void Boss_EveryoneLeavesTheRoom_StartsOver()
        {
            var player = Start(41f, 6f);
            player.IsInvulnerable = true;
            _world.Run(21f);
            _world.Hit(North, 5f);

            player.Position = new Vector2(30f, 6f);
            _world.Run(9.8f);
            Assert.That(_world.System.Boss.IsFighting, Is.True);
            _world.Run(0.4f);

            Assert.That(_world.System.Boss.IsFighting, Is.False);
            Assert.That(Target(North).Hp, Is.EqualTo(Target(North).MaxHp));
            Assert.That(Summoned(), Is.Empty);
        }

        [Test]
        public void Boss_CrewGoesBackToTheBelt_StartsOverMeanwhile()
        {
            Start(41f, 6f);
            BreakAnchors();
            _world.System.EnterScene(CreatureTestWorld.Belt());
            Assert.That(_world.System.Boss, Is.Null);

            _world.Run(11f);
            _world.System.EnterScene(CreatureTestWorld.Cinder());

            Assert.That(_world.System.Boss.AnchorsLeft, Is.EqualTo(3));
        }

        [Test]
        public void Boss_Beaten_IsAnnouncedOnceAndGone()
        {
            var player = _world.AddPlayer(42f, 6f);
            var scene = CreatureTestWorld.Cinder();
            _world.StartTrip(scene);
            var pilot = new BossFightPilot(_world, player, new[] { 43.5f, 6.1f, 1.5f, 3f, 0.5f, 0.3f }, scene);

            for (var i = 0; i < 10000 && _world.System.Boss != null; i++)
            {
                pilot.Act();
                _world.Step();
            }
            _world.Run(1f);

            Assert.That(_defeats, Has.Count.EqualTo(1));
            Assert.That(_world.System.Boss, Is.Null);
            Assert.That(_world.System.Active, Is.Empty);
        }

        [Test]
        public void Boss_BeatenOnAnEarlierTrip_DoesNotReturn()
        {
            _world.Story.Flags.Add(StoryFlags.BossDefeated);

            Start(41f, 6f);

            Assert.That(_world.System.Boss, Is.Null);
            Assert.That(_world.System.Active, Is.Empty);
        }

        [Test]
        public void Boss_TwoPlayers_IsTougher()
        {
            Start(41f, 6f);
            _world.Step();
            var solo = Target("BS-1").MaxHp;

            _world.AddPlayer(41f, 8f);
            _world.StartTrip(CreatureTestWorld.Cinder());
            _world.Step();

            Assert.That(Target("BS-1").MaxHp, Is.EqualTo(solo * 1.6f).Within(0.01f));
        }

        private FakeFlyer Start(float x, float z)
        {
            var player = _world.AddPlayer(x, z);
            _world.StartTrip(CreatureTestWorld.Cinder());
            return player;
        }

        private ICreature Target(string id)
        {
            Assert.That(_world.System.TryGet(id, out var target), Is.True, id);
            return target;
        }

        private List<ICreature> Summoned()
        {
            return _world.System.Active.Where(c => c.SpeciesId == "DL-G04").ToList();
        }

        private void BreakAnchors()
        {
            foreach (var target in _world.System.Active)
            {
                if (target.Id != GameIds.Boss)
                {
                    _world.Hit(target.Id, 999f);
                }
            }
        }

        private BossFight Fight => (BossFight)_world.System.Boss;

        private AttackRun Run => Fight.Body.Run;

        private FakeFlyer StartLoose()
        {
            var player = Start(44.8f, 10.5f);
            player.IsInvulnerable = true;
            BreakAnchors();
            _world.Run(2f);
            return player;
        }

        private void Until(System.Func<bool> condition, float timeout = 20f)
        {
            var limit = _world.Time + timeout;
            do
            {
                _world.Step();
                if (condition())
                {
                    return;
                }
            }
            while (_world.Time < limit);
            Assert.Fail($"Condition not reached by {limit:F2}s, current attack: {Run.Definition?.Id} {Run.Phase}.");
        }
    }
}

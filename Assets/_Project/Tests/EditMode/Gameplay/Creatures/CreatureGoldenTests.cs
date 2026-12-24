using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Creatures
{
    /// <summary>
    /// Whole behaviours against runs recorded from the design demo with the same map, start and scripted
    /// player: the order of moods, their times, the hits and where everyone ends up.
    /// </summary>
    public class CreatureGoldenTests
    {
        private const float TimeTolerance = 0.05f;

        // One step of flight at full speed: a mode may end one step earlier or later.
        private const float PlaceTolerance = 0.1f;

        // Rounding adds up over a minute and a half of chasing.
        private const float FightTimeTolerance = 0.1f;

        private CreatureTestWorld _world;
        private List<(float Time, int Index, string Mood)> _moods;

        [SetUp]
        public void SetUp()
        {
            _world = new CreatureTestWorld(isExact: true);
            _moods = new List<(float, int, string)>();
        }

        [TearDown]
        public void TearDown()
        {
            _world.Dispose();
        }

        [Test]
        public void ArcEel_PlayerStandsStill_MatchesRecording()
        {
            Start("DL-G05", 26f, 20f, (20f, 20f, 0f));

            Record(9f);

            // Which way it circles is random, so the end and the push of the third hit may be mirrored.
            AssertMoods("eelStanding");
            AssertHits("eelStanding", pushesToCompare: 2);
        }

        [Test]
        public void ArcEel_PlayerLeavesItsTerritory_MatchesRecording()
        {
            var player = Start("DL-G05", 26f, 20f, (20f, 20f, 0f));

            Record(14f, i =>
            {
                if (i >= 60)
                {
                    player.Position = new Vector2(Mathf.Min(50f, player.Position.x + 6f * CreatureTestWorld.StepSeconds), 20f);
                }
            });

            AssertCase("eelGivesUp");
        }

        [Test]
        public void ArcEel_PlayerBehindIt_MatchesRecording()
        {
            Start("DL-G05", 26f, 20f, (20f, 20f, 180f));

            Record(2f);

            AssertCase("eelBehind");
        }

        [Test]
        public void ArcEel_StunnedWhileChasing_MatchesRecording()
        {
            Start("DL-G05", 26f, 20f, (20f, 20f, 0f));

            Record(5f, i =>
            {
                if (i == 75)
                {
                    _world.Channel.Send(new StunCreatureRequest { CreatureId = "S:0", Seconds = 3f });
                }
            });

            // It drifts in a random direction while stunned, so the moment it is in range again varies.
            Assert.That(_moods.Take(4).Select(m => m.Mood), Is.EqualTo(new[] { "Alert", "Chasing", "Stasis", "Chasing" }));
            var expected = CreatureTables.Golden["cases"]["eelStunned"]["log"];
            for (var i = 0; i < 4; i++)
            {
                Assert.That(_moods[i].Time, Is.EqualTo((float)expected[i][0]).Within(TimeTolerance));
            }
        }

        [Test]
        public void SkitterRay_SeesPlayer_MatchesRecording()
        {
            Start("DL-G02", 24f, 20f, (20f, 20f, 0f));

            Record(8f);

            AssertCase("rayFlees");
        }

        [Test]
        public void Driftmoths_OneIsShot_MatchesRecording()
        {
            Start("DL-G01", 22f, 18f, (20f, 20f, 0f), (20f, 21.5f, 0f), (18.5f, 20f, 0f));

            Record(2.4f, i => HitAtStart(i, "S:1"));

            AssertCase("mothsScatter");
        }

        [Test]
        public void StingKrill_OneIsShot_MatchesRecording()
        {
            Start("DL-G04", 26f, 20f, (20f, 20f, 0f), (20f, 21f, 0f), (20f, 22.5f, 0f), (20f, 18.7f, 0f));

            Record(5.5f, i => HitAtStart(i, "S:0"));

            // Moods up to the end of everyone's first rush; circling afterwards depends on the seed.
            AssertMoods("krillAnswer");
            AssertHits("krillAnswer", pushesToCompare: 4);
        }

        [Test]
        public void Driftmoth_OnTheBeam_MatchesRecording()
        {
            Start("DL-G01", 25f, 20f, (20f, 20f, 0f));

            Record(1.2f, i =>
            {
                HitAtStart(i, "S:0");
                if (i == 0)
                {
                    _world.Hold("S:0", true);
                }
            });

            AssertCase("mothReeled");
        }

        [TestCase("bossFight1")]
        [TestCase("bossFight2")]
        [TestCase("bossFight3")]
        public void Boss_WholeFight_MatchesRecording(string name)
        {
            var golden = CreatureTables.Golden["cases"][name];
            var player = _world.AddPlayer(0f, 0f);
            var pilot = new BossFightPilot(_world, player, golden["path"].Select(v => (float)v).ToArray());
            pilot.Fly(0f);
            _world.StartTrip(CreatureTestWorld.Cinder());
            var log = new List<(float Time, string State)>();
            while (_world.Time < 200f && (log.Count == 0 || log[log.Count - 1].State != "dead"))
            {
                pilot.Act();
                _world.Step();
                var state = Describe(_world.System.Boss);
                if (log.Count == 0 || log[log.Count - 1].State != state)
                {
                    log.Add((_world.Time, state));
                }
            }

            Assert.That(log.Select(l => l.State), Is.EqualTo(golden["log"].Select(e => (string)e[1])));
            Assert.That(log.Select(l => l.Time), Is.EqualTo(golden["log"].Select(e => (float)e[0])).Within(FightTimeTolerance));
            Assert.That(player.Hits.Select(h => h.Hit.OxygenDamage), Is.EqualTo(golden["hits"].Select(e => (float)e[2])));
            Assert.That(player.Hits.Select(h => h.Time), Is.EqualTo(golden["hits"].Select(e => (float)e[0])).Within(FightTimeTolerance));
        }

        private FakeFlyer Start(string speciesId, float playerX, float playerZ, params (float X, float Z, float Facing)[] places)
        {
            var player = _world.AddPlayer(playerX, playerZ);
            _world.StartTrip(CreatureTestWorld.Belt(CreatureTestWorld.Site(speciesId, 20f, 20f, places.Length)));
            for (var i = 0; i < places.Length; i++)
            {
                _world.Place(i, places[i].X, places[i].Z, places[i].Facing);
            }
            return player;
        }

        private void HitAtStart(int step, string id)
        {
            if (step == 0)
            {
                _world.Hit(id, 3f);
            }
        }

        private void Record(float seconds, Action<int> script = null)
        {
            var last = new Dictionary<int, CreatureMood>();
            for (var i = 0; i < Mathf.RoundToInt(seconds / CreatureTestWorld.StepSeconds); i++)
            {
                script?.Invoke(i);
                _world.Step();
                for (var k = 0; k < _world.System.Active.Count; k++)
                {
                    var mood = _world.System.Active[k].Mood;
                    last.TryGetValue(k, out var before);
                    if (mood != before)
                    {
                        _moods.Add((_world.Time, k, mood.ToString()));
                        last[k] = mood;
                    }
                }
            }
        }

        private void AssertCase(string name)
        {
            AssertMoods(name);
            AssertHits(name, int.MaxValue);
            foreach (var end in CreatureTables.Golden["cases"][name]["end"])
            {
                var animal = _world.Animal((int)end[0]);
                var place = new Vector2((float)end[1], (float)end[2]);
                Assert.That(Vector2.Distance(animal.Position, place), Is.LessThan(PlaceTolerance), $"{name} {animal.Id} at {animal.Position}, expected {place}");
                Assert.That(animal.Hp, Is.EqualTo((float)end[3]));
            }
        }

        private void AssertMoods(string name)
        {
            // Per animal: two changing on neighbouring steps may swap places in the overall order.
            var expected = CreatureTables.Golden["cases"][name]["log"].ToLookup(e => (int)e[1]);
            var actual = _moods.ToLookup(m => m.Index);
            Assert.That(actual.Select(g => g.Key), Is.EquivalentTo(expected.Select(g => g.Key)));
            foreach (var group in expected)
            {
                Assert.That(actual[group.Key].Select(m => m.Mood), Is.EqualTo(group.Select(e => (string)e[2])), $"{name} animal {group.Key}");
                foreach (var (mood, golden) in actual[group.Key].Zip(group, (m, e) => (m, e)))
                {
                    Assert.That(mood.Time, Is.EqualTo((float)golden[0]).Within(TimeTolerance), $"{name} animal {group.Key} {mood.Mood}");
                }
            }
        }

        private void AssertHits(string name, int pushesToCompare)
        {
            var expected = (JArray)CreatureTables.Golden["cases"][name]["hits"];
            var hits = _world.Flyers.List[0].Hits;
            Assert.That(hits.Select(h => h.Hit.OxygenDamage), Is.EqualTo(expected.Select(e => (float)e[2])), name);
            for (var i = 0; i < hits.Count; i++)
            {
                Assert.That(hits[i].Time, Is.EqualTo((float)expected[i][0]).Within(TimeTolerance), $"{name} hit {i}");
                if (i < pushesToCompare)
                {
                    var push = new Vector2((float)expected[i][3], (float)expected[i][4]);
                    Assert.That(Vector2.Distance(hits[i].Hit.PushVelocity, push), Is.LessThan(0.3f), $"{name} push {i}");
                }
            }
        }

        private static string Describe(IBoss boss)
        {
            return boss == null
                ? "dead"
                : $"{boss.Phase}|{boss.AnchorsLeft}|{(boss.IsCoreOpen ? "open" : "closed")}|{(boss.IsStunned ? "stunned" : "awake")}";
        }
    }
}

using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Novent.Gameplay.Content;
using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.TripViews;
using Novent.Tests.Gameplay.Content;
using UnityEngine;

namespace Novent.Tests.Gameplay.TripViews
{
    /// <summary>Plays the real VfxProfile.csv.</summary>
    public sealed class VfxTests
    {
        private VfxTable _table;
        private FakeComfort _comfort;
        private ShapeBatch _under;
        private ShapeBatch _over;
        private VfxPlayer _player;

        [SetUp]
        public void SetUp()
        {
            _table ??= new VfxTable(new ContentDatabase(ProjectContent.Read("Tables", "*.csv")).Rows("VfxProfile"));
            _comfort = new FakeComfort();
            _under = new ShapeBatch();
            _over = new ShapeBatch();
            _player = new VfxPlayer(_table, _under, _over);
        }

        [Test]
        public void Ramp_TwoColours_RunsFromOneToTheOther()
        {
            var ramp = HexColor.Ramp(new[] { "#000000", "#FF0000" }, 3);

            Assert.That(ramp[0].r, Is.EqualTo(0f));
            Assert.That(ramp[1].r, Is.EqualTo(0.5f).Within(1e-3f));
            Assert.That(ramp[2].r, Is.EqualTo(1f));
            Assert.That(HexColor.Parse("red", Color.green), Is.EqualTo(Color.green));
        }

        [Test]
        public void Undrawable_RealTable_HasNoRows()
        {
            Assert.That(_player.Undrawable, Is.Empty);
        }

        [Test]
        public void Events_AllConstants_HaveRows()
        {
            foreach (var field in typeof(VfxEvents).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                Assert.That(_table.Of((string)field.GetRawConstantValue()), Is.Not.Empty, field.Name);
            }
        }

        [Test]
        public void Emit_EveryRow_DrawsUntilItIsOver()
        {
            foreach (var def in _table.All)
            {
                if (def.Shape == VfxShape.Hold || def.Shape == VfxShape.Shake)
                {
                    continue;
                }

                _player.Clear();
                _player.Emit(def.Event, def.SourceId, ResultOf(def), Vector3.zero, new Vector3(3f, 0f, 0f), VfxArgs.Default);
                Assert.That(_player.AliveCount, Is.GreaterThan(0).Or.EqualTo(def.Count), def.Id);
                for (var i = 0; i < 80; i++)
                {
                    Frame(0.05f);
                }

                Assert.That(_player.AliveCount, Is.EqualTo(0), def.Id);
            }
        }

        [Test]
        public void Emit_SomeSteps_WritesUsableMeshes()
        {
            foreach (var def in _table.All)
            {
                _player.Emit(def.Event, def.SourceId, ResultOf(def), Vector3.zero, new Vector3(3f, 0f, 1f), VfxArgs.Default);
                Frame(0.03f);
                Check(_under, def.Id);
                Check(_over, def.Id);
            }
        }

        [Test]
        public void Sustain_EveryRow_WritesUsableMeshes()
        {
            var args = VfxArgs.Default;
            args.Radius = 0.5f;
            args.Points = new[] { Vector2.zero, Vector2.right, Vector2.one };
            args.PointCount = 3;
            foreach (var def in _table.All)
            {
                if (def.Shape == VfxShape.Hold || def.Shape == VfxShape.Shake)
                {
                    continue;
                }

                Clear();
                _player.Step(0.1f, _comfort);
                _player.Sustain(def.Event, def.SourceId, ResultOf(def), Vector3.zero, new Vector3(2f, 0f, 0f), 0.1f, args);
                _player.Draw();
                Check(_under, def.Id);
                Check(_over, def.Id);
            }
        }

        [Test]
        public void Emit_MoreThanFit_StaysWithinCapacity()
        {
            for (var i = 0; i < 400; i++)
            {
                _player.Emit(VfxEvents.PlayerHit, null, "Light", Vector3.zero);
            }

            Assert.That(_player.AliveCount, Is.EqualTo(VfxPlayer.Capacity));
        }

        [Test]
        public void Sustain_OverASecond_GivesCountBits()
        {
            var made = 0;
            for (var i = 0; i < 100; i++)
            {
                _player.Clear();
                _player.Step(0.01f, _comfort);
                _player.Sustain(VfxEvents.Leak, null, null, Vector3.zero, Vector3.right, 0.01f, VfxArgs.Default);
                made += _player.AliveCount;
            }

            // Clear also forgets the part of a bit that was due, so nothing may come out.
            Assert.That(made, Is.EqualTo(0));
            for (var i = 0; i < 20; i++)
            {
                _player.Sustain(VfxEvents.Leak, null, null, Vector3.zero, Vector3.right, 0.05f, VfxArgs.Default);
            }

            Assert.That(_player.AliveCount, Is.EqualTo(_table.Of(VfxEvents.Leak)[0].Count).Within(1));
        }

        [Test]
        public void Emit_HeavyHit_ShakesUnlessMotionIsReduced()
        {
            _player.Emit(VfxEvents.PlayerHit, null, "Light", Vector3.zero);
            Assert.That(_player.TryTakeShake(out _, out _), Is.False);

            _player.Emit(VfxEvents.PlayerHit, null, "Heavy", Vector3.zero);
            Assert.That(_player.TryTakeShake(out var distance, out _), Is.True);
            Assert.That(distance, Is.GreaterThan(0f));

            _comfort.IsMotionReduced = true;
            _player.Step(0.01f, _comfort);
            _player.Emit(VfxEvents.PlayerHit, null, "Heavy", Vector3.zero);
            Assert.That(_player.TryTakeShake(out _, out _), Is.False);
        }

        [Test]
        public void Emit_MotionReduced_ThrowsHalfTheBits()
        {
            _player.Emit(VfxEvents.Dash, null, null, Vector3.zero);
            var usual = _player.AliveCount;
            _player.Clear();
            _comfort.IsMotionReduced = true;
            _player.Step(0.01f, _comfort);

            _player.Emit(VfxEvents.Dash, null, null, Vector3.zero);

            Assert.That(_player.AliveCount, Is.EqualTo((usual + 1) / 2));
        }

        [Test]
        public void Emit_FollowingTheMuzzle_MovesWithIt()
        {
            var args = VfxArgs.Default;
            args.FollowsMuzzle = true;
            _player.Emit(VfxEvents.Shot, "TOL-603", "Miss", Vector3.zero, new Vector3(5f, 0f, 0f), args);
            Frame(0.02f);
            var before = new List<Vector3>(_over.Vertices);

            Clear();
            _player.Muzzle = new Vector3(0f, 0f, 4f);
            _player.Draw();

            Assert.That(before, Is.Not.Empty);
            Assert.That(_over.Vertices, Is.Not.EqualTo(before));
        }

        private static string ResultOf(VfxDef def)
        {
            foreach (var result in s_results)
            {
                if (def.Matches(def.SourceId, result))
                {
                    return result;
                }
            }

            throw new AssertionException($"{def.Id}: nothing plays its Result.");
        }

        private static readonly string[] s_results =
        {
            null, "Flesh", "Metal", "Rock", "Miss", "Firm", "Slip", "Brake", "Heavy", "Light", "Critical", "Emergency", "bottle", "cache",
            "Clamp", "Cable", "Frame", "Glow", "Dust", "Anchor", "Core", "Roar", "Free", "Line", "Circle", "Cone", "ConeShort", "Settle"
        };

        private static void Check(ShapeBatch batch, string id)
        {
            Assert.That(batch.Colors, Has.Count.EqualTo(batch.Vertices.Count), id);
            Assert.That(batch.Triangles.Count % 3, Is.EqualTo(0), id);
            foreach (var vertex in batch.Vertices)
            {
                if (float.IsNaN(vertex.x + vertex.y + vertex.z))
                {
                    Assert.Fail($"{id} has a vertex without a place.");
                }
            }
        }

        private void Frame(float seconds)
        {
            Clear();
            _player.Step(seconds, _comfort);
            _player.Draw();
        }

        private void Clear()
        {
            _under.Clear();
            _over.Clear();
        }
    }
}

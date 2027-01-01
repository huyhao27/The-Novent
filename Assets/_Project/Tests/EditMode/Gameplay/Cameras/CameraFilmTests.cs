using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Session;
using Novent.Gameplay.Cameras;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Map;
using NUnit.Framework;
using FixedSimulation = Novent.Gameplay.Simulation.Simulation;
using UnityEngine;

namespace Novent.Tests.Gameplay.Cameras
{
    public sealed class CameraFilmTests
    {
        private const float Aspect = 16f / 9f;
        private static readonly CameraFilm.Frame s_home = new(Vector2.zero, 5.7f);

        private sealed class Crew : INetSession
        {
            private readonly List<PlayerId> _players = new() { PlayerId.Local };

            public bool IsHost => true;
            public PlayerId LocalPlayer => PlayerId.Local;
            public IReadOnlyList<PlayerId> Players => _players;
            public int WorldSeed => 1;
            public event Action<PlayerId> PlayerJoined;
            public event Action<PlayerId> PlayerLeft { add { } remove { } }

            public void Join()
            {
                var player = new PlayerId(7);
                _players.Add(player);
                PlayerJoined?.Invoke(player);
            }
        }

        [TearDown]
        public void TearDown()
        {
            Services.Reset();
        }

        [TestCase("finish")]
        [TestCase("skip")]
        [TestCase("interrupt")]
        public void Open_SoloShotPausesSilentlyAndEveryExitReleasesIt(string exit)
        {
            var simulation = new FixedSimulation();
            var film = new CameraFilm(new CameraSettings(), simulation);
            film.OpenPlace(s_home, s_home, Vector2.right, s_home.Focus, null, Aspect);
            Assert.That(simulation.IsPaused, Is.True);
            Assert.That(simulation.IsPausedForAudio, Is.False);
            simulation.StepOnce();
            Assert.That(simulation.Tick, Is.Zero);

            switch (exit)
            {
                case "finish":
                    for (var i = 0; i < 1000 && film.IsPlaying; i++)
                    {
                        film.Step(0.02f, s_home, s_home.Focus);
                    }
                    break;
                case "skip":
                    Assert.That(film.TrySkip(true), Is.True);
                    Assert.That(film.HasFrame, Is.True);
                    break;
                case "interrupt":
                    film.Stop(false);
                    Assert.That(film.HasFrame, Is.False);
                    break;
            }
            Assert.That(film.IsPlaying, Is.False);
            Assert.That(simulation.IsPaused, Is.False);
            simulation.StepOnce();
            Assert.That(simulation.Tick, Is.EqualTo(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FlightFilm_OnlyPlaysWhileThePilotCanPause(bool hasCrew)
        {
            var crew = new Crew();
            if (hasCrew)
            {
                crew.Join();
            }
            Assert.That(GameCamera.CanPlayFlightFilm(crew), Is.EqualTo(!hasCrew));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Open_CrewPreventsPauseOrReleasesItOnJoin(bool joinsDuring)
        {
            var crew = new Crew();
            Services.Register<INetSession>(crew);
            if (!joinsDuring)
            {
                crew.Join();
            }

            var simulation = new FixedSimulation();
            var film = new CameraFilm(new CameraSettings(), simulation);
            film.OpenBoss(s_home, s_home, Vector2.zero, Vector2.right, Aspect);
            Assert.That(simulation.IsPaused, Is.EqualTo(joinsDuring));
            if (joinsDuring)
            {
                crew.Join();
                Assert.That(simulation.IsPaused, Is.False);
                Assert.That(film.IsPlaying, Is.True);
            }

            var menu = new object();
            simulation.SetPaused(menu, true);
            film.Stop(false);
            Assert.That(simulation.IsPaused, Is.True);
            Assert.That(simulation.IsPausedForAudio, Is.True);
            simulation.SetPaused(menu, false);
            Assert.That(simulation.IsPaused, Is.False);
        }

        [Test]
        public void BossFall_CameraArrivesAtTheLandingBeforeReleasingTheFall()
        {
            var settings = new CameraSettings();
            var film = new CameraFilm(settings);
            var landing = new Vector2(5f, 2f);
            film.OpenBoss(s_home, s_home, landing, landing, Aspect, true);
            Assert.That(film.BossFall.Value.IsCameraApproaching, Is.True);
            for (var i = 0; i < 1000 && film.BossFall?.IsCameraApproaching == true; i++)
            {
                film.Step(0.02f, s_home, s_home.Focus);
            }

            Assert.That(film.BossFall.Value.IsCameraApproaching, Is.False);
            Assert.That(film.BossFall.Value.Landing, Is.EqualTo(landing));
            Assert.That(film.BossFall.Value.IsMirrored, Is.True);
            Assert.That(film.Current.Focus, Is.EqualTo(landing + IsoView.PlaneAway * settings.FilmBossHeight));
        }

        [Test]
        public void Find_RestingCorpseFitsBetweenWallAndPillarOnBothPeers()
        {
            static MapScene Arena(bool isDoorClosed)
            {
                var bounds = new Rect(-8, -6, 16, 12);
                var door = MapSolid.Box("D2", "CinderDoor", new Vector2(-8, 0), new Vector2(0.4f, 3f), 0f, 3f);
                door.IsBlocking = isDoorClosed;
                var solids = new[]
                {
                    MapSolid.Circle("pillar", "CinderWall", Vector2.zero, 1.5f, 3f),
                    MapSolid.Box("wall", "CinderWall", new Vector2(7.8f, 0), new Vector2(0.8f, 12f), 0f, 3f),
                    door
                };
                var outline = new[] { new Vector2(-8, -6), new Vector2(8, -6), new Vector2(8, 6), new Vector2(-8, 6) };
                return new MapScene
                {
                    Geometry = new MapGeometry(solids, bounds),
                    Zones = new[] { new MapZone("C6", null, outline) },
                    Marks = new[] { new MapMark("CORE", "Core", Vector2.zero, Vector2.zero, 0f, 0f) }
                };
            }

            var host = Arena(true);
            var guest = Arena(false);
            var death = new Vector2(2.5f, 0f);
            Assert.That(BossFilmLanding.IsInArena(host, death), Is.True);
            Assert.That(BossFilmLanding.IsInArena(host, new Vector2(0f, 7f)), Is.False);
            var landing = BossFilmLanding.Find(host, death);
            Assert.That(BossFilmLanding.Find(guest, death), Is.EqualTo(landing));
            Assert.That(landing.Center, Is.Not.EqualTo(death));
            // The web corpse footprint, including the far end of the tail and both sides of the chest.
            var footprint = new Vector3[]
            {
                new(-0.5f, 3.6f, 0.3f), new(-0.9f, 2.7f, 0.65f), new(-0.7f, 1.5f, 0.95f),
                new(-0.2f, 0.5f, 1.2f), new(0.5f, -0.4f, 1.25f), new(1.1f, -1.4f, 1.15f),
                new(1f, -2.7f, 1.15f), new(-1.2f, -2.1f, 0.4f), new(-2.8f, 0.4f, 0.5f), new(1.7f, 1.1f, 0.5f)
            };
            foreach (var part in footprint)
            {
                var offset = landing.IsMirrored ? new Vector2(part.y, part.x) : new Vector2(part.x, part.y);
                var center = landing.Center + offset;
                Assert.That(host.Geometry.IsFree(center, part.z), Is.True);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Step_CapsDesktopPanAndZoom_OnTheWayOutAndBack(bool skip)
        {
            var settings = new CameraSettings();
            var film = new CameraFilm(settings);
            film.OpenBoss(s_home, s_home, new Vector2(4f, -1f), new Vector2(4f, -1f), Aspect);
            const float step = 1f / 60f;
            for (var i = 0; i < 1000 && film.HasFrame; i++)
            {
                if (skip && i == 75)
                {
                    Assert.That(film.TrySkip(true), Is.True);
                }
                var previous = film.Current;
                film.Step(step, s_home, s_home.Focus);
                var size = Mathf.Min(previous.Size, film.Current.Size);
                var screen = IsoView.ToScreen(film.Current.Focus - previous.Focus).magnitude / (2f * size * Aspect);
                Assert.That(screen / step, Is.LessThanOrEqualTo(settings.FilmPanRate + 0.001f));
                Assert.That(Mathf.Abs(film.Current.Size - previous.Size) / step, Is.LessThanOrEqualTo(settings.FilmZoomRate + 0.001f));
            }

            Assert.That(film.HasFrame, Is.False);
            Assert.That(film.Current.Focus, Is.EqualTo(s_home.Focus));
            Assert.That(film.Current.Size, Is.EqualTo(s_home.Size));
        }

        [Test]
        public void TrySkip_BossRejectsFirstSecondAndRequiresANewPress()
        {
            var film = new CameraFilm(new CameraSettings());
            film.OpenBoss(s_home, s_home, Vector2.zero, Vector2.zero, Aspect);

            film.Step(0.99f, s_home, s_home.Focus);
            Assert.That(film.TrySkip(true), Is.False);
            film.Step(0.02f, s_home, s_home.Focus);
            Assert.That(film.TrySkip(false), Is.False);
            Assert.That(film.IsPlaying, Is.True);
            Assert.That(film.TrySkip(true), Is.True);
            Assert.That(film.IsPlaying, Is.False);
            Assert.That(film.HasFrame, Is.True);
        }

        [Test]
        public void IsPlaceReady_InterruptedWaitStartsOver()
        {
            var film = new CameraFilm(new CameraSettings());

            Assert.That(film.IsPlaceReady("wreck", 0.75f, true), Is.False);
            Assert.That(film.IsPlaceReady("wreck", 0.5f, false), Is.False);
            Assert.That(film.IsPlaceReady("wreck", 0.75f, true), Is.False);
            Assert.That(film.IsPlaceReady("wreck", 0.25f, true), Is.True);
        }

        [Test]
        public void Step_SkippedShotReturnsToItsOwnLiveFlyer_IndependentOfOtherScreen()
        {
            var host = new CameraFilm(new CameraSettings());
            var guest = new CameraFilm(new CameraSettings());
            var guestHome = new CameraFilm.Frame(new Vector2(2f, 1f), 5.7f);
            host.OpenPlace(s_home, s_home, Vector2.right * 4f, s_home.Focus, null, Aspect);
            guest.OpenPlace(guestHome, guestHome, Vector2.up * 6f, guestHome.Focus, null, Aspect);
            host.Step(0.7f, s_home, s_home.Focus);
            guest.Step(0.7f, guestHome, guestHome.Focus);
            Assert.That(host.TrySkip(true), Is.True);
            Assert.That(guest.IsPlaying, Is.True);

            for (var i = 0; i < 1000 && host.HasFrame; i++)
            {
                var player = new Vector2(i * 0.01f, 2f);
                var live = new CameraFilm.Frame(player, s_home.Size);
                host.Step(0.02f, live, player);
                if (!host.HasFrame)
                {
                    Assert.That(host.Current.Focus, Is.EqualTo(player));
                }
            }

            Assert.That(host.HasFrame, Is.False);
            Assert.That(guest.IsPlaying, Is.True);
            Assert.That(guest.Current.Focus, Is.Not.EqualTo(host.Current.Focus));
        }
    }
}

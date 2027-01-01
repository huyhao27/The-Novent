using Novent.Gameplay.Cameras;
using Novent.Gameplay.Shared.Cameras;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Cameras
{
    public sealed class CameraFilmTests
    {
        private const float Aspect = 16f / 9f;
        private static readonly CameraFilm.Frame s_home = new(Vector2.zero, 5.7f);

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

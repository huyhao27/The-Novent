using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using Novent.Core;
using Novent.Editor.Play;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Storage;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Novent.Tests.Play
{
    /// <summary>
    /// The game played from its menu with a keyboard and a mouse. Pictures of every step go to Logs/KeyPlay.
    /// It says whether one gets through, not whether it is fun. Takes minutes, so it runs only when asked for.
    /// </summary>
    [Explicit]
    public sealed class KeyPlayTests
    {
        private const string Pictures = "Logs/KeyPlay";
        private const float LoadSeconds = 40f;

        private static readonly Vector2 s_bed = new(-6.4f, 8.9f);
        private static readonly Vector2 s_airlock = new(5.86f, 4.32f);
        private static readonly Vector2 s_pump = new(3.6f, 3.2f);

        private KeyHands _hands;
        private string _saves;
        private string _kept;
        private int _picture;

        private static DayPhase Phase => Services.Get<IDayCycle>().Phase;

        [SetUp]
        public void SetUp()
        {
            // The developer's own worlds stay as they are, also after a run that was cut off.
            _saves = Path.Combine(Application.persistentDataPath, "saves");
            _kept = _saves + "-before-key-play";
            if (!Directory.Exists(_kept) && Directory.Exists(_saves))
            {
                Directory.Move(_saves, _kept);
            }

            Directory.CreateDirectory(Pictures);
            _hands = new KeyHands();
            PlayDriver.Hands = _hands;
        }

        [TearDown]
        public void TearDown()
        {
            PlayDriver.Stop();
            PlayDriver.Hands = null;
            _hands.Dispose();
            if (Directory.Exists(_saves))
            {
                Directory.Delete(_saves, true);
            }

            if (Directory.Exists(_kept))
            {
                Directory.Move(_kept, _saves);
            }
        }

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator FirstDay_FromTheMenu_ReachesTheNextMorning()
        {
            SceneManager.LoadScene("MainMenu");
            yield return Until(() => PlayDriver.FindButton("Thế giới mới") != null, "the menu", LoadSeconds);
            yield return Look("menu");
            yield return Click("Thế giới mới");
            yield return Look("new-world");
            yield return Click("Tạo");
            yield return Until(() => SceneManager.GetActiveScene().name == "Station" && Services.TryGet<IWalker>(out _), "the station", LoadSeconds);
            yield return Wait(3f);
            yield return Look("wake-up");
            yield return Talk();

            yield return Depart("morning");
            yield return Job(() => PlayDriver.Gather(null, 4));
            yield return Look("gathered");
            yield return GoHome();
            Assert.AreEqual(DayPhase.Afternoon, Phase);
            Assert.Greater(Services.Get<IStorage>().Items.Count, 0, "Nothing came home.");
            yield return Look("home");

            yield return Job(() => PlayDriver.Use(s_pump.x, s_pump.y, "pump-oxygen"));
            var tank = Services.Get<IStationOxygen>().OxygenOf(Services.Get<Core.Session.INetSession>().LocalPlayer);
            Assert.IsTrue(tank.IsFull, $"The pump left {tank.Amount} of {tank.Capacity}.");
            yield return Depart("afternoon");
            yield return Wait(2f);
            yield return GoHome();
            Assert.AreEqual(DayPhase.Evening, Phase);

            yield return Sleep();
            Assert.AreEqual(2, Services.Get<IDayCycle>().Day);
            Assert.AreEqual(DayPhase.Morning, Phase);
            yield return Look("next-morning");
        }

        private IEnumerator Depart(string name)
        {
            yield return Job(() => PlayDriver.Use(s_airlock.x, s_airlock.y, "room", "KH02"));
            yield return Until(() => PlayDriver.FindButton("Sẵn sàng") != null, "the airlock screen", 5f);
            yield return Look("airlock-" + name);
            yield return Click("Sẵn sàng");
            yield return Until(() => Services.Get<ITripMap>().Current != null && Services.Get<IFlyers>().Local != null, "the trip", LoadSeconds);
            yield return Wait(3f);
            yield return Look("trip-" + name);
        }

        private IEnumerator GoHome()
        {
            yield return Job(PlayDriver.GoHome);
            yield return Until(() => Services.Get<ITripMap>().Current == null && SceneManager.GetActiveScene().name == "Station", "the way home", LoadSeconds);
            yield return Wait(2f);
            yield return Look("report");
            yield return Click("Tiếp tục");
            yield return Talk();
        }

        private IEnumerator Sleep()
        {
            yield return Job(() => PlayDriver.Use(s_bed.x, s_bed.y, "room", "KH01"));
            yield return Wait(1f);
            yield return Look("bed");
            yield return Click("Ngủ");
            yield return Wait(0.7f);
            yield return Look("night");
            yield return Until(() => PlayDriver.Status().Contains("room:KH01"), "the morning", 15f);
            yield return Talk();
        }

        // Reads on with E while somebody talks.
        private IEnumerator Talk()
        {
            for (var quiet = 0; quiet < 3;)
            {
                if (PlayDriver.FindButton("Tiếp E") != null || PlayDriver.FindButton("Xong E") != null)
                {
                    quiet = 0;
                    yield return Tap(Key.E);
                }
                else
                {
                    quiet++;
                }

                yield return Wait(0.4f);
            }
        }

        private IEnumerator Click(string caption)
        {
            yield return Until(() => PlayDriver.FindButton(caption) != null, $"the button '{caption}'", 8f);
            var button = PlayDriver.FindButton(caption);
            for (var frame = 0; frame < 12 && button != null; frame++)
            {
                _hands.PointAt(button, frame is >= 4 and < 8);
                yield return null;
            }

            _hands.Release();
            yield return Wait(0.8f);
        }

        private IEnumerator Tap(Key key)
        {
            for (var frame = 0; frame < 4; frame++)
            {
                _hands.Hold(key);
                yield return null;
            }

            _hands.Release();
            yield return null;
        }

        private IEnumerator Job(Action start)
        {
            start();
            for (var end = Time.realtimeSinceStartup + 180f; PlayDriver.IsBusy;)
            {
                Assert.Less(Time.realtimeSinceStartup, end, "Took too long.\n" + PlayDriver.Status());
                PlayDriver.Tick();
                yield return null;
            }

            _hands.Release();
            yield return null;
            StringAssert.DoesNotContain("no ", PlayDriver.Result + " ", PlayDriver.Status());
            StringAssert.DoesNotContain("stuck", PlayDriver.Result, PlayDriver.Status());
        }

        private static IEnumerator Until(Func<bool> isDone, string what, float seconds)
        {
            for (var end = Time.realtimeSinceStartup + seconds; !isDone();)
            {
                Assert.Less(Time.realtimeSinceStartup, end, $"Waited in vain for {what}.\n{PlayDriver.Status()}");
                yield return null;
            }
        }

        private static IEnumerator Wait(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
        }

        private IEnumerator Look(string name)
        {
            ScreenCapture.CaptureScreenshot($"{Pictures}/{++_picture:00}-{name}.png");
            yield return null;
            yield return null;
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Novent.Core;
using Novent.Core.Session;
using Novent.DevTools.Play;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Trade;
using Novent.UI;
using Novent.UI.Flow;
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
        private const string SkipFilm = "Bỏ qua [Esc]";

        private static readonly Vector2 s_bed = new(-6.4f, 8.9f);
        private static readonly Vector2 s_airlock = new(5.86f, 4.32f);
        private static readonly Vector2 s_pump = new(3.6f, 3.2f);
        private static readonly Vector2 s_mooring = new(-5.9f, -5f);
        private static readonly Vector2 s_port = new(2.68f, -3.23f);

        private KeyHands _hands;
        private string _saves;
        private string _kept;
        private int _picture;
        private string _folder;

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

            _folder = Path.Combine(Pictures, TestContext.CurrentContext.Test.MethodName.Split('_')[0]);
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true);
            }

            Directory.CreateDirectory(_folder);
            _picture = 0;
            _hands = new KeyHands();
            PlayDriver.Hands = _hands;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            PlayDriver.Stop();
            PlayDriver.Hands = null;
            // A player leaves by the menu, which ends the session; the next test would go on in this one's.
            if (Services.TryGet<ISessionLauncher>(out var launcher))
            {
                launcher.Leave();
            }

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
        public IEnumerator FirstDay_FromTheMenu_RepairsSellsAndSleeps()
        {
            yield return NewWorld();

            yield return Depart("morning");
            yield return GatherFor("RPR-KH04");
            yield return Look("gathered");
            yield return GoHome();
            Assert.AreEqual(DayPhase.Afternoon, Phase);

            yield return Pump();
            yield return RepairMooring();
            Assert.AreEqual(DayPhase.Evening, Phase, "Repairing the mooring takes the rest of the day.");

            yield return SellToTikko();
            Assert.AreEqual(35, Services.Get<IStorage>().Tally);

            yield return Sleep();
            Assert.AreEqual(2, Services.Get<IDayCycle>().Day);
            Assert.AreEqual(DayPhase.Morning, Phase);
            yield return Look("next-morning");
        }

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator LaterDays_ReloadedAndLost_KeepWhatTheyShould()
        {
            yield return NewWorld();
            // The way here is the other test; this one starts at the mooring.
            foreach (var input in Services.Get<IContentDatabase>().Recipes.Get("RPR-KH04").Inputs)
            {
                Services.Get<IStorageAuthority>().Add(input.ItemId, input.Quantity);
            }

            yield return RepairMooring();
            yield return Sleep();
            Assert.AreEqual(2, Services.Get<IDayCycle>().Day);

            yield return Depart("day-2-morning");
            yield return Job(() => PlayDriver.Gather(null, 2));
            var taken = Taken();
            TestContext.WriteLine($"taken {taken}, {PlayDriver.Status()}");
            Assert.Greater(taken, 0);
            yield return GoHome();
            var stored = Services.Get<IStorage>().Items.Values.Sum();

            yield return Tap(Key.Escape);
            yield return Wait(0.5f);
            yield return Look("pause");
            yield return Click("Về màn mở đầu");
            yield return Look("leave");
            yield return Click("Về màn mở đầu");
            yield return Until(() => PlayDriver.FindButton("Chơi tiếp") != null, "the menu", LoadSeconds);
            yield return Look("menu-again");
            yield return Click("Chơi tiếp");
            yield return AtStation();
            Assert.AreEqual((2, DayPhase.Afternoon), (Services.Get<IDayCycle>().Day, Phase));
            Assert.AreEqual(stored, Services.Get<IStorage>().Items.Values.Sum(), "The storage after loading.");

            yield return Pump();
            yield return Depart("day-2-afternoon");
            Assert.AreEqual(taken, Taken(), "What was brought home is gone for the day, also after loading.");
            yield return GoHome();
            yield return Sleep();

            yield return Pump();
            yield return Depart("day-3-morning");
            Assert.AreEqual(0, Taken(), "A new day fills the map again.");
            yield return Job(() => PlayDriver.Gather(null, 1));
            yield return LoseTheTrip();
            Assert.AreEqual((3, DayPhase.Afternoon), (Services.Get<IDayCycle>().Day, Phase));
            Assert.AreEqual(0f, Tank().Amount, "A lost trip leaves an empty tank.");

            yield return Pump();
            yield return Depart("day-3-afternoon");
            Assert.AreEqual(0, Taken(), "A lost trip takes nothing off the map.");
            yield return GoHome();
        }

        private static int Taken()
        {
            return Services.Get<ITripMap>().Current.Nodes.Count(node => node.IsDone);
        }

        private static StationOxygenState Tank()
        {
            return Services.Get<IStationOxygen>().OxygenOf(Services.Get<INetSession>().LocalPlayer);
        }

        /// <summary>Esc opens the menu and Esc closes it, whatever frame it comes in and however long it is held.</summary>
        [UnityTest]
        public IEnumerator Escape_AtAnyMoment_OpensAndClosesTheMenu()
        {
            yield return NewWorld();
            var input = Services.Get<IGameInput>();
            var panels = Services.Get<PanelService>();
            var failures = new List<string>();
            for (var i = 0; i < 200; i++)
            {
                for (var wait = 0; wait < i % 5; wait++)
                {
                    yield return null;
                }
                var before = input.Context;
                var history = "";
                for (var frame = 0; frame < 2 + i % 7; frame++)
                {
                    _hands.Hold(Key.Escape);
                    yield return null;
                    history += panels.Top != null ? panels.Top.GetType().Name + "/" + input.Context + " " : "-/" + input.Context + " ";
                }
                _hands.Release();
                yield return null;
                var isOpen = panels.IsOpen<PausePanel>();
                if (isOpen != (i % 2 == 0))
                {
                    failures.Add($"{i}: {before}, film {input.IsCameraFilmBlocking}, {history}");
                    if (isOpen)
                    {
                        panels.Close<PausePanel>();
                    }
                    else if (i % 2 == 0)
                    {
                        panels.Open<PausePanel>();
                    }
                }
                yield return null;
            }
            Assert.IsEmpty(failures, string.Join("\n", failures.Take(12)));
        }

        /// <summary>The first Esc after the report of a trip opens the menu.</summary>
        [UnityTest]
        public IEnumerator Escape_AfterTheReportOfATrip_OpensTheMenu()
        {
            yield return NewWorld();
            var failures = new List<string>();
            for (var trip = 0; trip < 8; trip++)
            {
                yield return Pump();
                yield return Depart("esc-" + trip);
                yield return GoHome();
                var input = Services.Get<IGameInput>();
                var panels = Services.Get<PanelService>();
                var history = $"{input.Context} film {input.IsCameraFilmBlocking} ";
                for (var frame = 0; frame < 12; frame++)
                {
                    if (frame < 4)
                    {
                        _hands.Hold(Key.Escape);
                    }
                    else if (frame == 4)
                    {
                        _hands.Release();
                    }
                    yield return null;
                    history += $"| {(panels.Top != null ? panels.Top.GetType().Name : "-")} {input.Context}"
                        + $"{(input.WasPressed(InputCommand.Pause) ? " PAUSE" : "")}{(input.WasPressed(InputCommand.Cancel) ? " CANCEL" : "")}"
                        + $"{(input.IsCameraFilmBlocking ? " FILM" : "")} {Time.deltaTime * 1000f:0} ";
                }
                TestContext.WriteLine($"{trip}: {history}");
                if (!panels.IsOpen<PausePanel>())
                {
                    failures.Add($"{trip}: {history}");
                }
                else
                {
                    yield return Tap(Key.Escape);
                }
                yield return Wait(0.5f);
                if (Services.Get<IDayCycle>().CheckSleep().IsOk)
                {
                    yield return Sleep();
                }
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        private IEnumerator NewWorld()
        {
            // Without a saved world the first entry is called as the button of the next screen.
            SceneManager.LoadScene("MainMenu");
            yield return Until(() => PlayDriver.FindButton("Bắt đầu") != null, "the menu", LoadSeconds);
            yield return Look("menu");
            yield return Click("Bắt đầu");
            yield return Look("new-world");
            yield return Click("Bắt đầu");
            yield return Until(() => PlayDriver.FindButton(SkipFilm) != null, "the opening film", LoadSeconds);
            yield return Tap(Key.Escape);
            yield return Until(() => PlayDriver.FindButton(SkipFilm) == null, "the opening film to close", 2f);
            yield return Until(() => PlayDriver.FindButton("Bỏ qua") != null || PlayDriver.FindButton("Esc Bỏ qua") != null,
                "the wake-up dialogue", LoadSeconds);
            yield return AtStation();
        }

        private IEnumerator AtStation()
        {
            yield return Until(() => SceneManager.GetActiveScene().name == "Station" && Services.TryGet<IWalker>(out _), "the station", LoadSeconds);
            yield return Wait(3f);
            Assert.IsNull(PlayDriver.FindButton(SkipFilm), "The opening film must not play on continuing a saved world.");
            yield return Look("station");
            yield return Talk();
        }

        // Only what a room asks for, whatever lies nearest first.
        private IEnumerator GatherFor(string recipeId)
        {
            var needs = Services.Get<IContentDatabase>().Recipes.Get(recipeId).Inputs;
            for (var round = 0; round < 16; round++)
            {
                var cargo = Services.Get<IGear>().Cargo;
                string missing = null;
                foreach (var need in needs)
                {
                    if (cargo.Items.Where(item => item.ItemId == need.ItemId).Sum(item => item.Quantity) < need.Quantity)
                    {
                        missing = need.ItemId;
                    }
                }

                if (missing == null)
                {
                    yield break;
                }

                yield return Job(() => PlayDriver.Gather(missing, 1));
            }

            Assert.Fail("One trip did not bring enough.\n" + PlayDriver.Status());
        }

        private IEnumerator Pump()
        {
            if (!Tank().IsFull)
            {
                yield return Job(() => PlayDriver.Use(s_pump.x, s_pump.y, "pump-oxygen"));
            }

            Assert.IsTrue(Tank().IsFull, $"The pump left {Tank().Amount} of {Tank().Capacity}.");
        }

        private IEnumerator RepairMooring()
        {
            yield return Job(() => PlayDriver.Use(s_mooring.x, s_mooring.y, "room", GameIds.RoomMooring));
            yield return Wait(0.5f);
            yield return Look("repair");
            yield return Click("Sửa");
            yield return Until(() => Services.Get<IStation>().IsWorking(GameIds.RoomMooring), "the repair", 5f);
            yield return Wait(2f);
            yield return Look("repaired");
            // The station's own top line has an Esc button too, so the input tells whether the screen is still open.
            if (Services.Get<IGameInput>().Context != InputContext.Walk && PlayDriver.FindButton("Tiếp E") == null)
            {
                yield return Tap(Key.Escape);
            }

            yield return Talk();
        }

        private IEnumerator SellToTikko()
        {
            yield return Job(() => PlayDriver.Use(s_port.x, s_port.y, "room", GameIds.RoomPort));
            yield return Wait(0.5f);
            yield return Look("evening");
            yield return Click("Giờ giao thương");
            yield return Look("trade-menu");
            yield return Click("Mở bán");
            yield return Click("Mở bán");
            var trade = Services.Get<ITrade>();
            yield return Until(() => trade.Session != null && SceneManager.GetActiveScene().name == "Port", "the port", LoadSeconds);
            yield return Until(() => trade.Session.Counter.Any(key => key != null), "the product", 60f);
            yield return Look("port");
            var slot = trade.Session.Counter.ToList().FindIndex(key => key != null);
            yield return Job(() => PlayDriver.Use(trade.Layout.Counter(slot).x, trade.Layout.Counter(slot).y, TradeInteractionKinds.Take));
            yield return Until(() => trade.Session.Docks.Any(dock => dock.Ship?.Order != null), "the ship", 60f);
            var berth = trade.Session.Docks.First(dock => dock.Ship?.Order != null).Index;
            yield return Job(() => PlayDriver.Use(trade.Layout.Dock(berth).x, trade.Layout.Dock(berth).y, TradeInteractionKinds.Deliver));
            yield return Wait(0.5f);
            yield return Look("delivered");
            yield return Until(() => trade.Session == null && SceneManager.GetActiveScene().name == "Station", "the way back", 60f);
            yield return Wait(2f);
            yield return Look("trade-report");
            yield return Click("Tiếp tục");
            yield return Talk();
        }

        // Waits outside until the tank is empty, ten times as fast.
        private IEnumerator LoseTheTrip()
        {
            Time.timeScale = 10f;
            yield return Until(() => PlayDriver.FindButton("Giữ món này") != null || PlayDriver.FindButton("Tiếp tục") != null, "the end of the Oxygen", 120f);
            Time.timeScale = 1f;
            yield return Wait(1f);
            yield return Look("lost");
            if (PlayDriver.FindButton("Giữ món này") != null)
            {
                yield return Click("Giữ món này");
                yield return Look("kept");
            }

            yield return Until(() => SceneManager.GetActiveScene().name == "Station", "the station", LoadSeconds);
            if (PlayDriver.FindButton("Tiếp tục") != null)
            {
                yield return Click("Tiếp tục");
            }

            yield return Talk();
        }

        private IEnumerator Depart(string name)
        {
            yield return Job(() => PlayDriver.Use(s_airlock.x, s_airlock.y, "room", "KH02"));
            yield return Until(() => PlayDriver.FindButton("Sẵn sàng") != null, "the airlock screen", 5f);
            yield return Look("airlock-" + name);
            yield return Click("Sẵn sàng");
            yield return Until(() => Services.Get<ITripMap>().Current != null && Services.Get<IFlyers>().Local != null, "the trip", LoadSeconds);
            yield return Wait(3f);
            TestContext.WriteLine($"{name}: seed {Services.Get<IExpedition>().Current.Seed}, "
                + $"{Services.Get<ITripMap>().Current.Nodes.Count} nodes, {Taken()} taken");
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
                else if (PlayDriver.FindButton("Bỏ qua") != null || PlayDriver.FindButton("Esc Bỏ qua") != null)
                {
                    // The wake-up scene reads on by itself.
                    quiet = 0;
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
            // Walking through the station is most of the run and tests nothing by itself; flying and selling keep real time.
            Time.timeScale = SceneManager.GetActiveScene().name == "Station" ? 3f : 1f;
            for (var end = Time.realtimeSinceStartup + 180f; PlayDriver.IsBusy;)
            {
                Assert.Less(Time.realtimeSinceStartup, end, "Took too long.\n" + PlayDriver.Status());
                PlayDriver.Tick();
                yield return null;
            }

            Time.timeScale = 1f;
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
            ScreenCapture.CaptureScreenshot($"{_folder}/{++_picture:00}-{name}.png");
            yield return null;
            yield return null;
        }
    }
}

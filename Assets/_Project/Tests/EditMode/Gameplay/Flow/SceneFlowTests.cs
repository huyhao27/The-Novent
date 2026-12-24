using System.Collections.Generic;
using System.Text.RegularExpressions;
using Novent.Core.Requests;
using Novent.Core.Scenes;
using Novent.Core.Session;
using Novent.Gameplay.Flow;
using Novent.Gameplay.Shared.Flow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Novent.Tests.Gameplay.Flow
{
    public class SceneFlowTests
    {
        private sealed class RecordingNetworkLoader : INetworkSceneLoader
        {
            public readonly List<string> Loaded = new();

            public void LoadForEveryone(string sceneName)
            {
                Loaded.Add(sceneName);
            }
        }

        private readonly List<string> _localLoads = new();
        private string _activeScene;
        private RequestChannel _requests;
        private SceneLoader _loader;
        private FakeSessionLauncher _launcher;
        private SceneFlow _flow;

        [SetUp]
        public void SetUp()
        {
            _localLoads.Clear();
            _activeScene = "MainMenu";
            _requests = new RequestChannel(() => PlayerId.Local);
            _loader = new SceneLoader(name =>
            {
                _localLoads.Add(name);
                _activeScene = name;
            });
            _launcher = new FakeSessionLauncher();
            var session = new OfflineSession(1);
            _flow = new SceneFlow(_requests, _loader, _launcher, () => _activeScene, () => session);
        }

        [TearDown]
        public void TearDown()
        {
            _flow.Dispose();
        }

        [TestCase(GameScene.MainMenu, GameScene.Station, true)]
        [TestCase(GameScene.Station, GameScene.Expedition, true)]
        [TestCase(GameScene.Expedition, GameScene.Station, true)]
        [TestCase(GameScene.Station, GameScene.Port, true)]
        [TestCase(GameScene.Port, GameScene.Station, true)]
        [TestCase(GameScene.Port, GameScene.Expedition, false)]
        [TestCase(GameScene.MainMenu, GameScene.Expedition, false)]
        [TestCase(GameScene.Station, GameScene.MainMenu, false)]
        public void IsAllowed_FollowsMenuStationExpeditionLoop(GameScene from, GameScene to, bool expected)
        {
            Assert.That(SceneFlow.IsAllowed(from, to), Is.EqualTo(expected));
        }

        [Test]
        public void Current_MapsActiveSceneName()
        {
            _activeScene = "Expedition";
            Assert.That(_flow.Current, Is.EqualTo(GameScene.Expedition));

            _activeScene = "Net_Test";
            Assert.That(_flow.Current, Is.Null);
        }

        [Test]
        public void GoTo_Station_LoadsLocallyWithoutSession()
        {
            _flow.GoTo(GameScene.Station);

            Assert.That(_localLoads, Is.EqualTo(new[] { "Station" }));
        }

        [Test]
        public void GoTo_WhileHosting_LoadsForEveryone()
        {
            var network = new RecordingNetworkLoader();
            _loader.NetworkLoader = network;
            _activeScene = "Station";

            _flow.GoTo(GameScene.Expedition);

            Assert.That(network.Loaded, Is.EqualTo(new[] { "Expedition" }));
            Assert.That(_localLoads, Is.Empty);
        }

        [Test]
        public void ChangeSceneRequest_FromClient_IsRefused()
        {
            LogAssert.Expect(LogType.Warning, new Regex("only the host"));

            _requests.DeliverBoxed(new PlayerId(5), new ChangeSceneRequest { Scene = GameScene.Station });

            Assert.That(_localLoads, Is.Empty);
        }

        [Test]
        public void GoTo_CurrentScene_DoesNothingSilently()
        {
            _activeScene = "Station";

            _flow.GoTo(GameScene.Station);

            Assert.That(_localLoads, Is.Empty);
        }

        [Test]
        public void GoTo_NotAllowed_IsRefused()
        {
            LogAssert.Expect(LogType.Warning, new Regex("refused"));

            _flow.GoTo(GameScene.Expedition);

            Assert.That(_localLoads, Is.Empty);
        }

        [Test]
        public void GoTo_MainMenu_LeavesSessionAndLoadsLocally()
        {
            _launcher.StartOffline(new HostOptions(1));
            _loader.NetworkLoader = new RecordingNetworkLoader();
            _activeScene = "Station";

            _flow.GoTo(GameScene.MainMenu);

            Assert.That(_launcher.Status.State, Is.EqualTo(SessionState.Idle));
            Assert.That(_localLoads, Is.EqualTo(new[] { "MainMenu" }));
        }

        [Test]
        public void SessionDrops_InGameplayScene_ReturnsToMainMenu()
        {
            _launcher.JoinRelay(FakeSessionLauncher.FakeJoinCode);
            _activeScene = "Expedition";

            _launcher.SimulateDisconnect();

            Assert.That(_localLoads, Is.EqualTo(new[] { "MainMenu" }));
        }
    }
}

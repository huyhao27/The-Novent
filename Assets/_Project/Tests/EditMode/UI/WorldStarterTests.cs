using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Worlds;
using Novent.UI.Menu;
using NUnit.Framework;

namespace Novent.Tests.UI
{
    public sealed class WorldStarterTests
    {
        [TestCase(PlayMode.Alone)]
        [TestCase(PlayMode.HostLan)]
        public void TakeOpeningFilm_CreatesThenContinues_OnlyShowsOnCreation(PlayMode mode)
        {
            var worlds = new WorldLibrary();
            var flow = new SceneFlow();
            var launcher = new FakeSessionLauncher();
            using var starter = new WorldStarter(worlds, launcher, flow);

            Assert.That(starter.TryCreate("Ember", mode), Is.True);
            Assert.That(flow.Current, Is.EqualTo(GameScene.Station));
            Assert.That(starter.TakeOpeningFilm(), Is.True);
            Assert.That(starter.TakeOpeningFilm(), Is.False);

            launcher.Leave();
            Assert.That(starter.TryContinue("Ember", mode), Is.True);
            Assert.That(flow.Current, Is.EqualTo(GameScene.Station));
            Assert.That(starter.TakeOpeningFilm(), Is.False);
        }

        [Test]
        public void TakeOpeningFilm_JoinsRunningHost_DoesNotArmPlayback()
        {
            var flow = new SceneFlow();
            using var starter = new WorldStarter(new WorldLibrary(), new FakeSessionLauncher(), flow);

            starter.JoinAddress("localhost", ISessionLauncher.DefaultPort);

            Assert.That(starter.TakeOpeningFilm(), Is.False);
            Assert.That(flow.Current, Is.EqualTo(GameScene.MainMenu));
        }

        private sealed class SceneFlow : ISceneFlow
        {
            public GameScene? Current { get; private set; } = GameScene.MainMenu;

            public void GoTo(GameScene scene)
            {
                Current = scene;
            }
        }

        private sealed class WorldLibrary : IWorldLibrary
        {
            public WorldInfo Current { get; private set; }

            public IReadOnlyList<WorldInfo> List() => new[] { Current };

            public bool TryCreate(string name, int? seed, out WorldInfo world)
            {
                world = Current = new WorldInfo { Name = name, Seed = seed ?? 42 };
                return true;
            }

            public bool TryOpen(string name, out WorldInfo world)
            {
                world = Current;
                return world?.Name == name;
            }

            public bool SaveCurrent() => true;
            public bool IsFromNewerGame(string name) => false;
            public bool Delete(string name) => false;
        }
    }
}

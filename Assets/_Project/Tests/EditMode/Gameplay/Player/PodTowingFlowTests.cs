using Novent.Core.Events;
using Novent.Gameplay.Interaction;
using Novent.Gameplay.Player;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Map;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Player
{
    /// <summary>Towing through the real interaction rules, with the E key as the player uses it.</summary>
    public sealed class PodTowingFlowTests
    {
        private static readonly PlayerCommand s_hold = new() { InteractHeld = true };
        private static readonly PlayerCommand s_press = new() { InteractHeld = true, InteractPressed = true };

        private PlayerRig _rig;
        private Interactions _interactions;

        [SetUp]
        public void SetUp()
        {
            EventBusRegistry.ClearAll();
            _rig = new PlayerRig();
            _rig.Launch();
            _rig.Map.Scenes[SceneIds.Cinder] = new MapScene
            {
                Id = SceneIds.Cinder,
                Marks = new[] { new MapMark(GameIds.PodIngrid, RescuePods.PodMarkKind, Vector2.right, Vector2.zero, 0f, 0f) }
            };
            _rig.Pods.BeginTrip(_rig.Map, new FakeStory());
            _interactions = new Interactions(_rig.Commands);
            _interactions.AddProvider(new PodInteractions(_rig.Pods, () => _rig.Map, _rig.Requests, _rig.Numbers));
            _interactions.SetActor(_rig.Flyer);
            Run(1, default);
        }

        [TearDown]
        public void TearDown()
        {
            _rig.Pods.Dispose();
            EventBusRegistry.ClearAll();
        }

        [Test]
        public void HoldingE_HooksAfterPointFourSecondsAndNeedsANewPressToLetGo()
        {
            Run(1, s_press);
            Run(18, s_hold);
            Assert.That(_rig.Flyer.TowedPodId, Is.Null);
            Run(1, s_hold);
            Assert.That(_rig.Flyer.TowedPodId, Is.EqualTo(GameIds.PodIngrid));

            Run(100, s_hold);
            Assert.That(_rig.Flyer.TowedPodId, Is.EqualTo(GameIds.PodIngrid), "still the same press");
            Run(1, default);
            Run(1, s_press);
            Assert.That(_rig.Flyer.TowedPodId, Is.Null);
            Run(100, s_hold);

            Assert.That(_rig.Flyer.TowedPodId, Is.Null, "letting go must not hook again");
        }

        private void Run(int steps, PlayerCommand command)
        {
            for (var i = 0; i < steps; i++)
            {
                _rig.Run(1, command);
                _interactions.Step(PlayerRig.Step);
            }
        }
    }
}

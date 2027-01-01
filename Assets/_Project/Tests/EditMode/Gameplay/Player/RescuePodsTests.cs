using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Player;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Player
{
    public sealed class RescuePodsTests
    {
        private const float Close = 0.001f;

        private static readonly PlayerCommand s_left = new() { Move = Vector2.left };

        private PlayerRig _rig;
        private PodInteractions _provider;
        private FakeStory _story;
        private List<string> _delivered;

        [SetUp]
        public void SetUp()
        {
            EventBusRegistry.ClearAll();
            _rig = new PlayerRig();
            _story = new FakeStory();
            _provider = new PodInteractions(_rig.Pods, () => _rig.Map, _rig.Requests, _rig.Numbers);
            _delivered = new List<string>();
            EventBus<PodDeliveredEvent>.Subscribe(e => _delivered.Add(e.PodId));
        }

        [TearDown]
        public void TearDown()
        {
            _rig.Pods.Dispose();
            EventBusRegistry.ClearAll();
        }

        [Test]
        public void BeginTrip_CrewMemberAlreadyHome_LeavesThatPodOut()
        {
            _story.Reached.Add(GameIds.MilestoneIngrid);

            Begin();

            Assert.That(_rig.Pods.All, Has.Count.EqualTo(1));
            Assert.That(_rig.Pods.All[0].Id, Is.EqualTo(GameIds.PodLinh));
        }

        [Test]
        public void Collect_InReach_OffersToHookWithAHold()
        {
            Begin(near: new Vector2(17.4f, 15f));

            var option = Options()[0];

            Assert.That(option.Kind, Is.EqualTo(InteractionKinds.AttachPod));
            Assert.That(option.TargetId, Is.EqualTo(GameIds.PodIngrid));
            Assert.That(option.HoldSeconds, Is.EqualTo(0.4f));
        }

        [Test]
        public void Collect_OutOfReachOrOtherSpace_OffersNothing()
        {
            Begin(near: new Vector2(17.6f, 15f));
            Assert.That(Options(), Is.Empty);

            _rig.Flyer.Teleport(new Vector2(16f, 15f));
            _rig.Map.Current = new MapScene { Id = SceneIds.Belt, Geometry = PlayerRig.Space() };

            Assert.That(Options(), Is.Empty);
        }

        [Test]
        public void Tow_Attached_SlowsDownCostsMoreOxygenAndForbidsDash()
        {
            Begin(near: new Vector2(16f, 15f));
            Attach();
            var flyer = _rig.Flyer;

            Assert.That(flyer.TowedPodId, Is.EqualTo(GameIds.PodIngrid));
            Assert.That(flyer.OxygenDrain, Is.EqualTo(1.25f));
            _rig.Run(60, new PlayerCommand { Move = Vector2.right, DashPressed = true });

            Assert.That(flyer.Velocity.x, Is.EqualTo(3.75f).Within(Close));
            Assert.That(flyer.Oxygen, Is.EqualTo(330f - 1.5f).Within(Close));
        }

        [Test]
        public void Tow_AttachedMidDash_EndsTheDash()
        {
            Begin(near: new Vector2(16f, 15f));
            _rig.Run(1, new PlayerCommand { DashPressed = true });

            Attach();
            _rig.Run(1);

            Assert.That(_rig.Flyer.IsDashing, Is.False);
            Assert.That(_rig.Flyer.Velocity.magnitude, Is.LessThanOrEqualTo(3.75f));
        }

        [Test]
        public void Step_BeyondTheRope_DragsThePodBehind()
        {
            Begin(near: new Vector2(16f, 15f));
            Attach();
            var pod = _rig.Pods.All[0];

            _rig.Run(40, new PlayerCommand { Move = Vector2.right });
            Assert.That(pod.Position, Is.EqualTo(new Vector2(16f, 15f)), "slack rope");
            _rig.Run(100, new PlayerCommand { Move = Vector2.right });

            Assert.That(Vector2.Distance(pod.Position, _rig.Flyer.Position), Is.EqualTo(3f).Within(Close));
            Assert.That(pod.PreviousPosition.x, Is.LessThan(pod.Position.x));
        }

        [Test]
        public void Release_PressedWhileTowing_LeavesThePodThere()
        {
            Begin(near: new Vector2(16f, 15f));
            Attach();
            var option = Options()[0];
            Assert.That(option.Kind, Is.EqualTo(InteractionKinds.ReleasePod));
            Assert.That(option.HoldSeconds, Is.Zero);

            _provider.Complete(_rig.Flyer, option);

            Assert.That(_rig.Flyer.TowedPodId, Is.Null);
            Assert.That(_rig.Pods.All[0].IsTowed, Is.False);
        }

        [Test]
        public void Step_PodReachesTheDock_IsDeliveredOnce()
        {
            Begin(near: new Vector2(16f, 15f));
            Attach();

            for (var i = 0; i < 600 && _delivered.Count == 0; i++)
            {
                _rig.Run(1, new PlayerCommand { Move = (new Vector2(4f, 4f) - _rig.Flyer.Position).normalized });
            }
            _rig.Run(10);

            Assert.That(_delivered, Is.EqualTo(new[] { GameIds.PodIngrid }));
            Assert.That(_rig.Flyer.TowedPodId, Is.Null);
            Assert.That(_rig.Pods.All, Has.Count.EqualTo(1));
        }

        [Test]
        public void Requests_FromPlayersWhoMayNot_ChangeNothing()
        {
            Begin(near: new Vector2(16f, 15f));
            var stranger = new PlayerId(7);
            _rig.Requests.Deliver(stranger, new AttachPodRequest { PodId = GameIds.PodIngrid });
            Assert.That(_rig.Pods.All[0].IsTowed, Is.False, "no flyer in this trip");

            var far = new FakeFlyer(stranger) { Position = new Vector2(40f, 40f) };
            _rig.Roster.AddRemote(far);
            _rig.Requests.Deliver(stranger, new AttachPodRequest { PodId = GameIds.PodIngrid });
            Assert.That(_rig.Pods.All[0].IsTowed, Is.False, "too far");

            Attach();
            far.Position = new Vector2(16f, 15f);
            _rig.Requests.Deliver(stranger, new AttachPodRequest { PodId = GameIds.PodIngrid });
            _rig.Requests.Deliver(stranger, new ReleasePodRequest { PodId = GameIds.PodIngrid });
            _rig.Requests.Deliver(stranger, new DeliverPodRequest { PodId = GameIds.PodIngrid, Position = new Vector2(4f, 4f) });
            Assert.That(_rig.Flyer.TowedPodId, Is.EqualTo(GameIds.PodIngrid));

            _rig.Requests.Deliver(PlayerRig.Me, new DeliverPodRequest { PodId = GameIds.PodIngrid, Position = new Vector2(16f, 15f) });
            Assert.That(_delivered, Is.Empty, "not at the dock");
        }

        [Test]
        public void Step_RemoteTowerLeaves_ReleasesThePod()
        {
            Begin(near: Vector2.zero);
            var mate = new FakeFlyer(new PlayerId(7)) { Position = new Vector2(16f, 15f) };
            _rig.Roster.AddRemote(mate);
            _rig.Requests.Deliver(mate.Owner, new AttachPodRequest { PodId = GameIds.PodIngrid });
            mate.Position = new Vector2(22f, 15f);
            _rig.Run(1);
            Assert.That(_rig.Pods.All[0].Position, Is.EqualTo(new Vector2(19f, 15f)));

            _rig.Roster.RemoveRemote(mate.Owner);
            _rig.Run(1);

            Assert.That(_rig.Pods.All[0].IsTowed, Is.False);
        }

        [Test]
        public void Teleport_WhileTowing_DropsRopeVelocityAndHolds()
        {
            Begin(near: new Vector2(16f, 15f));
            Attach();
            _rig.Run(20, s_left);
            var cancels = _rig.Interactions.CancelCount;

            _rig.Flyer.Teleport(new Vector2(50f, 50f));

            Assert.That(_rig.Flyer.TowedPodId, Is.Null);
            Assert.That(_rig.Flyer.Velocity, Is.EqualTo(Vector2.zero));
            Assert.That(_rig.Flyer.PreviousPosition, Is.EqualTo(new Vector2(50f, 50f)));
            Assert.That(_rig.Interactions.CancelCount, Is.EqualTo(cancels + 1));
        }

        [Test]
        public void Crew_TwoRopesUseSharedSpeed_AndReleaseLeavesTheOtherRope()
        {
            Begin(new Vector2(16f, 15f), isCrewTrip: true);
            var mate = new FakeFlyer(new PlayerId(7)) { Position = _rig.Flyer.Position };
            _rig.Roster.AddRemote(mate);
            Attach();
            _rig.Requests.Deliver(mate.Owner, new AttachPodRequest { PodId = GameIds.PodIngrid });

            _rig.Run(60, new PlayerCommand { Move = Vector2.right });

            Assert.That(_rig.Flyer.Velocity.x, Is.EqualTo(4.8f).Within(Close));
            _rig.Requests.Deliver(mate.Owner, new ReleasePodRequest { PodId = GameIds.PodIngrid });
            _rig.Run(60, new PlayerCommand { Move = Vector2.right });

            Assert.That(_rig.Flyer.Velocity.x, Is.EqualTo(3.75f).Within(Close));
            Assert.That(_rig.Flyer.TowedPodId, Is.EqualTo(GameIds.PodIngrid));
            Assert.That(_rig.Pods.TowedBy(mate.Owner), Is.Null);
        }

        [Test]
        public void Crew_BothRopesAtDock_DeliveryOnlyCountsOnce()
        {
            Begin(new Vector2(16f, 15f), isCrewTrip: true);
            var mate = new FakeFlyer(new PlayerId(7)) { Position = _rig.Flyer.Position };
            _rig.Roster.AddRemote(mate);
            Attach();
            _rig.Requests.Deliver(mate.Owner, new AttachPodRequest { PodId = GameIds.PodIngrid });
            var pod = _rig.Pods.TowedBy(mate.Owner);
            pod.PlaceAt(new Vector2(4f, 4f));

            _rig.Pods.DeliverDocked();
            _rig.Pods.DeliverDocked();

            Assert.That(_delivered, Is.EqualTo(new[] { GameIds.PodIngrid }));
        }

        private void Begin(Vector2 near = default, bool isCrewTrip = false)
        {
            _rig.Launch(isCrewTrip);
            _rig.Map.Scenes[SceneIds.Cinder] = new MapScene
            {
                Id = SceneIds.Cinder,
                Marks = new[]
                {
                    Mark(GameIds.PodIngrid, RescuePods.PodMarkKind, 16f, 15f),
                    Mark("POD-M1", "DeadPod", 20f, 15f),
                    Mark(GameIds.PodLinh, RescuePods.PodMarkKind, 36f, 19f)
                },
                Beacons = new[] { new BeaconPoint(RescuePods.DockBeaconId, new Vector2(4f, 4f), null) }
            };
            _rig.Pods.BeginTrip(_rig.Map, _story, isCrewTrip);
            _rig.Flyer.Teleport(near);
        }

        private static MapMark Mark(string id, string kind, float x, float y)
        {
            return new MapMark(id, kind, new Vector2(x, y), Vector2.zero, 0f, 0f);
        }

        private List<InteractionOption> Options()
        {
            var options = new List<InteractionOption>();
            _provider.Collect(_rig.Flyer, options);
            return options;
        }

        private void Attach()
        {
            _provider.Complete(_rig.Flyer, Options()[0]);
        }
    }
}

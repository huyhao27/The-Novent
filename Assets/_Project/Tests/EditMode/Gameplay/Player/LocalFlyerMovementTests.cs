using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Player
{
    /// <summary>Golden numbers come from running the design demo with the same inputs at the same step.</summary>
    public sealed class LocalFlyerMovementTests
    {
        private const float Close = 0.001f;

        private static readonly PlayerCommand s_right = new() { Move = Vector2.right };
        private static readonly PlayerCommand s_left = new() { Move = Vector2.left };

        private PlayerRig _rig;

        [SetUp]
        public void SetUp()
        {
            EventBusRegistry.ClearAll();
            _rig = new PlayerRig();
        }

        [TearDown]
        public void TearDown()
        {
            EventBusRegistry.ClearAll();
        }

        [Test]
        public void Step_FullThrust_ReachesMaxSpeedInSeventeenSteps()
        {
            var flyer = _rig.Launch();

            _rig.Run(10, s_right);
            Assert.That(flyer.Velocity.x, Is.EqualTo(3.6f).Within(Close));
            Assert.That(flyer.Position.x, Is.EqualTo(0.36f).Within(Close));
            _rig.Run(6, s_right);
            Assert.That(flyer.Velocity.x, Is.LessThan(5.99f));
            _rig.Run(1, s_right);
            Assert.That(flyer.Velocity.x, Is.EqualTo(6f).Within(Close));
            _rig.Run(43, s_right);
            Assert.That(flyer.Position.x, Is.EqualTo(6.2f).Within(Close));
        }

        [Test]
        public void Step_DiagonalKeys_IsNotFaster()
        {
            var flyer = _rig.Launch();

            _rig.Run(60, new PlayerCommand { Move = Vector2.one });

            Assert.That(flyer.Velocity.magnitude, Is.EqualTo(6f).Within(Close));
        }

        [Test]
        public void Step_KeysReleased_BrakesInOnePointOneUnits()
        {
            var flyer = _rig.Launch();
            _rig.Run(60, s_right);
            var from = flyer.Position.x;

            _rig.Run(1);
            Assert.That(flyer.IsBraking, Is.True);
            Assert.That(_rig.RunToRest(), Is.EqualTo(18));
            Assert.That(flyer.Position.x - from, Is.EqualTo(1.125f).Within(Close));
            Assert.That(flyer.IsBraking, Is.False);
        }

        [Test]
        public void Step_KeysReleasedWhileSlow_BrakesWithoutShowingIt()
        {
            var flyer = _rig.Launch();
            _rig.Run(3, s_right);

            _rig.Run(1);

            Assert.That(flyer.IsBraking, Is.False);
            Assert.That(flyer.Velocity.x, Is.EqualTo(0.76f).Within(Close));
        }

        [Test]
        public void Step_KeysReleasedInAVent_DriftsAsUsualUntilItIsGone()
        {
            var flyer = _rig.Launch();
            _rig.Run(60, s_right);
            _rig.Hazards.Flow = _ => new Vector2(0f, 4f);
            _rig.Run(1, s_right);

            _rig.Run(1);

            Assert.That(flyer.IsBraking, Is.False);
            Assert.That(flyer.Velocity.x, Is.EqualTo(5.76f).Within(Close));
        }

        [Test]
        public void Step_KeysReleasedOnTheRim_DriftsAsUsual()
        {
            var flyer = _rig.Launch();
            _rig.Run(60, s_right);
            _rig.Map.Rim = new Vector2(0f, 4f);
            _rig.Run(1, s_right);

            _rig.Run(1);

            Assert.That(flyer.IsBraking, Is.False);
            Assert.That(flyer.Velocity.x, Is.EqualTo(5.76f).Within(Close));
        }

        [Test]
        public void Step_KeysReleasedWhileKnockedBack_DriftsAsUsual()
        {
            var flyer = _rig.Launch();
            _rig.Run(60, s_right);
            flyer.TakeHit(new FlyerHit { SourceId = "shove", PushVelocity = new Vector2(0f, 4f), PushSeconds = 1f });
            _rig.Run(1, s_right);

            _rig.Run(1);

            Assert.That(flyer.IsBraking, Is.False);
            Assert.That(flyer.Velocity.x, Is.EqualTo(5.76f).Within(Close));
        }

        [Test]
        public void Step_KeysLostToAHit_DriftsAsUsual()
        {
            var flyer = _rig.Launch();
            _rig.Run(60, s_right);
            flyer.TakeHit(new FlyerHit { SourceId = "stun", IsHazard = true, StunSeconds = 1f });
            _rig.Run(1, s_right);

            _rig.Run(1);

            Assert.That(flyer.IsBraking, Is.False);
            Assert.That(flyer.Velocity.x, Is.EqualTo(5.76f).Within(Close));
        }

        [Test]
        public void Dash_FromRestWithKeysThenReleased_DriftsAsUsual()
        {
            var flyer = _rig.Launch();
            _rig.Run(1, new PlayerCommand { Move = Vector2.right, DashPressed = true });
            _rig.Run(11);

            Assert.That(flyer.IsBraking, Is.False);
            Assert.That(flyer.Velocity.x, Is.EqualTo(5.76f).Within(Close));
        }

        [Test]
        public void Step_ReverseKeys_BrakesHarderThenAcceleratesNormally()
        {
            var flyer = _rig.Launch();
            _rig.Run(60, s_right);
            var from = flyer.Position.x;

            _rig.Run(20, s_left);
            Assert.That(flyer.Position.x - from, Is.EqualTo(0.38222f).Within(Close));
            Assert.That(flyer.Velocity.x, Is.EqualTo(-3.2f).Within(Close));
            _rig.Run(20, s_left);
            Assert.That(flyer.Position.x - from, Is.EqualTo(-1.8f).Within(Close));
        }

        [Test]
        public void Dash_WithKeys_TravelsThreePointThreeUnitsAndDriftsOnAtMaxSpeed()
        {
            var flyer = _rig.Launch();
            var command = new PlayerCommand { Move = Vector2.one, DashPressed = true };

            _rig.Run(1, command);
            Assert.That(flyer.State, Is.EqualTo(FlyerState.Dashing));
            Assert.That(flyer.Velocity.magnitude, Is.EqualTo(15f).Within(Close));
            Assert.That(flyer.Oxygen, Is.EqualTo(325.98f).Within(Close));
            _rig.Run(10);
            Assert.That(flyer.State, Is.EqualTo(FlyerState.Flying));
            Assert.That(flyer.Position.magnitude, Is.EqualTo(3.3f).Within(Close));
            Assert.That(flyer.Velocity.magnitude, Is.EqualTo(6f).Within(Close));
            _rig.RunToRest();
            Assert.That(flyer.Position.magnitude, Is.EqualTo(4.8f).Within(Close));
        }

        [Test]
        public void Dash_WithoutKeys_GoesWhereTheBodyFaces()
        {
            var flyer = _rig.Launch();
            _rig.Run(5, new PlayerCommand { Move = Vector2.up });
            _rig.RunToRest();
            var from = flyer.Position;

            _rig.Run(11, new PlayerCommand { DashPressed = true });

            Assert.That((flyer.Position - from).y, Is.EqualTo(3.3f).Within(Close));
        }

        [Test]
        public void Dash_Again_WaitsForTheCooldownFromItsStart()
        {
            var flyer = _rig.Launch();
            var dashes = 0;
            EventBus<PlayerDashedEvent>.Subscribe(_ => dashes++);
            _rig.Run(1, new PlayerCommand { DashPressed = true });
            Assert.That(flyer.DashCooldownRemaining, Is.EqualTo(1.2f).Within(Close));

            _rig.Run(20);
            _rig.Run(30, new PlayerCommand { DashPressed = true });
            Assert.That(dashes, Is.EqualTo(1));
            _rig.Run(9);
            Assert.That(flyer.DashCooldownRemaining, Is.EqualTo(0.02f).Within(Close));
            _rig.Run(1, new PlayerCommand { DashPressed = true });
            Assert.That(dashes, Is.EqualTo(2));
        }

        [Test]
        public void Dash_PressedJustBeforeItIsReady_HappensWhenReady()
        {
            _rig.Launch();
            var dashes = 0;
            EventBus<PlayerDashedEvent>.Subscribe(_ => dashes++);
            _rig.Run(55, new PlayerCommand { DashPressed = true });

            _rig.Run(1, new PlayerCommand { DashPressed = true });
            Assert.That(dashes, Is.EqualTo(1));
            _rig.Run(6);

            Assert.That(dashes, Is.EqualTo(2));
        }

        [Test]
        public void Dash_BufferedBeforeFilm_IsCanceledByFirstResumedCommand()
        {
            _rig.Launch();
            var dashes = 0;
            EventBus<PlayerDashedEvent>.Subscribe(_ => dashes++);
            _rig.Run(55, new PlayerCommand { DashPressed = true });
            _rig.Run(1, new PlayerCommand { DashPressed = true });
            Assert.That(dashes, Is.EqualTo(1));

            _rig.Run(1, new PlayerCommand { IsInputReset = true });
            _rig.Run(6);
            Assert.That(dashes, Is.EqualTo(1));
        }

        [Test]
        public void Dash_OxygenNotAboveItsCost_DoesNothing()
        {
            _rig.Stats.MaxOxygen = _rig.Numbers.DashOxygenCost;
            var flyer = _rig.Launch();

            _rig.Run(1, new PlayerCommand { DashPressed = true });

            Assert.That(flyer.IsDashing, Is.False);
        }

        [Test]
        public void Dash_Starting_InterruptsHoldsAsDash()
        {
            _rig.Launch();

            _rig.Run(1, new PlayerCommand { DashPressed = true });

            Assert.That(_rig.Interactions.Interrupts, Is.EqualTo(new[] { InteractionInterrupts.Dash }));
        }

        [Test]
        public void Step_InsideAVent_IsCarriedAtOnceAndFadesOutside()
        {
            var flyer = _rig.Launch();
            _rig.Hazards.Flow = p => p.x < 6.39f ? new Vector2(4f, 0f) : Vector2.zero;

            _rig.Run(25);
            Assert.That(flyer.Position.x, Is.EqualTo(2f).Within(Close));
            _rig.Run(200);

            Assert.That(flyer.Position.x, Is.EqualTo(7.06667f).Within(Close));
            Assert.That(_rig.Interactions.Interrupts, Is.Empty);
        }

        [Test]
        public void Step_ExternalPushes_AreCappedButTheRimIsNot()
        {
            var flyer = _rig.Launch();
            _rig.Hazards.Flow = _ => new Vector2(20f, 0f);
            _rig.Map.Rim = new Vector2(0f, 18f);

            _rig.Run(1);

            Assert.That(flyer.Velocity.x, Is.EqualTo(12f).Within(Close));
            Assert.That(flyer.Velocity.y, Is.EqualTo(18f).Within(Close));
        }

        [Test]
        public void Step_CarriedByTheRim_SteersWeaker()
        {
            var flyer = _rig.Launch();
            _rig.Map.RimInputFactor = 0.5f;

            _rig.Run(60, s_right);

            Assert.That(flyer.Velocity.x, Is.EqualTo(3f).Within(Close));
        }

        [Test]
        public void Step_AgainstARotatedBox_SlidesAlongIt()
        {
            var flyer = _rig.Launch(MapSolid.Box("b", "Wreck", new Vector2(5f, 0f), new Vector2(2f, 6f), 30f, 1f));

            _rig.Run(100, new PlayerCommand { Move = new Vector2(1f, 0.2f) });

            Assert.That(flyer.Position.x, Is.EqualTo(4.29995f).Within(0.01f));
            Assert.That(flyer.Position.y, Is.EqualTo(-1.58767f).Within(0.01f));
        }

        [Test]
        public void Step_StuckInASolid_IsPutOutsideAfterTwoSeconds()
        {
            var geometry = new StuckGeometry();
            var flyer = _rig.Launch();
            flyer.Enter(geometry, Vector2.zero, 0f);

            _rig.Run(100);
            Assert.That(flyer.Position, Is.EqualTo(Vector2.zero));
            _rig.Run(1);

            Assert.That(flyer.Position, Is.EqualTo(StuckGeometry.Outside));
        }

        [Test]
        public void Facing_UsingATool_TurnsToThePointerThenBackAfterTheHold()
        {
            var flyer = _rig.Launch();
            _rig.Run(5, new PlayerCommand { IsAiming = true, AimPoint = new Vector2(0f, 10f), FireHeld = true });
            Assert.That(flyer.Facing.y, Is.EqualTo(1f).Within(Close));

            var flyingRight = new PlayerCommand { Move = Vector2.right, IsAiming = true, AimPoint = new Vector2(-50f, 0f) };
            _rig.Run(19, flyingRight);
            Assert.That(flyer.Facing.x, Is.EqualTo(-1f).Within(Close));
            _rig.Run(8, flyingRight);

            Assert.That(flyer.Facing.x, Is.EqualTo(1f).Within(Close));
        }

        [Test]
        public void Facing_PointerMovesWithoutToolUse_StaysAlongTheFlight()
        {
            var flyer = _rig.Launch();

            _rig.Run(10, new PlayerCommand { Move = Vector2.right, IsAiming = true, AimPoint = new Vector2(0f, 10f) });

            Assert.That(flyer.Facing.x, Is.EqualTo(1f).Within(Close));
        }

        /// <summary>A place nothing can move out of by itself.</summary>
        private sealed class StuckGeometry : IMapGeometry
        {
            public static readonly Vector2 Outside = new(3f, 0f);

            public IReadOnlyList<MapSolid> Solids => Array.Empty<MapSolid>();

            public Rect Bounds => new(-10f, -10f, 20f, 20f);

            public SweepResult Sweep(Vector2 position, Vector2 displacement, float radius, float cornerCorrection)
            {
                return new SweepResult(position, false, Vector2.zero, null);
            }

            public Vector2 Slide(Vector2 position, Vector2 displacement, float radius)
            {
                return position;
            }

            public bool IsFree(Vector2 position, float radius)
            {
                return position == Outside;
            }

            public Vector2 NearestFree(Vector2 position, float radius)
            {
                return Outside;
            }

            public bool HasLineOfSight(Vector2 from, Vector2 to)
            {
                return true;
            }

            public float RayDistance(Vector2 origin, Vector2 direction, float max)
            {
                return max;
            }
        }
    }
}

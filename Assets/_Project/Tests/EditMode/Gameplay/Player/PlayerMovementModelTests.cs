using System.Collections.Generic;
using NUnit.Framework;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Player;
using Novent.Gameplay.Shared.Events;
using UnityEngine;

namespace Novent.Tests.Gameplay.Player
{
    public class PlayerMovementModelTests
    {
        private const float Dt = 0.02f;
        private const float Tolerance = 0.05f;

        private PlayerMovementConfig _config;
        private PlayerMovementModel _model;
        private List<PlayerMovementStateChangedEvent> _events;

        [SetUp]
        public void SetUp()
        {
            EventBusRegistry.ClearAll();
            _config = ScriptableObject.CreateInstance<PlayerMovementConfig>();
            _model = new PlayerMovementModel(_config, PlayerId.Local);
            _events = new List<PlayerMovementStateChangedEvent>();
            EventBus<PlayerMovementStateChangedEvent>.Subscribe(_events.Add);
        }

        [TearDown]
        public void TearDown()
        {
            EventBusRegistry.ClearAll();
            Object.DestroyImmediate(_config);
        }

        [Test]
        public void Step_ThrustForAcceleratingTime_ReachesMaxSpeed()
        {
            // GDD: 6 u/s reached after 0.33 s at 18 u/s².
            Run(Vector2.up, false, 0.34f);

            Assert.AreEqual(_config.MaxSpeed, _model.Speed, Tolerance);
            Assert.AreEqual(PlayerMovementState.Thrusting, _model.State);
        }

        [Test]
        public void Step_Diagonal_DoesNotExceedMaxSpeed()
        {
            Run(new Vector2(1f, 1f), false, 2f);

            Assert.AreEqual(_config.MaxSpeed, _model.Speed, 0.001f);
            Assert.AreEqual(_model.Velocity.x, _model.Velocity.y, 0.001f);
        }

        [Test]
        public void Step_ReleaseAtMaxSpeed_CoastsAboutOnePointFiveUnits()
        {
            _model.SetVelocity(Vector2.right * _config.MaxSpeed);

            var distance = Run(Vector2.zero, false, 1f);

            // GDD: friction 12 u/s² → stops in 0.5 s and slides 1.5 u.
            Assert.AreEqual(1.5f, distance, 0.1f);
            Assert.AreEqual(Vector2.zero, _model.Velocity);
            Assert.AreEqual(PlayerMovementState.Idle, _model.State);
        }

        [Test]
        public void Step_BrakeAtMaxSpeed_StopsWithinHalfUnit()
        {
            _model.SetVelocity(Vector2.right * _config.MaxSpeed);

            var distance = Run(Vector2.zero, true, 0.5f);

            // GDD MVP criterion: stop within 0.5 u using Brake.
            Assert.LessOrEqual(distance, 0.5f + Tolerance);
            Assert.AreEqual(Vector2.zero, _model.Velocity);
        }

        [Test]
        public void Step_BrakeWhileHoldingMove_OverridesThrust()
        {
            _model.SetVelocity(Vector2.up * _config.MaxSpeed);

            Run(Vector2.up, true, 0.5f);

            Assert.AreEqual(Vector2.zero, _model.Velocity);
        }

        [Test]
        public void Step_ThrustAgainstDrift_UsesReverseMultiplier()
        {
            _model.SetVelocity(Vector2.right * _config.MaxSpeed);

            _model.Step(Vector2.left, false, Dt);

            var expectedSpeed = _config.MaxSpeed - _config.Acceleration * _config.ReverseAccelerationMultiplier * Dt;
            Assert.AreEqual(expectedSpeed, _model.Velocity.x, 0.001f);
        }

        [Test]
        public void Step_TurnNinetyDegrees_KeepsSomeOldDrift()
        {
            _model.SetVelocity(Vector2.right * _config.MaxSpeed);

            _model.Step(Vector2.up, false, Dt);

            Assert.Greater(_model.Velocity.x, 0f);
            Assert.Greater(_model.Velocity.y, 0f);
        }

        [Test]
        public void Step_InputInsideDeadZone_TreatedAsNoInput()
        {
            Run(new Vector2(0.1f, 0f), false, 1f);

            Assert.AreEqual(Vector2.zero, _model.Velocity);
            Assert.AreEqual(PlayerMovementState.Idle, _model.State);
        }

        [Test]
        public void Step_ZeroDeltaTime_ChangesNothing()
        {
            _model.SetVelocity(Vector2.one);

            _model.Step(Vector2.up, false, 0f);

            Assert.AreEqual(Vector2.one, _model.Velocity);
        }

        [Test]
        public void Step_ThrustLeft_FacesLeftAndKeepsFacingWhenDrifting()
        {
            _model.Step(Vector2.left, false, Dt);
            _model.Step(Vector2.zero, false, Dt);

            Assert.AreEqual(-1, _model.FacingSign);
        }

        [Test]
        public void Step_ThrustThenBrakeToStop_PublishesStateChangesOnce()
        {
            Run(Vector2.up, false, 0.2f);
            Run(Vector2.zero, true, 0.5f);

            CollectionAssert.AreEqual(
                new[] { PlayerMovementState.Thrusting, PlayerMovementState.Braking, PlayerMovementState.Idle },
                _events.ConvertAll(e => e.Current));
            Assert.AreEqual(PlayerId.Local, _events[0].Player);
        }

        [Test]
        public void SnapToEightDirections_OffAxisInput_ReturnsNearestUnitDirection()
        {
            var snapped = PlayerMovementModel.SnapToEightDirections(new Vector2(1f, 0.3f));
            var diagonal = PlayerMovementModel.SnapToEightDirections(new Vector2(0.9f, 1f));

            Assert.AreEqual(1f, snapped.x, 0.001f);
            Assert.AreEqual(0f, snapped.y, 0.001f);
            Assert.AreEqual(Mathf.Sqrt(0.5f), diagonal.x, 0.001f);
            Assert.AreEqual(Mathf.Sqrt(0.5f), diagonal.y, 0.001f);
        }

        [Test]
        public void StoppingDistance_GddNumbers_MatchTable()
        {
            Assert.AreEqual(1.5f, PlayerMovementModel.StoppingDistance(6f, 12f), 0.001f);
            Assert.AreEqual(0.5f, PlayerMovementModel.StoppingDistance(6f, 36f), 0.001f);
        }

        [Test]
        public void Step_ThrustFromRest_PublishesLaunchOnce()
        {
            var launches = new List<PlayerLaunchedEvent>();
            EventBus<PlayerLaunchedEvent>.Subscribe(launches.Add);

            Run(Vector2.right, false, 0.5f);

            Assert.AreEqual(1, launches.Count);
            Assert.AreEqual(Vector2.right, launches[0].Direction);
        }

        [Test]
        public void Step_ThrustWhileDriftingFast_DoesNotLaunch()
        {
            var launches = new List<PlayerLaunchedEvent>();
            EventBus<PlayerLaunchedEvent>.Subscribe(launches.Add);
            _model.SetVelocity(Vector2.right * 3f);

            _model.Step(Vector2.right, false, Dt);

            Assert.AreEqual(0, launches.Count);
        }

        [Test]
        public void Step_LaunchImpulse_KicksSpeedOnFirstStep()
        {
            SetConfig("_launchImpulse", 2f);

            _model.Step(Vector2.up, false, Dt);

            Assert.AreEqual(2f + _config.Acceleration * Dt, _model.Speed, 0.001f);
        }

        [Test]
        public void Step_WithSpoolUp_AcceleratesSlowerAtStartThanAtEnd()
        {
            SetConfig("_launchAccelerationScale", 0.25f);
            SetConfig("_accelerationRampTime", 1f);
            SetConfig("_maxSpeed", 100f);

            _model.Step(Vector2.up, false, Dt);
            var firstGain = _model.Speed;
            Run(Vector2.up, false, 1f);
            var before = _model.Speed;
            _model.Step(Vector2.up, false, Dt);
            var lateGain = _model.Speed - before;

            Assert.AreEqual(_config.Acceleration * 0.25f * Dt, firstGain, 0.001f);
            Assert.AreEqual(_config.Acceleration * Dt, lateGain, 0.001f);
        }

        [Test]
        public void Step_ReleaseWithDriftDrag_SlidesAsEstimatedAndStops()
        {
            SetConfig("_friction", 0.8f);
            SetConfig("_driftDrag", 0.5f);
            _model.SetVelocity(Vector2.right * 6f);

            var distance = Run(Vector2.zero, false, 30f);

            // Far longer than the GDD 1.5 u coast, and it still comes to a full stop.
            Assert.Greater(distance, 5f);
            Assert.AreEqual(PlayerMovementModel.EstimateCoastDistance(_config, 6f), distance, 0.05f);
            Assert.AreEqual(Vector2.zero, _model.Velocity);
        }

        [Test]
        public void Step_BrakeWithSpaceFeel_StillStopsWithinHalfUnit()
        {
            SetConfig("_driftDrag", 0.5f);
            SetConfig("_friction", 0.8f);
            _model.SetVelocity(Vector2.right * _config.MaxSpeed);

            var distance = Run(Vector2.zero, true, 0.5f);

            Assert.LessOrEqual(distance, 0.5f + Tolerance);
        }

        [Test]
        public void RegisterImpact_FastIntoWall_PublishesImpactAndStopsNormalSpeed()
        {
            var impacts = new List<PlayerImpactEvent>();
            EventBus<PlayerImpactEvent>.Subscribe(impacts.Add);
            _model.SetVelocity(new Vector2(3f, 5f));

            // Wall on the right of the player: normal points back toward -x.
            var isCrash = _model.RegisterImpact(Vector2.left, Vector3.zero);

            Assert.IsFalse(isCrash, "3 u/s into the wall is below the 4 u/s default threshold");
            Assert.AreEqual(0, impacts.Count);
            Assert.AreEqual(new Vector2(0f, 5f), _model.Velocity, "slow touch keeps only the slide along the wall");

            _model.SetVelocity(new Vector2(6f, 1f));
            isCrash = _model.RegisterImpact(Vector2.left, Vector3.one);

            Assert.IsTrue(isCrash);
            Assert.AreEqual(1, impacts.Count);
            Assert.AreEqual(6f, impacts[0].ImpactSpeed, 0.001f);
            Assert.AreEqual(Vector3.one, impacts[0].Point);
            Assert.AreEqual(new Vector2(0f, 1f), _model.Velocity);
        }

        [Test]
        public void RegisterImpact_MovingAwayFromSurface_IsIgnored()
        {
            _model.SetVelocity(Vector2.left * 6f);

            var isCrash = _model.RegisterImpact(Vector2.left, Vector3.zero);

            Assert.IsFalse(isCrash);
            Assert.AreEqual(Vector2.left * 6f, _model.Velocity);
        }

        [Test]
        public void RegisterImpact_WithinCooldown_DoesNotCrashAgainUntilTimePasses()
        {
            _model.SetVelocity(Vector2.right * 6f);
            Assert.IsTrue(_model.RegisterImpact(Vector2.left, Vector3.zero));

            _model.SetVelocity(Vector2.right * 6f);
            Assert.IsFalse(_model.RegisterImpact(Vector2.left, Vector3.zero));

            Run(Vector2.right, false, _config.ImpactCooldown + Dt);
            _model.SetVelocity(Vector2.right * 6f);
            Assert.IsTrue(_model.RegisterImpact(Vector2.left, Vector3.zero));
        }

        [Test]
        public void RegisterImpact_CrashWithBounce_ReflectsPartOfSpeed()
        {
            SetConfig("_impactBounce", 0.4f);
            _model.SetVelocity(Vector2.right * 5f);

            _model.RegisterImpact(Vector2.left, Vector3.zero);

            Assert.AreEqual(-2f, _model.Velocity.x, 0.001f);
        }

        private void SetConfig(string field, float value)
        {
            var so = new UnityEditor.SerializedObject(_config);
            so.FindProperty(field).floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private float Run(Vector2 input, bool isBrakeHeld, float seconds)
        {
            var distance = 0f;
            for (var t = 0f; t < seconds; t += Dt)
            {
                _model.Step(input, isBrakeHeld, Dt);
                distance += _model.Speed * Dt;
            }
            return distance;
        }
    }
}

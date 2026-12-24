using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Player;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Player
{
    public sealed class LocalFlyerHitTests
    {
        private const float Close = 0.001f;

        private static readonly FlyerHit s_debris = new()
        {
            SourceId = "h", IsHazard = true, OxygenDamage = 8f, PushVelocity = new Vector2(4f, 0f), InterruptsInteraction = true
        };

        private static readonly FlyerHit s_cable = new()
        {
            SourceId = "h", IsHazard = true, OxygenDamage = 12f, StunSeconds = 0.5f, InterruptsInteraction = true
        };

        private static readonly FlyerHit s_heavy = new()
        {
            SourceId = "k", OxygenDamage = 10f, PushVelocity = new Vector2(6f, 0f), PushSeconds = 0.2f,
            StunSeconds = 0.35f, InvulnerableSeconds = 1f, InterruptsInteraction = true
        };

        private static readonly FlyerHit s_light = new()
        {
            SourceId = "k", OxygenDamage = 5f, PushVelocity = new Vector2(2f, 0f), PushSeconds = 0.15f,
            StunSeconds = 0.25f, InvulnerableSeconds = 0.8f
        };

        private PlayerRig _rig;
        private List<FlyerHit> _landed;

        [SetUp]
        public void SetUp()
        {
            EventBusRegistry.ClearAll();
            _rig = new PlayerRig();
            _landed = new List<FlyerHit>();
            EventBus<PlayerHitEvent>.Subscribe(e => _landed.Add(e.Hit));
        }

        [TearDown]
        public void TearDown()
        {
            EventBusRegistry.ClearAll();
        }

        [Test]
        public void TakeHit_Debris_CostsOxygenAndThrowsOnce()
        {
            var flyer = _rig.Launch();
            _rig.Run(1);

            Assert.That(flyer.TakeHit(s_debris), Is.True);
            _rig.Run(1);

            Assert.That(flyer.Oxygen, Is.EqualTo(321.96f).Within(Close));
            Assert.That(flyer.Velocity.x, Is.EqualTo(4f).Within(Close));
            _rig.Run(40);
            Assert.That(flyer.Position.x, Is.EqualTo(0.66667f).Within(Close));
            Assert.That(_landed, Has.Count.EqualTo(1));
        }

        [Test]
        public void TakeHit_HeavyBlow_LocksControlAndPushesForItsDuration()
        {
            var flyer = _rig.Launch();
            var up = new PlayerCommand { Move = Vector2.up };
            _rig.Run(1);

            flyer.TakeHit(s_heavy);
            _rig.Run(1, up);
            Assert.That(flyer.State, Is.EqualTo(FlyerState.Stunned));
            Assert.That(flyer.CanInteract, Is.True, "losing control is not a stun");
            _rig.Run(60, up);

            Assert.That(flyer.Position.x, Is.EqualTo(2.7f).Within(Close));
            Assert.That(flyer.Position.y, Is.EqualTo(4.049f).Within(Close));
        }

        [Test]
        public void TakeHit_WithSuit_CostsLessOxygen()
        {
            _rig.Stats.DamageMultiplier = 0.9f;
            var flyer = _rig.Launch();

            flyer.TakeHit(s_heavy);
            _rig.Run(1);

            Assert.That(flyer.Oxygen, Is.EqualTo(330f - 9f - 0.02f).Within(Close));
            Assert.That(_landed[0].OxygenDamage, Is.EqualTo(9f).Within(Close));
        }

        [Test]
        public void TakeHit_SecondCreatureHitWithinProtection_OnlyShoves()
        {
            var flyer = _rig.Launch();
            flyer.TakeHit(s_light);
            _rig.Run(1);
            var oxygen = flyer.Oxygen;

            flyer.TakeHit(s_heavy);
            _rig.Run(1);
            Assert.That(flyer.Oxygen, Is.EqualTo(oxygen - 0.02f).Within(Close));
            Assert.That(flyer.Velocity.x, Is.EqualTo(6f).Within(Close));
            _rig.Run(39);
            flyer.TakeHit(s_light);
            _rig.Run(1);

            Assert.That(flyer.Oxygen, Is.EqualTo(oxygen - 0.02f * 41 - 5f).Within(Close));
        }

        [Test]
        public void TakeHit_HazardDuringCreatureProtection_StillHurts()
        {
            var flyer = _rig.Launch();
            flyer.TakeHit(s_light);
            _rig.Run(1);
            var oxygen = flyer.Oxygen;

            flyer.TakeHit(s_cable);
            _rig.Run(1);

            Assert.That(flyer.Oxygen, Is.EqualTo(oxygen - 12.02f).Within(Close));
        }

        [Test]
        public void TakeHit_Stun_BlocksInteractionForHalfASecond()
        {
            var flyer = _rig.Launch();
            flyer.TakeHit(s_cable);
            _rig.Run(1);

            Assert.That(flyer.CanInteract, Is.False);
            _rig.Run(24, new PlayerCommand { Move = Vector2.right });
            Assert.That(flyer.CanInteract, Is.False);
            Assert.That(flyer.Position.x, Is.Zero);
            _rig.Run(1);
            Assert.That(flyer.CanInteract, Is.True);
        }

        [Test]
        public void TakeHit_StartOfADash_IsDodged()
        {
            var flyer = _rig.Launch();
            flyer.TakeHit(s_debris);
            _rig.Run(1, new PlayerCommand { DashPressed = true });
            Assert.That(_landed, Is.Empty, "a dash in the same step dodges");

            Assert.That(flyer.TakeHit(s_debris), Is.False);
            _rig.Run(8);
            Assert.That(flyer.IsInvulnerable, Is.True);
            _rig.Run(1);

            Assert.That(flyer.IsDashing, Is.True);
            Assert.That(flyer.TakeHit(s_debris), Is.True, "the end of a dash is not safe");
        }

        [Test]
        public void TakeHit_Kinds_InterruptWhatTheyShould()
        {
            var flyer = _rig.Launch();
            const InteractionInterrupts heavy = InteractionInterrupts.AnyHit | InteractionInterrupts.HeavyHit;

            flyer.TakeHit(s_light);
            _rig.Run(60);
            flyer.TakeHit(s_heavy);
            _rig.Run(1);
            flyer.TakeHit(s_heavy);
            _rig.Run(1);
            flyer.TakeHit(s_debris);
            _rig.Run(1);

            Assert.That(_rig.Interactions.Interrupts, Is.EqualTo(new[] { InteractionInterrupts.AnyHit, heavy, heavy }));
        }

        [Test]
        public void Enter_HitPendingFromTheCrossing_CostsOxygenWithoutPushing()
        {
            var flyer = _rig.Launch();
            flyer.TakeHit(s_debris);

            flyer.Enter(PlayerRig.Space(), new Vector2(5f, 5f), 90f);
            _rig.Run(1);

            Assert.That(flyer.Position, Is.EqualTo(new Vector2(5f, 5f)));
            Assert.That(flyer.Facing.y, Is.EqualTo(1f).Within(Close));
            Assert.That(flyer.Oxygen, Is.EqualTo(321.98f).Within(Close));
        }
    }
}

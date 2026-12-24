using Novent.Gameplay.Cameras;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Cameras
{
    public sealed class CameraShakeTests
    {
        [Test]
        public void Shake_OverTime_FadesToNothing()
        {
            var shake = new CameraShake();
            shake.Shake(1f, 0.5f);

            shake.Step(0.25f);
            Assert.That(shake.ScreenOffset.magnitude, Is.InRange(0.0001f, 0.5f * Mathf.Sqrt(2f)));
            shake.Step(0.25f);
            Assert.That(shake.ScreenOffset, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void Shake_WeakerWhileStrongRuns_IsIgnored()
        {
            var shake = new CameraShake();
            shake.Shake(1f, 1f);
            shake.Shake(0.1f, 5f);

            shake.Step(1f);

            Assert.That(shake.ScreenOffset, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void Kick_HalfWay_IsHalfBack()
        {
            var shake = new CameraShake();
            shake.Kick(new Vector2(0.2f, 0f), 0.2f);
            Assert.That(shake.PlaneOffset.x, Is.EqualTo(0.2f).Within(0.0001f));

            shake.Step(0.1f);

            Assert.That(shake.PlaneOffset.x, Is.EqualTo(0.1f).Within(0.0001f));
        }

        [Test]
        public void ShakeAndKick_WithoutTime_DoNothing()
        {
            var shake = new CameraShake();
            shake.Shake(1f, 0f);
            shake.Kick(Vector2.one, 0f);

            Assert.That(shake.ScreenOffset + shake.PlaneOffset, Is.EqualTo(Vector2.zero));
        }
    }
}

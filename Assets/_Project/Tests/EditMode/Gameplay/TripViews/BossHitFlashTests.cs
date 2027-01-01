using Novent.Gameplay.TripViews;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.TripViews
{
    public sealed class BossHitFlashTests
    {
        [TestCase(0f, 0.85f)]
        [TestCase(0.06f, 0.85f)]
        [TestCase(0.11f, 0.425f)]
        [TestCase(0.16f, 0f)]
        public void WhiteAt_AfterDamage_MatchesWeb(float time, float expected)
        {
            var flash = new BossHitFlash();
            flash.Hit(0f);

            Assert.That(flash.WhiteAt(time, false), Is.EqualTo(expected).Within(0.0001f));
            Assert.That(flash.WhiteAt(time, true), Is.EqualTo(expected * 0.5f).Within(0.0001f));
        }

        [Test]
        public void Hit_InsideWebCooldown_DoesNotRestartOrFlashOtherParts()
        {
            var anchor = new BossHitFlash();
            var core = new BossHitFlash();
            anchor.Hit(0f);
            anchor.Hit(0.33f);
            Assert.That(anchor.WhiteAt(0.33f, false), Is.Zero);
            Assert.That(core.WhiteAt(0.33f, false), Is.Zero);

            anchor.Hit(0.34f);
            Assert.That(anchor.WhiteAt(0.34f, false), Is.EqualTo(0.85f));
        }
    }
}

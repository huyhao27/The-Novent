using System;
using Novent.Gameplay.Audio;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Audio
{
    public class LimiterTests
    {
        private const int Rate = 48000;

        [Test]
        public void Process_Quiet_OnlyGetsLouder()
        {
            Assert.That(PeakAfter(0.01f), Is.EqualTo(0.01f * 3.18f).Within(0.0005f));
        }

        [Test]
        public void Process_Loud_IsHeldBelowFullScale()
        {
            Assert.That(PeakAfter(1f), Is.InRange(0.5f, 0.999f));
        }

        // The second half, when the attack is over.
        private static float PeakAfter(float level)
        {
            var samples = new float[Rate * 2];
            for (var i = 0; i < Rate; i++)
            {
                samples[i * 2] = samples[i * 2 + 1] = level * (float)Math.Sin(i * 0.1);
            }

            new Limiter(Rate).Process(samples, 2);

            var peak = 0f;
            for (var i = Rate; i < samples.Length; i++)
            {
                peak = Math.Max(peak, Math.Abs(samples[i]));
            }
            return peak;
        }
    }
}

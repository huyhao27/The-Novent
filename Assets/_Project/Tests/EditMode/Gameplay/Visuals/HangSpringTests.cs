using Novent.Gameplay.Visuals;
using NUnit.Framework;

namespace Novent.Tests.EditMode.Gameplay.Visuals
{
    public sealed class HangSpringTests
    {
        // Degrees after frames 5, 10, 20 ... 60 of one push, as web 164 lacTreo gives them at 60 frames a second.
        [TestCase(2.6f, 0.3f, 26f, 5.98f, new[] { 13.1208f, 4.1742f, -3.1383f, 1.6f, -0.632f, 0.1841f, -0.0234f })]
        [TestCase(2.9f, 0.25f, 8f, 6f, new[] { 3.4331f, -3.4195f, 1.3697f, -0.5261f, 0.1904f, -0.0627f, 0.0171f })]
        public void Step_OnePush_SwingsAsTheWebDoes(float rate, float damping, float most, float push, float[] degrees)
        {
            var spring = new HangSpring();
            spring.Kick(push, 0f);

            var sample = 0;
            for (var frame = 1; frame <= 60; frame++)
            {
                var swing = spring.Step(rate, damping, most, 1f / 60f);
                if (frame == 5 || frame % 10 == 0)
                {
                    Assert.That(swing.x, Is.EqualTo(degrees[sample++]).Within(0.01f), $"frame {frame}");
                }
            }
        }
    }
}

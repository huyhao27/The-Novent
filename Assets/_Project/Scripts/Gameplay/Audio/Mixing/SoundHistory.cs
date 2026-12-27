using System;

namespace Novent.Gameplay.Audio
{
    /// <summary>When one sound was asked for and played, to thin out repeats.</summary>
    internal sealed class SoundHistory
    {
        private readonly double[] _requests;
        private readonly double[] _variantTimes;
        private int _next;

        public SoundHistory(int variants, int crowd)
        {
            _requests = new double[Math.Max(1, crowd)];
            _variantTimes = new double[variants + 1];
            Array.Fill(_requests, double.NegativeInfinity);
            Array.Fill(_variantTimes, double.NegativeInfinity);
        }

        public double PlayedAt { get; private set; } = double.NegativeInfinity;

        /// <summary>When another sound last took this one's place.</summary>
        public double ReplacedAt { get; set; } = double.NegativeInfinity;

        /// <summary>The last one picked at random.</summary>
        public int LastRandom { get; private set; } = SoundMixer.AnyVariant;

        /// <summary>Notes a request; true when the sound was already asked for that many times in the last second.</summary>
        public bool IsCrowded(double now)
        {
            var isCrowded = now - _requests[_next] < 1.0;
            _requests[_next] = now;
            _next = (_next + 1) % _requests.Length;
            return isCrowded;
        }

        /// <param name="asked">What was asked for: a variant or AnyVariant.</param>
        public bool WasPlayedWithin(int asked, double now, double seconds)
        {
            return now - _variantTimes[asked + 1] < seconds;
        }

        public void MarkPlayed(int asked, int variant, double now)
        {
            PlayedAt = now;
            _variantTimes[asked + 1] = now;
            if (asked == SoundMixer.AnyVariant)
            {
                LastRandom = variant;
            }
        }
    }
}

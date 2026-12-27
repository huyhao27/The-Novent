using System;

namespace Novent.Gameplay.Audio
{
    /// <summary>
    /// Makes the whole mix louder and holds its peaks down, so quiet ambience is audible and ten sounds at once
    /// do not crackle. Runs on the audio thread: no engine calls, no allocation.
    /// </summary>
    public sealed class Limiter
    {
        // The mix was balanced against these: +10 dB, then 12:1 from -6 dB with a 4 dB knee.
        private const double GainDb = 10.06;
        private const double ThresholdDb = -6.0;
        private const double KneeDb = 4.0;
        private const double Slope = 1.0 - 1.0 / 12.0;
        private const double AttackSeconds = 0.002;
        private const double ReleaseSeconds = 0.12;

        // The part of the gain that comes after the compression.
        private const double MakeupDb = 2.56;

        private readonly double _attack;
        private readonly double _release;
        private readonly float _pre = (float)ToLinear(GainDb - MakeupDb);
        private readonly float _makeup = (float)ToLinear(MakeupDb);
        private readonly double _start = ToLinear(ThresholdDb);
        private double _reductionDb;

        public Limiter(int sampleRate)
        {
            _attack = 1.0 - Math.Exp(-1.0 / (AttackSeconds * sampleRate));
            _release = 1.0 - Math.Exp(-1.0 / (ReleaseSeconds * sampleRate));
        }

        /// <param name="samples">Interleaved, changed in place.</param>
        public void Process(float[] samples, int channels)
        {
            for (var frame = 0; frame + channels <= samples.Length; frame += channels)
            {
                var peak = 0f;
                for (var i = 0; i < channels; i++)
                {
                    samples[frame + i] *= _pre;
                    peak = Math.Max(peak, Math.Abs(samples[frame + i]));
                }
                var wanted = peak > _start ? ReductionDb(20.0 * Math.Log10(peak)) : 0.0;
                _reductionDb += (wanted - _reductionDb) * (wanted > _reductionDb ? _attack : _release);
                var gain = _makeup * (_reductionDb > 0.001 ? (float)ToLinear(-_reductionDb) : 1f);
                for (var i = 0; i < channels; i++)
                {
                    samples[frame + i] = Math.Clamp(samples[frame + i] * gain, -1f, 1f);
                }
            }
        }

        // The knee starts at the threshold and bends into the ratio.
        private static double ReductionDb(double levelDb)
        {
            var over = levelDb - ThresholdDb;
            return over <= 0.0 ? 0.0
                : over < KneeDb ? Slope * over * over / (2.0 * KneeDb)
                : Slope * (over - KneeDb / 2.0);
        }

        private static double ToLinear(double db)
        {
            return Math.Pow(10.0, db / 20.0);
        }
    }
}

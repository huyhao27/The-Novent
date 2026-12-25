using UnityEngine;

namespace Novent.Gameplay.Shared.Looks
{
    /// <summary>Brightness of a lamp at a moment, from its kind and its own seed alone.</summary>
    public static class FlickerMath
    {
        public const int NoBurst = -1;

        private const int PeriodSalt = 1;
        private const int PhaseSalt = 2;
        private const int StartSalt = 3;
        private const int CountSalt = 4;
        private const int WobbleSalt = 5;
        private const int StepSalt = 6;
        private const int DropSalt = 16;
        private const float PulseRise = 0.15f;
        // A burst starts somewhere in this first share of its period.
        private const float BurstStart = 0.35f;
        private const float DropSeconds = 0.06f;
        private const float DropSpread = 0.08f;
        private const float OutShare = 0.35f;
        private const float MainFloor = 0.35f;
        private const float ScreenNoise = 0.05f;
        private const float ScreenNoiseRate = 10f;
        private static readonly float[] s_screenSteps = { 1f, 0f, 0.5f, 1f };

        /// <summary>The level while flicker is reduced: a dying lamp stays weak, all others stay on.</summary>
        public static float Steady(LightFlickerDef flicker)
        {
            return flicker.Kind == LightFlickerKind.Dying ? (flicker.LevelMin + flicker.LevelMax) / 2f : 1f;
        }

        /// <param name="seed">Of the lamp, see LightSourceDef.Seed.</param>
        /// <param name="isMain">The lamp a place is lit by never goes out fully.</param>
        /// <param name="burst">Number of the burst whose first drop is on now, else NoBurst; sparks fly then.</param>
        public static float Level(LightFlickerDef flicker, int seed, bool isMain, float time, out int burst)
        {
            burst = NoBurst;
            var period = Mathf.Lerp(flicker.PeriodMin, flicker.PeriodMax, StableHash.Share(seed, 0, PeriodSalt));
            var phase = StableHash.Share(seed, 0, PhaseSalt);
            switch (flicker.Kind)
            {
                case LightFlickerKind.Breathe:
                    return Mathf.Lerp(flicker.LevelMin, flicker.LevelMax,
                        0.5f + 0.5f * Mathf.Cos((time / period + phase) * Mathf.PI * 2f));
                case LightFlickerKind.Dying:
                    return Mathf.Lerp(flicker.LevelMin, flicker.LevelMax, Wander(seed, time / period + phase));
                case LightFlickerKind.Pulse:
                    return Pulse(flicker, time, phase);
                case LightFlickerKind.Screen:
                    return Screen(flicker, seed, time, time / period + phase);
                case LightFlickerKind.Flicker:
                    return Burst(flicker, seed, isMain, time + phase * period, period, out burst);
                default:
                    return 1f;
            }
        }

        private static float Pulse(LightFlickerDef flicker, float time, float phase)
        {
            var length = flicker.OnSeconds + flicker.FadeSeconds;
            var now = Mathf.Repeat(time + phase * length, length);
            var share = now < flicker.OnSeconds
                ? Mathf.Min(1f, now / PulseRise)
                : Mathf.Pow(1f - (now - flicker.OnSeconds) / flicker.FadeSeconds, 2f);
            return Mathf.Lerp(flicker.LevelMin, 1f, share);
        }

        private static float Screen(LightFlickerDef flicker, int seed, float time, float beat)
        {
            var step = s_screenSteps[(int)(StableHash.Share(seed, Mathf.FloorToInt(beat), StepSalt) * s_screenSteps.Length)];
            var noise = StableHash.Share(seed, Mathf.FloorToInt(time * ScreenNoiseRate), WobbleSalt);
            return Mathf.Lerp(flicker.LevelMin, flicker.LevelMax, step) * (1f - ScreenNoise * noise);
        }

        private static float Burst(LightFlickerDef flicker, int seed, bool isMain, float time, float period, out int burst)
        {
            burst = NoBurst;
            var beat = Mathf.FloorToInt(time / period);
            var now = time - beat * period - StableHash.Share(seed, beat, StartSalt) * period * BurstStart;
            var drops = Mathf.FloorToInt(Mathf.Lerp(flicker.BurstMin, flicker.BurstMax + 0.999f, StableHash.Share(seed, beat, CountSalt)));
            var drop = Mathf.FloorToInt(now / flicker.BurstGap);
            if (now < 0f || drop >= drops ||
                now - drop * flicker.BurstGap >= DropSeconds + DropSpread * StableHash.Share(seed, beat, DropSalt + drop * 3))
            {
                return 1f;
            }

            if (drop == 0)
            {
                burst = beat;
            }

            var level = StableHash.Share(seed, beat, DropSalt + drop * 3 + 1) < OutShare
                ? 0f
                : Mathf.Lerp(flicker.LevelMin, flicker.LevelMax, StableHash.Share(seed, beat, DropSalt + drop * 3 + 2));
            return isMain ? Mathf.Max(MainFloor, level) : level;
        }

        // Smooth way between one random number per beat.
        private static float Wander(int seed, float beat)
        {
            var from = Mathf.FloorToInt(beat);
            return Mathf.SmoothStep(
                StableHash.Share(seed, from, WobbleSalt), StableHash.Share(seed, from + 1, WobbleSalt), beat - from);
        }
    }
}

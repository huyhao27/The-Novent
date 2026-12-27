using UnityEngine;

namespace Novent.Gameplay.Shared.Looks
{
    /// <summary>Brightness of a lamp at a moment, from its kind and its own seed alone.</summary>
    public static class FlickerMath
    {
        public const int NoBurst = -1;
        public const int NoChange = -1;

        private const int PeriodSalt = 1;
        private const int PhaseSalt = 2;
        private const int StartSalt = 3;
        private const int CountSalt = 4;
        private const int WobbleSalt = 5;
        private const int StepSalt = 6;
        private const int NightSalt = 7;
        private const int DropSalt = 16;
        private const float PulseRise = 0.15f;
        // A burst starts somewhere in this first share of its period.
        private const float BurstStart = 0.35f;
        private const float DropSeconds = 0.06f;
        private const float DropSpread = 0.08f;
        private const float OutShare = 0.35f;
        private const float MainFloor = 0.35f;
        private const float JitterRate = 10f;
        // A screen this wide lights half a room: it sways instead of trembling.
        private const float WideScreen = 2.6f;
        private const float WideJitterRate = 2f;
        private static readonly float[] s_screenSteps = { 1f, 0f, 0.5f, 1f };

        /// <summary>The level while flicker is reduced: a dying lamp stays weak, a flash never comes, all others stay on.</summary>
        public static float Steady(LightFlickerDef flicker)
        {
            return flicker.IsFlash ? 0f
                : flicker.Kind == LightFlickerKind.Dying ? (flicker.LevelMin + flicker.LevelMax) / 2f
                : 1f;
        }

        /// <param name="seed">Of the lamp, see LightSourceDef.Seed.</param>
        /// <param name="isMain">The lamp a place is lit by never goes out fully.</param>
        /// <param name="burst">Number of the burst whose first drop is on now, else NoBurst; sparks fly then.</param>
        public static float Level(LightFlickerDef flicker, int seed, bool isMain, float time, out int burst)
        {
            var state = At(flicker, seed, isMain, 0f, 1f, time);
            burst = BurstOf(flicker, state);
            return state.Level;
        }

        /// <summary>Number of the burst that begins with this state, else NoBurst.</summary>
        public static int BurstOf(LightFlickerDef flicker, in FlickerState state)
        {
            var hasBursts = flicker.IsFlash || flicker.Kind == LightFlickerKind.Flicker;
            return hasBursts && state.Step == 0 ? state.Beat : NoBurst;
        }

        /// <param name="radius">Reach of the lamp, u.</param>
        /// <param name="night">0 by day, 1 at full night.</param>
        public static FlickerState At(LightFlickerDef flicker, int seed, bool isMain, float radius, float night, float time)
        {
            var period = Mathf.Lerp(flicker.PeriodMin, flicker.PeriodMax, StableHash.Share(seed, 0, PeriodSalt));
            var phase = StableHash.Share(seed, 0, PhaseSalt);
            switch (flicker.Kind)
            {
                case LightFlickerKind.Breathe:
                    return new FlickerState(Mathf.Lerp(flicker.LevelMin, flicker.LevelMax,
                        0.5f + 0.5f * Mathf.Cos((time / period + phase) * Mathf.PI * 2f)));
                case LightFlickerKind.Dying:
                    return new FlickerState(Mathf.Lerp(flicker.LevelMin, flicker.LevelMax, Wander(seed, time / period + phase)));
                case LightFlickerKind.Pulse:
                    return Pulse(flicker, time, phase);
                case LightFlickerKind.Screen:
                    return Screen(flicker, seed, radius, time, time / period + phase);
                case LightFlickerKind.Flicker:
                    return Burst(flicker, seed, isMain, time + phase * period, period);
                case LightFlickerKind.Flash:
                    return Flash(flicker, seed, 1f, time + phase * period, period);
                case LightFlickerKind.FarFlash:
                    return Flash(flicker, seed, night, time + phase * period / 2f, period / 2f);
                default:
                    return new FlickerState(1f);
            }
        }

        private static FlickerState Pulse(LightFlickerDef flicker, float time, float phase)
        {
            var length = flicker.OnSeconds + flicker.FadeSeconds;
            var beat = Mathf.FloorToInt(time / length + phase);
            var now = Mathf.Repeat(time + phase * length, length);
            var share = now < flicker.OnSeconds
                ? Mathf.Min(1f, now / PulseRise)
                : Mathf.Pow(1f - (now - flicker.OnSeconds) / flicker.FadeSeconds, 2f);
            return new FlickerState(Mathf.Lerp(flicker.LevelMin, 1f, share), flicker.LevelMin, beat, 0);
        }

        private static FlickerState Screen(LightFlickerDef flicker, int seed, float radius, float time, float period)
        {
            var beat = Mathf.FloorToInt(period);
            var step = s_screenSteps[Mathf.Min(
                (int)(StableHash.Share(seed, beat, StepSalt) * s_screenSteps.Length), s_screenSteps.Length - 1)];
            var noise = radius > WideScreen
                ? Wander(seed, time * WideJitterRate)
                : StableHash.Share(seed, Mathf.FloorToInt(time * JitterRate), WobbleSalt);
            var tremble = 1f - flicker.Jitter * noise;
            return new FlickerState(Mathf.Lerp(flicker.LevelMin, flicker.LevelMax, step) * tremble,
                flicker.LevelMax * tremble, beat, step < 1f ? 0 : NoChange);
        }

        private static FlickerState Burst(LightFlickerDef flicker, int seed, bool isMain, float time, float period)
        {
            var beat = Mathf.FloorToInt(time / period);
            var now = time - beat * period - StableHash.Share(seed, beat, StartSalt) * period * BurstStart;
            var drop = Mathf.FloorToInt(now / flicker.BurstGap);
            if (now < 0f || drop >= CountOf(flicker, seed, beat) ||
                now - drop * flicker.BurstGap >= DropSeconds + DropSpread * StableHash.Share(seed, beat, DropSalt + drop * 3))
            {
                return new FlickerState(1f);
            }

            var level = StableHash.Share(seed, beat, DropSalt + drop * 3 + 1) < OutShare
                ? 0f
                : Mathf.Lerp(flicker.LevelMin, flicker.LevelMax, StableHash.Share(seed, beat, DropSalt + drop * 3 + 2));
            return new FlickerState(isMain ? Mathf.Max(MainFloor, level) : level, 1f, beat, drop);
        }

        /// <param name="oddShare">Share of every second period that has a burst.</param>
        private static FlickerState Flash(LightFlickerDef flicker, int seed, float oddShare, float time, float period)
        {
            var beat = Mathf.FloorToInt(time / period);
            var now = time - beat * period - StableHash.Share(seed, beat, StartSalt) * period * BurstStart;
            if (now < 0f || (beat % 2 != 0 && StableHash.Share(seed, beat, NightSalt) >= oddShare))
            {
                return new FlickerState(0f);
            }

            var flash = Mathf.Min(CountOf(flicker, seed, beat) - 1, Mathf.FloorToInt(now / flicker.BurstGap));
            var left = Mathf.Clamp01(1f - (now - flash * flicker.BurstGap - flicker.OnSeconds) / flicker.FadeSeconds);
            var level = left * left;
            if (flash > 0)
            {
                level *= Mathf.Lerp(flicker.LevelMin, flicker.LevelMax, StableHash.Share(seed, beat, DropSalt + flash));
            }

            return level > 0f ? new FlickerState(level, 0f, beat, flash) : new FlickerState(0f);
        }

        private static int CountOf(LightFlickerDef flicker, int seed, int beat)
        {
            return Mathf.FloorToInt(Mathf.Lerp(flicker.BurstMin, flicker.BurstMax + 0.999f, StableHash.Share(seed, beat, CountSalt)));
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

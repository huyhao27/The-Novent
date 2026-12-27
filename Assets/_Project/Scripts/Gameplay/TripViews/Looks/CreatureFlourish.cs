using System;
using Novent.Gameplay.Shared.Creatures;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>The curves behind the living bodies: every method adds its share to a posture.</summary>
    public static class CreatureFlourish
    {
        private const string AreaAttack = "Area";
        private const string ConeAttack = "Cone";

        public static SwimStyle StyleOf(SwimStyle[] styles, string speciesId)
        {
            for (var i = 0; i < styles.Length; i++)
            {
                if (string.Equals(styles[i].SpeciesId, speciesId, StringComparison.Ordinal))
                {
                    return styles[i];
                }
            }

            return default;
        }

        /// <param name="beat">Seconds of the animal's own swimming clock.</param>
        /// <param name="wingSquash">Share of the width lost at the end of a wing beat.</param>
        public static void Swim(ref Posture posture, in SwimStyle style, float beat, float wingSquash)
        {
            if (style.FlapRate > 0f)
            {
                posture.Stretch.x *= 1f - wingSquash * Mathf.Abs(Mathf.Sin(style.FlapRate * beat));
            }

            if (style.SwellRate > 0f)
            {
                posture.Stretch.y *= 1f + style.Swell * Mathf.Sin(style.SwellRate * beat);
            }

            if (style.StrokeRate > 0f && style.StrokeShare > 0f)
            {
                var stroke = Mathf.Repeat(style.StrokeRate * beat, 1f);
                var pull = stroke < style.StrokeShare ? Mathf.Sin(stroke / style.StrokeShare * Mathf.PI) : 0f;
                posture.Tilt += style.StrokeTilt * pull;
                posture.Stretch.x *= 1f - style.StrokeSquash * pull;
            }
        }

        /// <summary>Height, phase and turns of the wave through a body; zero = stiff.</summary>
        public static Vector3 Wave(string speciesId, float beat, FlourishSettings settings)
        {
            return string.Equals(speciesId, settings.WaveSpeciesId, StringComparison.Ordinal)
                ? new Vector3(settings.WaveHeight, Mathf.Repeat(settings.WaveRate * beat, Mathf.PI * 2f), settings.WaveTurns)
                : Vector3.zero;
        }

        public static void Recoil(ref Posture posture, float sinceHit, float time, FlourishSettings settings)
        {
            if (sinceHit < 0f || sinceHit >= settings.RecoilSeconds)
            {
                return;
            }

            var left = 1f - sinceHit / settings.RecoilSeconds;
            posture.Stretch *= Vector2.one + settings.RecoilStretch * left;
            posture.Shift.x += Mathf.Sin(settings.RecoilShakeRate * time) * settings.RecoilShake * left;
        }

        /// <param name="toHolder">Direction on screen to the player whose beam holds the animal.</param>
        public static void Struggle(ref Posture posture, Vector2 toHolder, float time, FlourishSettings settings)
        {
            var tug = settings.HeldPull + settings.HeldTug * Mathf.Max(0f, Mathf.Sin(settings.HeldTugRate * time));
            posture.Shift += toHolder.normalized * tug;
            posture.Stretch.x *= settings.HeldStretch.x + tug;
            posture.Stretch.y *= settings.HeldStretch.y;
        }

        /// <summary>A new pose starts a little small and fills out.</summary>
        public static float Pop(float sincePose, FlourishSettings settings)
        {
            return Mathf.Lerp(settings.PopScale, 1f, sincePose / settings.PopSeconds);
        }

        /// <summary>-1 to 1: how hard the animal turns, counter-clockwise positive.</summary>
        public static float Bank(float bank, Vector2 from, Vector2 to, float deltaTime, FlourishSettings settings)
        {
            if (deltaTime <= 0f)
            {
                return bank;
            }

            var turn = Mathf.Clamp(Vector2.SignedAngle(from, to) / deltaTime / settings.FullTurnRate, -1f, 1f);
            return Mathf.Lerp(bank, turn, deltaTime * settings.BankFollow);
        }

        public static float Pace(float hp, float maxHp, float weakPace)
        {
            return maxHp > 0f ? Mathf.Lerp(weakPace, 1f, hp / maxHp) : 1f;
        }

        public static bool IsWide(in AttackView attack, float wideConeLength)
        {
            return attack.Type == AreaAttack || (attack.Type == ConeAttack && Mathf.Max(attack.Length, attack.Radius) > wideConeLength);
        }

        /// <summary>Scrapmaw breathes, and is larger for a moment when it tears itself loose.</summary>
        public static Vector2 BossStretch(float time, float sinceLoose, FlourishSettings settings)
        {
            var swell = 1f + settings.BurstSwell * Mathf.Clamp01(1f - sinceLoose / settings.BurstSeconds);
            return new Vector2(swell, swell * (1f + settings.Breath * Mathf.Sin(settings.BreathRate * time)));
        }
    }
}

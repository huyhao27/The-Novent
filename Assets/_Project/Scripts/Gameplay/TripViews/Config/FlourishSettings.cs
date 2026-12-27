using System;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>How bodies bend, squash and shake. Only the pictures: hit sizes and places stay as the rules have them.</summary>
    [Serializable]
    public sealed class FlourishSettings
    {
        public SwimStyle[] Swimmers =
        {
            new SwimStyle { SpeciesId = "DL-G01", FlapRate = 7f },
            new SwimStyle { SpeciesId = "DL-G02", SwellRate = 4.4f, Swell = 0.07f },
            new SwimStyle { SpeciesId = "DL-G04", StrokeRate = 1.6f, StrokeShare = 0.18f, StrokeTilt = 9.2f, StrokeSquash = 0.1f }
        };

        [Tooltip("Fleeing and attacking animals beat this much faster.")]
        [Min(0f)] public float HurryRate = 1.7f;
        [Tooltip("An animal close to death moves at this share of its pace.")]
        [Range(0f, 1f)] public float WeakPace = 0.5f;
        [Tooltip("Degrees a second at which an animal leans fully into a turn.")]
        [Min(1f)] public float FullTurnRate = 120f;
        [Min(0f)] public float BankFollow = 8f;

        [Header("Change of pose")]
        [Min(0.01f)] public float PopSeconds = 0.1f;
        [Range(0f, 1f)] public float PopScale = 0.85f;

        [Header("Warning")]
        public float WarnShake = 0.03f;
        public float WarnShakeRate = 55f;
        public float CueRingWidth = 0.037f;
        [Tooltip("A cone reaching further than this counts as a wide attack, u.")]
        public float WideConeLength = 3f;
        public Color NarrowCue = new Color32(255, 176, 32, 255);
        public Color WideCue = new Color32(255, 59, 48, 255);

        [Header("Bending body")]
        [Tooltip("The animal that swims by bending like a ribbon.")]
        public string WaveSpeciesId = "DL-G05";
        [Tooltip("u on screen.")]
        public float WaveHeight = 0.05f;
        [Tooltip("Radians a second, and radians over the length of the body.")]
        public float WaveRate = 5f;
        public float WaveTurns = 6f;

        [Header("Hit")]
        [Tooltip("White over the body and white round it, fading over HitFlashSeconds; parts of the boss use HitLightSeconds.")]
        [Range(0f, 1f)] public float HitWhite = 0.5f;
        [Range(0f, 1f)] public float HitRim = 0.7f;
        [Min(0.01f)] public float RecoilSeconds = 0.2f;
        public Vector2 RecoilStretch = new Vector2(-0.18f, 0.12f);
        public float RecoilShake = 0.05f;
        public float RecoilShakeRate = 90f;

        [Header("Held by the beam")]
        public Vector2 HeldStretch = new Vector2(1.08f, 0.94f);
        [Tooltip("Steady pull towards the player and what each tug adds, u.")]
        public float HeldPull = 0.05f;
        public float HeldTug = 0.03f;
        public float HeldTugRate = 17f;

        [Header("Shade")]
        [Tooltip("No two animals of a kind are equally dark: up to this share of the shade colour.")]
        [Range(0f, 1f)] public float ShadeSpread = 0.16f;
        public Color Shade = new Color32(18, 18, 54, 255);

        [Header("Scrapmaw")]
        public float BreathRate = 2f;
        public float Breath = 0.012f;
        [Tooltip("Torn loose it is this much larger and shrinks back.")]
        public float BurstSwell = 0.286f;
        [Min(0.01f)] public float BurstSeconds = 0.5f;
        public float HitLightRadius = 0.83f;
        public float HitLightHeight = 0.8f;
        [Min(0.01f)] public float HitLightSeconds = 0.1f;
        [Range(0f, 1f)] public float HitLightAlpha = 0.25f;
    }
}

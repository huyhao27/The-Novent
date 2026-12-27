using System;
using UnityEngine;

namespace Novent.Gameplay.Audio
{
    /// <summary>When the music plays, rests and changes.</summary>
    [Serializable]
    public sealed class MusicSettings
    {
        [Header("Station")]
        public float StationLevel = 0.6f;
        [Tooltip("Silence between two rounds of the station song, seconds from–to.")]
        public Vector2 StationRest = new(15f, 30f);
        [Tooltip("The layer of a room is this much louder inside it.")]
        public float WorkshopEmphasis = 1.35f;
        public float CommsEmphasis = 1.5f;
        [Tooltip("Shortest note the phrases line up with, seconds (an eighth at 84 bpm).")]
        public float StationGrid = 60f / 84f / 2f;

        [Header("Outside")]
        public float VoidLevel = 0.35f;
        [Tooltip("Silence after leaving the station, seconds from–to.")]
        public Vector2 LeaveRest = new(5f, 8f);
        [Tooltip("The theme rests this long between rounds, seconds from–to.")]
        public Vector2 ThemeRest = new(40f, 90f);
        [Tooltip("Now and then everything is silent this long, seconds from–to.")]
        public Vector2 Silence = new(20f, 40f);
        [Tooltip("Seconds in another area before the music follows.")]
        public float AreaDelay = 3f;
        [Tooltip("Units from the way in where the home layer starts to be heard.")]
        public float HomeDistance = 60f;
        [Tooltip("Units from the way in where the home layer is full.")]
        public float HomeFullDistance = 10f;
        [Tooltip("Units; a hunting creature closer than this is danger.")]
        public float DangerDistance = 12f;
        [Tooltip("Seconds the danger layer stays afterwards.")]
        public float DangerHold = 8f;
        [Tooltip("The song starts this many seconds before its loop comes round.")]
        public float VoidPickup = 2.5f;
        public float VoidGrid = 0.25f;

        [Header("Low Oxy, outside")]
        [Tooltip("Share of Oxy below which the theme stops.")]
        public float ThemeOxygen = 0.5f;
        [Tooltip("Share of Oxy below which the music sounds muffled.")]
        public float MuffleOxygen = 0.25f;
        [Tooltip("Share of Oxy below which the music almost goes away.")]
        public float FadeOxygen = 0.1f;
        public float FadedLevel = 0.12f;

        [Header("Filter")]
        [Tooltip("Hz. Paused, or going out through the airlock.")]
        public float PauseCutoff = 500f;
        [Tooltip("Hz. Low Oxy.")]
        public float MuffleCutoff = 600f;
        [Tooltip("Hz. High enough to change nothing.")]
        public float OpenCutoff = 20000f;
        public float PauseLevel = 1f / 3f;
        [Tooltip("Level while someone in a dialogue speaks, on top of the general ducking.")]
        public float DialogueLevel = 0.5f;
    }
}

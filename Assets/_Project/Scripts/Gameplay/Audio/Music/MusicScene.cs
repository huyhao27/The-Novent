namespace Novent.Gameplay.Audio
{
    /// <summary>What the music looks at. Filled anew every frame.</summary>
    public struct MusicScene
    {
        public bool IsOn;

        /// <summary>A song of MusicIds, or null for silence.</summary>
        public string Song;
        public bool IsPaused;

        /// <summary>A line of dialogue is on screen.</summary>
        public bool IsInDialogue;

        /// <summary>Outside: depth of the area, or null between areas.</summary>
        public string AreaId;
        public bool IsInDanger;

        /// <summary>Outside: units to the way in, negative when there is none.</summary>
        public float HomeDistance;

        /// <summary>0–1.</summary>
        public float Oxygen;

        /// <summary>Station: the room the player is in, or null.</summary>
        public string RoomId;

        /// <summary>Station: which rooms work; each brings an instrument.</summary>
        public bool HasMooring;
        public bool HasWorkshop;
        public bool HasComms;
        public bool HasPort;
        public bool HasEngine;
    }
}

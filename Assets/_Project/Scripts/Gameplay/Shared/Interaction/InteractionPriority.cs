namespace Novent.Gameplay.Shared.Interaction
{
    /// <summary>GDD order for E: what you are towing first, then ways out, then people, then loot.</summary>
    public static class InteractionPriority
    {
        public const int ReleasePod = 1000;
        public const int Return = 900;
        public const int Portal = 800;
        public const int AttachPod = 700;
        public const int PowerSocket = 650;
        public const int HandCapture = 600;
        public const int Cache = 500;
        public const int Container = 400;
        public const int Loose = 300;
        public const int Drop = 200;

        /// <summary>Something that cannot be used yet: shown only when nothing else is in reach.</summary>
        public const int Locked = 150;
    }
}

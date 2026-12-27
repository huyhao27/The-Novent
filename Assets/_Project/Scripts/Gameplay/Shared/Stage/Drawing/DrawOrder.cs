using UnityEngine.Rendering;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>
    /// What covers what on a stage. The renderer sorts by sorting order before render queue, so people,
    /// animals and things to take are drawn after the light and keep their full brightness, while depth
    /// still hides them behind walls. Up to queue 2500 everything belongs to the opaque pass. Painted
    /// pieces blend, so each gets a sorting order of its own, counted up from the start of its range.
    /// </summary>
    public static class DrawOrder
    {
        /// <summary>First sorting order of paintings of the furthest layer; each nearer one starts DeepRange later.</summary>
        public const int Deep = 1;

        public const int DeepRange = 900;

        /// <summary>Animals passing behind the belt, over the nearest and over the middle layer.</summary>
        public const int NearSwimmers = Deep + 3 * DeepRange;

        public const int FarSwimmers = Deep + 2 * DeepRange - 1;

        /// <summary>First sorting order of wreckage drifting over the nearest layer; up to the fog each piece has its own.</summary>
        public const int Drifting = NearSwimmers + 1;

        /// <summary>First sorting order of painted floors.</summary>
        public const int Floor = 3001;

        /// <summary>First sorting order of painted walls and furniture.</summary>
        public const int Standing = 4001;

        /// <summary>Sorting order of actors; solids, scenery and sky keep 0.</summary>
        public const int Actors = 5101;

        /// <summary>Queue of everything painted that is not in front of all.</summary>
        public const int PaintedQueue = Pictures + 5;

        private const int Pictures = (int)RenderQueue.AlphaTest;

        /// <summary>After solids, before pictures.</summary>
        public static readonly DrawSlot Night = new DrawSlot(0, Pictures - 50);

        /// <summary>Behind everything; pictures of the background are painted over it.</summary>
        public static readonly DrawSlot Sky = new DrawSlot(0, Pictures - 40);

        /// <summary>Haze between the layers and drifting dust: tested against the depth of the pictures.</summary>
        public static readonly DrawSlot Fog = new DrawSlot(3000, Pictures + 10);

        /// <summary>Flashes behind a background layer: later than its haze, hidden by the depth of nearer layers.</summary>
        public static readonly DrawSlot FarFlash = new DrawSlot(3000, Pictures + 11);

        /// <summary>The lit edge such a flash gives to what is in front of it.</summary>
        public static readonly DrawSlot FarRim = new DrawSlot(3000, Pictures + 12);

        /// <summary>On the floor, under what stands on it: shadows, marks.</summary>
        public static readonly DrawSlot Haze = new DrawSlot(4000, Pictures + 10);

        public static readonly DrawSlot LightSheet = new DrawSlot(5000, Pictures + 15);

        /// <summary>Glowing parts of paintings and beams of dust, added after the light.</summary>
        public static readonly DrawSlot Glow = new DrawSlot(5001, Pictures + 17);

        /// <summary>Effects lying under the actors.</summary>
        public static readonly DrawSlot UnderActors = new DrawSlot(5100, Pictures + 20);

        /// <summary>Paintings hanging before everything of the place.</summary>
        public static readonly DrawSlot Front = new DrawSlot(-1, (int)RenderQueue.Transparent);

        public static readonly DrawSlot Top = new DrawSlot(0, (int)RenderQueue.Transparent);
    }
}

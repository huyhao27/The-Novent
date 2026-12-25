using UnityEngine.Rendering;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// What covers what in a trip. The renderer sorts by sorting order before render queue, so people,
    /// animals and things to take are drawn after the light and keep their full brightness, while depth
    /// still hides them behind walls. Up to queue 2500 everything belongs to the opaque pass.
    /// </summary>
    public static class DrawOrder
    {
        /// <summary>Sorting order of actors; solids, scenery and background keep 0.</summary>
        public const int Actors = 2;

        private const int Light = 1;
        private const int Pictures = (int)RenderQueue.AlphaTest;

        /// <summary>After solids, before pictures.</summary>
        public static readonly DrawSlot Night = new DrawSlot(0, Pictures - 50);

        /// <summary>Behind everything; pictures of the background are painted over it.</summary>
        public static readonly DrawSlot Sky = new DrawSlot(0, Pictures - 40);

        /// <summary>Haze between the layers, dust and shadows: tested against the depth of the pictures.</summary>
        public static readonly DrawSlot Haze = new DrawSlot(0, Pictures + 10);

        public static readonly DrawSlot LightSheet = new DrawSlot(Light, Pictures + 15);

        /// <summary>Effects lying under the actors.</summary>
        public static readonly DrawSlot UnderActors = new DrawSlot(Light, Pictures + 20);

        public static readonly DrawSlot Top = new DrawSlot(0, (int)RenderQueue.Transparent);
    }
}

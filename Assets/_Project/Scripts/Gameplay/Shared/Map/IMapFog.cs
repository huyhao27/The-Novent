using System;
using System.Collections.Generic;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>The fog of the map screens. One per world, shared by the whole crew; the host keeps it.</summary>
    public interface IMapFog
    {
        /// <summary>The grid of this scene, made fully covered the first time. Another grid after Restore.</summary>
        FogGrid Of(MapScene scene);

        /// <summary>Name marks of the regions somebody has been in. Always the same set.</summary>
        ISet<string> Areas { get; }

        MapFogSaveData Capture();

        /// <param name="data">Null = all covered: a new world, or a save made before the fog was kept.</param>
        void Restore(MapFogSaveData data);
    }

    /// <summary>Kept with the world, apart from the day record, which a new day throws away.</summary>
    [Serializable]
    public sealed class MapFogSaveData
    {
        public const string Key = "mapFog";

        public List<SavedFog> Scenes = new();

        public List<string> Areas = new();
    }

    /// <summary>One scene's open cells as bits, base64.</summary>
    [Serializable]
    public sealed class SavedFog
    {
        public string SceneId;
        public int X;
        public int Z;
        public int Width;
        public int Height;
        public string Bits;
    }
}

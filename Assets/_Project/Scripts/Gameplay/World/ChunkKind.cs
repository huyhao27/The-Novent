namespace Novent.Gameplay.World
{
    /// <summary>GDD II.3 "Loại mảnh": the chunk's role on the path. Serialized: append only.</summary>
    public enum ChunkKind
    {
        /// <summary>Mining and breathing room; at least 3 open gates.</summary>
        Open = 0,
        /// <summary>Narrow link with hazards; 2 open gates on opposite sides.</summary>
        Corridor = 1,
        /// <summary>Driftlife nest; at least 2 open gates.</summary>
        Nest = 2,
        /// <summary>Large wreck hiding a mining pocket; at least 2 open gates.</summary>
        Wreck = 3,
        /// <summary>Rare goods, high risk, outer half only; at least 1 open gate.</summary>
        Reward = 4
    }
}

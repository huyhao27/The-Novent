using System;
using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.Map
{
    /// <summary>What the crew brought home from today's map. A new day, or another seed, starts it empty.</summary>
    [Serializable]
    public sealed class MapDaySaveData
    {
        public const string Key = "mapDay";

        public uint Seed;

        /// <summary>Ids of emptied nodes and used Oxy caches.</summary>
        public List<string> Taken = new();

        /// <summary>Marks the map screen keeps.</summary>
        public List<string> Seen = new();

        public List<SavedLeftover> Leftovers = new();

        public List<SavedLoss> Losses = new();
    }

    /// <summary>Loot of an emptied node that nobody could carry.</summary>
    [Serializable]
    public sealed class SavedLeftover
    {
        public string NodeId;
        public string ItemId;
        public int Quantity;
        public Vector2 Position;
    }

    /// <summary>Animals gone from a group; the day and night flocks are counted apart.</summary>
    [Serializable]
    public sealed class SavedLoss
    {
        public string SiteId;
        public bool IsNight;
        public int Count;
    }
}

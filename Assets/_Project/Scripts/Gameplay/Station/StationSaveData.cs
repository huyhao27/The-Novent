using System;
using System.Collections.Generic;

namespace Novent.Gameplay.Station
{
    [Serializable]
    public sealed class StationSaveData
    {
        public const string Key = "station";

        public List<string> RepairedRooms = new();
    }
}

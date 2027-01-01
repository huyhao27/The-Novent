using System;
using System.Collections.Generic;

namespace Novent.Gameplay.Station
{
    [Serializable]
    public sealed class StationSnapshot
    {
        public StationSaveData Rooms;
        public List<string> Repairable = new();
    }
}

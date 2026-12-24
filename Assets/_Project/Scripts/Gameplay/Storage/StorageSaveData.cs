using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Storage;

namespace Novent.Gameplay.Storage
{
    [Serializable]
    public sealed class StorageSaveData
    {
        public const string Key = "storage";

        public int Tally;
        public List<ItemAmount> Items = new();
        public List<Specimen> Specimens = new();
    }
}

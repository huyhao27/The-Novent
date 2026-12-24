using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Storage;

namespace Novent.Tests.Gameplay.Chapter
{
    public sealed class FakeCargo : ICargo
    {
        public List<ItemAmount> ItemList { get; } = new();
        public List<Specimen> SpecimenList { get; } = new();
        public int CapacityGrams => 30000;
        public int UsedGrams => ItemList.Count + SpecimenList.Count;
        public IReadOnlyList<ItemAmount> Items => ItemList;
        public IReadOnlyList<Specimen> Specimens => SpecimenList;
        public int Bottles { get; set; }

        public int FitCount(string itemId, int quantity) => quantity;
    }
}

using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;

namespace Novent.Tests.UI.Fakes
{
    internal sealed class FakeStation : IStation, IStorage
    {
        public readonly HashSet<string> Working = new();
        public readonly Dictionary<string, int> Stock = new();

        public int Tally { get; set; }

        public IReadOnlyDictionary<string, int> Items => Stock;

        public List<Specimen> SpecimenList { get; } = new();

        public IReadOnlyList<Specimen> Specimens => SpecimenList;

        public bool IsWorking(string roomId)
        {
            return Working.Contains(roomId);
        }

        public Verdict CheckRepair(string roomId)
        {
            return Verdict.Ok;
        }

        public MaterialPlan PlanRepair(string roomId)
        {
            return null;
        }

        public int Count(string itemId)
        {
            return Stock.TryGetValue(itemId, out var count) ? count : 0;
        }
    }
}

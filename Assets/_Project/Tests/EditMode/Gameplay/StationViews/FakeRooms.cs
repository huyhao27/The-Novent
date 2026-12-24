using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;

namespace Novent.Tests.Gameplay.StationViews
{
    /// <summary>Rooms broken and affordable by choice of the test.</summary>
    internal sealed class FakeRooms : IStation
    {
        public readonly HashSet<string> Broken = new();
        public readonly HashSet<string> Affordable = new();

        public bool IsWorking(string roomId) => !Broken.Contains(roomId);

        public Verdict CheckRepair(string roomId) => Verdict.Ok;

        public MaterialPlan PlanRepair(string roomId)
        {
            var missing = Affordable.Contains(roomId) ? new List<ItemAmount>() : new List<ItemAmount> { new("ING-101", 1) };
            return new MaterialPlan(new List<ItemAmount>(), new List<ItemAmount>(), missing);
        }
    }
}

using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Storage;

namespace Novent.Gameplay.Shared.Gear
{
    /// <summary>What one player carries on a trip, limited by weight in whole grams.</summary>
    public interface ICargo
    {
        int CapacityGrams { get; }

        int UsedGrams { get; }

        IReadOnlyList<ItemAmount> Items { get; }

        IReadOnlyList<Specimen> Specimens { get; }

        /// <summary>Oxy bottles carried; they weigh like any item.</summary>
        int Bottles { get; }

        /// <summary>How many of quantity still fit.</summary>
        int FitCount(string itemId, int quantity);
    }
}

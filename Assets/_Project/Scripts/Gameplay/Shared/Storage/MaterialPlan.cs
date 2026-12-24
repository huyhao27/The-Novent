using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;

namespace Novent.Gameplay.Shared.Storage
{
    /// <summary>What a craft, repair or upgrade takes from storage and what is still missing.</summary>
    public sealed class MaterialPlan
    {
        public MaterialPlan(IReadOnlyList<ItemAmount> taken, IReadOnlyList<ItemAmount> refined, IReadOnlyList<ItemAmount> missing)
        {
            Taken = taken;
            Refined = refined;
            Missing = missing;
        }

        /// <summary>Removed from storage, raw material for refining included.</summary>
        public IReadOnlyList<ItemAmount> Taken { get; }

        /// <summary>Components made on the way.</summary>
        public IReadOnlyList<ItemAmount> Refined { get; }

        public IReadOnlyList<ItemAmount> Missing { get; }

        public bool IsAffordable => Missing.Count == 0;
    }
}

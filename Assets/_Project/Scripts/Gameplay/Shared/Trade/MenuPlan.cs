using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;

namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>What a menu takes from storage: stocked products first, then materials.</summary>
    public sealed class MenuPlan
    {
        public MenuPlan(
            Verdict verdict,
            IReadOnlyList<ItemAmount> fromStock,
            IReadOnlyList<ItemAmount> materials,
            IReadOnlyList<string> specimenIds,
            IReadOnlyList<ItemAmount> missing)
        {
            Verdict = verdict;
            FromStock = fromStock;
            Materials = materials;
            SpecimenIds = specimenIds;
            Missing = missing;
        }

        /// <summary>Whether this menu can be opened (says nothing about CheckOpen).</summary>
        public Verdict Verdict { get; }

        /// <summary>Finished products taken back out of storage; ItemId is the product key.</summary>
        public IReadOnlyList<ItemAmount> FromStock { get; }

        /// <summary>Raw materials loaded into the fabricator and lost if unused.</summary>
        public IReadOnlyList<ItemAmount> Materials { get; }

        public IReadOnlyList<string> SpecimenIds { get; }

        /// <summary>
        /// Shortfall by item id, or by product key for specimen products. In the tutorial the plan is
        /// still Ok: the trader brings what is missing.
        /// </summary>
        public IReadOnlyList<ItemAmount> Missing { get; }
    }
}

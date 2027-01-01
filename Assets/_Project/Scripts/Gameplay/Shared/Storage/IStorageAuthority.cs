using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;

namespace Novent.Gameplay.Shared.Storage
{
    /// <summary>Changes storage. Host only: called from request handlers, never from UI or views.</summary>
    public interface IStorageAuthority : IStorage
    {
        void Add(string itemId, int quantity);

        /// <summary>Takes all items and the Tally cost together, or leaves both unchanged.</summary>
        bool TryTake(IReadOnlyList<ItemAmount> items, int tally = 0);

        /// <summary>Commits all costs and output before publishing any storage change.</summary>
        bool TryExchange(IReadOnlyList<ItemAmount> items, int tally, ItemAmount output = default,
            IReadOnlyList<Specimen> specimens = null, Action commit = null);

        void AddSpecimen(Specimen specimen);

        bool TryTakeSpecimen(string specimenId, out Specimen specimen);

        void AddTally(int amount);

        bool TrySpendTally(int amount);
    }
}

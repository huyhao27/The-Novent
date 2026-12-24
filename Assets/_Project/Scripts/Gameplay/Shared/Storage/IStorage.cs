using System.Collections.Generic;

namespace Novent.Gameplay.Shared.Storage
{
    /// <summary>The crew's storage and Tally. Shared, saved, unlimited. Read by anyone.</summary>
    public interface IStorage
    {
        int Tally { get; }

        /// <summary>Items with at least one unit, by id.</summary>
        IReadOnlyDictionary<string, int> Items { get; }

        IReadOnlyList<Specimen> Specimens { get; }

        int Count(string itemId);
    }
}

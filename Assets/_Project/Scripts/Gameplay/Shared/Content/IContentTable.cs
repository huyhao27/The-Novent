using System.Collections.Generic;

namespace Novent.Gameplay.Shared.Content
{
    /// <summary>Read-only definitions of one kind, by id, in table order.</summary>
    public interface IContentTable<T> where T : class
    {
        IReadOnlyList<T> All { get; }

        /// <summary>Throws naming the table and id when missing: a typo in data must not pass silently.</summary>
        T Get(string id);

        bool TryGet(string id, out T definition);
    }
}

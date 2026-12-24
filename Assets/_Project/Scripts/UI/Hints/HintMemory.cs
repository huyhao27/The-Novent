using System;
using Novent.Core.Save;

namespace Novent.UI.Hints
{
    /// <summary>
    /// Hints this player has learned. Kept with the player's own settings, not with the world: a friend
    /// joining an old world still needs them, and an old hand starting a new one does not.
    /// </summary>
    public sealed class HintMemory
    {
        private const string SectionKey = "ui-hints";

        private readonly SaveService _save;
        private readonly HintMemoryData _data;

        /// <param name="save">Null keeps the memory for this run only.</param>
        public HintMemory(SaveService save)
        {
            _save = save;
            _data = save != null && save.TryGet(SectionKey, out HintMemoryData data) ? data : new HintMemoryData();
            _data.learned ??= new();
        }

        public bool Knows(string hintId)
        {
            return _data.learned.Contains(hintId);
        }

        public void Learn(string hintId)
        {
            if (string.IsNullOrEmpty(hintId) || Knows(hintId))
            {
                return;
            }
            _data.learned.Add(hintId);
            if (_save != null)
            {
                _save.Set(SectionKey, _data);
                _save.Save();
            }
        }
    }
}

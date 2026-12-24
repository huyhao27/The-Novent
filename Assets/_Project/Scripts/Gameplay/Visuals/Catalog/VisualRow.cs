using System;
using Novent.Gameplay.Shared.Visuals;

namespace Novent.Gameplay.Visuals
{
    /// <summary>One line of the catalog asset.</summary>
    [Serializable]
    public sealed class VisualRow
    {
        public string Id;

        /// <summary>In an override, empty means every state of the id.</summary>
        public string State;

        public VisualEntry Entry = new();
    }
}

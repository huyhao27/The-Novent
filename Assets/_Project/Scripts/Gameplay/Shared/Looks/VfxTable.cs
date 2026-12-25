using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Content;

namespace Novent.Gameplay.Shared.Looks
{
    /// <summary>VfxProfile.csv by event. A new effect is a new row.</summary>
    public sealed class VfxTable
    {
        private readonly Dictionary<string, List<VfxDef>> _byEvent = new();
        private readonly List<VfxDef> _all = new();

        public VfxTable(IReadOnlyList<ITableRow> rows)
        {
            for (var i = 0; i < rows.Count; i++)
            {
                var def = new VfxDef(rows[i]);
                _all.Add(def);
                if (!_byEvent.TryGetValue(def.Event, out var layers))
                {
                    _byEvent[def.Event] = layers = new List<VfxDef>();
                }

                layers.Add(def);
            }
        }

        public IReadOnlyList<VfxDef> All => _all;

        public IReadOnlyList<VfxDef> Of(string eventId)
        {
            return _byEvent.TryGetValue(eventId, out var layers) ? layers : (IReadOnlyList<VfxDef>)Array.Empty<VfxDef>();
        }
    }
}

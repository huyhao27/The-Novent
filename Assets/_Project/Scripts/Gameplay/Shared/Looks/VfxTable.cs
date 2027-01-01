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

        private static readonly string[] s_deflect = { "#AEB6DC", "#8A90B4", "#565A80" };

        public VfxTable(IReadOnlyList<ITableRow> rows, bool useWeb164Boss = false, bool useWeb164Station = false)
        {
            for (var i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (useWeb164Station && IsOldStationLayer(row.Id))
                {
                    continue;
                }

                Add(new VfxDef(row, useWeb164Boss && (row.Id == "boss_deflect_ring" || row.Id == "boss_deflect_spark")
                    ? s_deflect : null));
            }

            if (useWeb164Boss)
            {
                AddMissingBossLayers();
            }
        }

        private static bool IsOldStationLayer(string id)
        {
            return id is "machine_steam" or "machine_ring" or "room_wave" or "room_wave_echo" or "room_wall";
        }

        private void Add(VfxDef layer)
        {
            _all.Add(layer);
            if (!_byEvent.TryGetValue(layer.Event, out var layers))
            {
                _byEvent[layer.Event] = layers = new List<VfxDef>();
            }

            layers.Add(layer);
        }

        // Web 164 values while the generated Unity table catches up. Exported rows take precedence.
        private void AddMissingBossLayers()
        {
            AddIfMissing(new VfxDef("boss_trung_trang", "boss:trung", VfxShape.Spark, 7, 0.22f, 8f, 6f, 140f,
                0.55f, 0.55f, 0f, "#FFFFFF"));
            AddIfMissing(new VfxDef("boss_vach_vun", "boss:vach", VfxShape.Plate, 10, 0.8f, 4.5f, 3f, 150f,
                0.26f, 0.1f, 0f, "#D8C8B0", "#A8947C", "#6A5C50"));
            AddIfMissing(new VfxDef("boss_vach_bui", "boss:vach", VfxShape.Puff, 5, 0.6f, 3.2f, 3f, 180f,
                0.18f, 0.55f, 0f, "#D8C8B0", "#A8947C", "#6A5C50"));
            AddIfMissing(new VfxDef("boss_vach_song", "boss:vach", VfxShape.Wave, 1, 0.3f, 0f, 0f, 0f,
                0.3f, 2.2f, 2.5f, "#FFFFFF", "#D8C8B0", "#8E7C68"));
            AddIfMissing(new VfxDef("boss_vach_khung", "boss:vach", VfxShape.Hold, 1, 0.08f, 0f, 0f, 0f,
                1f, 1f, 0f, "#FFFFFF"));
        }

        private void AddIfMissing(VfxDef layer)
        {
            var existing = Of(layer.Event);
            for (var i = 0; i < existing.Count; i++)
            {
                if (existing[i].Id == layer.Id)
                {
                    return;
                }
            }

            Add(layer);
        }

        public IReadOnlyList<VfxDef> All => _all;

        public IReadOnlyList<VfxDef> Of(string eventId)
        {
            return _byEvent.TryGetValue(eventId, out var layers) ? layers : (IReadOnlyList<VfxDef>)Array.Empty<VfxDef>();
        }
    }
}

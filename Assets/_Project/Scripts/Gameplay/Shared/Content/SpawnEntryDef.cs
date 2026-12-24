using System.Collections.Generic;

namespace Novent.Gameplay.Shared.Content
{
    /// <summary>SpawnEntry.csv: what may appear where, by weight.</summary>
    public sealed class SpawnEntryDef
    {
        public SpawnEntryDef(ITableRow row)
        {
            Id = row.Id;
            Scope = row.Text("ChunkType");
            ContentType = row.Text("ContentType");
            ContentId = row.Text("ContentID");
            Weight = row.Float("Weight");
            MinCount = row.Int("MinCount");
            PhaseIds = row.List("AllowedPhaseIDs");
        }

        public string Id { get; }

        /// <summary>A chunk type (OpenArea…), a depth (Near, Mid, Far) or a landmark id.</summary>
        public string Scope { get; }

        /// <summary>ResourceNode or CreatureDefinition.</summary>
        public string ContentType { get; }

        public string ContentId { get; }

        public float Weight { get; }

        public int MinCount { get; }

        /// <summary>Morning, Afternoon, NightExpedition; empty = always.</summary>
        public IReadOnlyList<string> PhaseIds { get; }
    }
}

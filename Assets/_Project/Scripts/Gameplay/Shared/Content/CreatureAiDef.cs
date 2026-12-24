using System.Collections.Generic;

namespace Novent.Gameplay.Shared.Content
{
    /// <summary>AIProfile.csv. Seconds and u; float.PositiveInfinity where the table leaves "never" blank.</summary>
    public sealed class CreatureAiDef
    {
        public CreatureAiDef(ITableRow row)
        {
            Behaviors = row.List("BehaviorModules");
            AggroTrigger = row.Text("AggroTrigger", "None");
            NeedsLineOfSight = row.Bool("RequiresLineOfSight", true);
            ConfirmSeconds = row.Float("DetectionConfirmTime");
            AggroDelay = row.Float("AggroDelay");
            PatrolRadius = row.Float("PatrolRadius", 2f);
            DisengageDistance = row.Float("DisengageDistance", float.PositiveInfinity);
            IsDisengageFromAnchor = row.Text("DisengageFrom") == "Anchor";
            DisengageDelay = row.Float("DisengageDelay");
            MemorySeconds = row.Float("MemoryDuration", float.PositiveInfinity);
            FleeSeconds = row.Float("FleeDuration");
            FleeRestSeconds = row.Float("FleeRestDuration");
        }

        public IReadOnlyList<string> Behaviors { get; }

        /// <summary>None, OnDamaged or OnSight.</summary>
        public string AggroTrigger { get; }

        public bool NeedsLineOfSight { get; }

        public float ConfirmSeconds { get; }

        public float AggroDelay { get; }

        public float PatrolRadius { get; }

        public float DisengageDistance { get; }

        /// <summary>Measured from the home anchor instead of from the target.</summary>
        public bool IsDisengageFromAnchor { get; }

        public float DisengageDelay { get; }

        public float MemorySeconds { get; }

        public float FleeSeconds { get; }

        public float FleeRestSeconds { get; }
    }
}

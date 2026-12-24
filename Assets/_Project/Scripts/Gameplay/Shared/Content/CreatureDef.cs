using System.Collections.Generic;

namespace Novent.Gameplay.Shared.Content
{
    /// <summary>CreatureDefinition.csv with the profile rows it points to.</summary>
    public sealed class CreatureDef
    {
        public CreatureDef(
            ITableRow definition,
            CreatureStatsDef stats,
            CreatureMovementDef movement,
            CreatureAiDef ai,
            PopulationDef population,
            CaptureDef capture,
            StasisDef stasis,
            CreatureSlowDef slow,
            IReadOnlyList<AttackDef> attacks)
        {
            Id = definition.Id;
            SizeCategory = definition.Text("SizeCategory");
            Stats = stats;
            Movement = movement;
            Ai = ai;
            Population = population;
            Capture = capture;
            Stasis = stasis;
            Slow = slow;
            Attacks = attacks;
        }

        public string Id { get; }

        public string SizeCategory { get; }

        public CreatureStatsDef Stats { get; }

        public CreatureMovementDef Movement { get; }

        public CreatureAiDef Ai { get; }

        public PopulationDef Population { get; }

        public CaptureDef Capture { get; }

        public StasisDef Stasis { get; }

        public CreatureSlowDef Slow { get; }

        public IReadOnlyList<AttackDef> Attacks { get; }
    }
}

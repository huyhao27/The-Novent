using System;
using Novent.Gameplay.Shared.Content;

namespace Novent.Gameplay.Shared.Looks
{
    /// <summary>A row of LightFlicker.csv.</summary>
    public sealed class LightFlickerDef
    {
        public static readonly LightFlickerDef Steady = new LightFlickerDef();

        public LightFlickerDef(ITableRow row)
        {
            Kind = Enum.TryParse<LightFlickerKind>(row.Id, out var kind) ? kind : LightFlickerKind.Static;
            PeriodMin = row.Float("PeriodMin");
            PeriodMax = row.Float("PeriodMax");
            LevelMin = row.Float("LevelMin", 1f);
            LevelMax = row.Float("LevelMax", 1f);
            BurstMin = row.Float("BurstMin");
            BurstMax = row.Float("BurstMax");
            BurstGap = row.Float("BurstGap");
            OnSeconds = row.Float("OnSeconds");
            FadeSeconds = row.Float("FadeSeconds");
        }

        private LightFlickerDef()
        {
            LevelMin = 1f;
            LevelMax = 1f;
        }

        public LightFlickerKind Kind { get; }

        public float PeriodMin { get; }

        public float PeriodMax { get; }

        public float LevelMin { get; }

        public float LevelMax { get; }

        public float BurstMin { get; }

        public float BurstMax { get; }

        /// <summary>Seconds between two drops of one burst.</summary>
        public float BurstGap { get; }

        public float OnSeconds { get; }

        public float FadeSeconds { get; }
    }
}

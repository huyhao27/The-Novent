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
            MaxOnScreen = row.Int("MaxOnScreen");
            MinSpacing = row.Float("MinSpacing");
            Jitter = row.Float("Jitter");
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

        /// <summary>Lamps of this kind that may move at once in one picture; 0 = all.</summary>
        public int MaxOnScreen { get; }

        /// <summary>Seconds between the bursts of two different lamps.</summary>
        public float MinSpacing { get; }

        /// <summary>Share of the light that trembles all the time.</summary>
        public float Jitter { get; }

        /// <summary>Dark until it flashes.</summary>
        public bool IsFlash => Kind == LightFlickerKind.Flash || Kind == LightFlickerKind.FarFlash;
    }
}

namespace Novent.Gameplay.Shared.Content
{
    /// <summary>EquipmentLevelStats.csv: one weapon at one level.</summary>
    public sealed class WeaponLevelDef
    {
        public WeaponLevelDef(ITableRow row)
        {
            ToolId = row.Text("EquipmentID");
            Level = row.Int("Level", 1);
            Damage = row.Float("DamagePerHit");
            FireInterval = row.Float("FireInterval");
            Range = row.Float("EffectiveRange");
            CapturePower = row.Float("CapturePower");
            CaptureTier = row.Int("CaptureTier");
            CaptureSecondsMultiplier = row.Float("CaptureDurationMultiplier", 1f);
            StasisSeconds = row.Float("StasisDuration");
            AmmoCapacity = row.Int("AmmoCapacity");
        }

        public string ToolId { get; }

        public int Level { get; }

        public float Damage { get; }

        public float FireInterval { get; }

        public float Range { get; }

        public float CapturePower { get; }

        public int CaptureTier { get; }

        public float CaptureSecondsMultiplier { get; }

        public float StasisSeconds { get; }

        /// <summary>0 = unlimited.</summary>
        public int AmmoCapacity { get; }
    }
}

namespace Novent.Gameplay.World
{
    /// <summary>GDD II.3.4: what a spawn slot may hold when the trip is generated. Serialized: append only.</summary>
    public enum SpawnSlotKind
    {
        Resource = 0,
        Driftlife = 1,
        Hazard = 2,
        Beacon = 3,
        BranchEntrance = 4,
        /// <summary>Reward chunks only: a resource slot drawing from the rare table.</summary>
        RareResource = 5
    }
}

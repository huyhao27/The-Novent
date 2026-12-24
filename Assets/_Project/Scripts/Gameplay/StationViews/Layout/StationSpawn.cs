namespace Novent.Gameplay.StationViews
{
    /// <summary>Ways into the station. Serialized: append only.</summary>
    public enum StationSpawn
    {
        /// <summary>A new day, or a world just opened.</summary>
        Bed = 0,

        /// <summary>Back from a trip.</summary>
        Airlock = 1,

        /// <summary>Back from the trading hour.</summary>
        Port = 2
    }
}

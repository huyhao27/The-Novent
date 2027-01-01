namespace Novent.Gameplay.Shared.Story
{
    /// <summary>What to do in the station right now, given the time of day and what storage holds.</summary>
    public interface IStationGuide
    {
        StationHint Hint { get; }

        /// <summary>The materials of the next room to repair; empty when no room waits for any.</summary>
        System.Collections.Generic.IReadOnlyList<ItemNeed> Needs { get; }
    }
}

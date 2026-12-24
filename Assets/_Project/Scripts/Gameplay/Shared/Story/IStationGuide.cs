namespace Novent.Gameplay.Shared.Story
{
    /// <summary>What to do in the station right now, given the time of day and what storage holds.</summary>
    public interface IStationGuide
    {
        StationHint Hint { get; }
    }
}

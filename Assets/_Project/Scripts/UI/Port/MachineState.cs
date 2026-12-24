namespace Novent.UI.Port
{
    /// <summary>What the fabricator is doing; the names are the end of the text keys.</summary>
    public enum MachineState
    {
        Idle = 0,
        Working = 1,
        Hot = 2,
        CounterFull = 3,
        WasteFull = 4,
        Overheated = 5
    }
}

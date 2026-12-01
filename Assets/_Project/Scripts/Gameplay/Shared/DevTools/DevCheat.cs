namespace Novent.Gameplay.Shared.DevTools
{
    /// <summary>Dev-build cheats. Sent as DevCheatRequest; append only.</summary>
    public enum DevCheat
    {
        NextPhase = 0,
        NextDay = 1,
        AddItem = 2,
        AddTally = 3,
        Teleport = 4,
        ToggleInfiniteOxygen = 5
    }
}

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
        ToggleInfiniteOxygen = 5,

        /// <summary>ItemId is the milestone; earlier ones are reached too.</summary>
        ReachMilestone = 6,

        /// <summary>ItemId is the room; free and without prerequisites.</summary>
        RepairRoom = 7
    }
}

namespace Novent.Gameplay.Shared.Input
{
    /// <summary>
    /// Button actions other modules can ask about. Names match actions in NoventInput.inputactions;
    /// a command missing from the live context's map simply reads as not pressed. Nothing stores the numbers.
    /// </summary>
    public enum InputCommand
    {
        Interact,
        Attack,
        Recall,
        Pause,
        Submit,
        Cancel,
        Dash,
        Slot1,
        Slot2,
        Slot3,
        Slot4,
        ShareOxygen,
        Bottle,
        Cargo,
        Map,
        Ping,
        Notebook,
        Decline,
        PreviousPage,
        NextPage,
        ResetSetting,
        Run,
        FilmAdvance,
    }
}

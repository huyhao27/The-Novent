namespace Novent.Gameplay.Shared.Input
{
    /// <summary>
    /// Which control set is live on this machine. Only one at a time, so a key never drives two things.
    /// Names match the action maps in NoventInput.inputactions. Append only.
    /// </summary>
    public enum InputContext
    {
        Flight,
        Walk,
        UI,
    }
}

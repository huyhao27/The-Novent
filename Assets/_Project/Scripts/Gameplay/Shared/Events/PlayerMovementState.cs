namespace Novent.Gameplay.Shared.Events
{
    /// <summary>What a player's flight is doing right now; listeners pick VFX/SFX from it.</summary>
    public enum PlayerMovementState
    {
        Idle = 0,
        Thrusting = 1,
        Drifting = 2,
        Braking = 3,
    }
}

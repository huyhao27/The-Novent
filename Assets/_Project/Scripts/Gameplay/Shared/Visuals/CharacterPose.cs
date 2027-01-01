namespace Novent.Gameplay.Shared.Visuals
{
    /// <summary>What a player character is doing, for its animation. Append only.</summary>
    public enum CharacterPose
    {
        Idle = 0,
        Fly = 1,
        Dash = 2,
        Stunned = 3,
        Walk = 4,
        Aim = 5,
        Jog = 6,

        // Of the people of the station, in a 3D body.
        Work = 7,
        Rest = 8,
        Sit = 9,

        /// <summary>Outside with no Oxy left, until the trip takes them back.</summary>
        Suffocating = 10
    }
}

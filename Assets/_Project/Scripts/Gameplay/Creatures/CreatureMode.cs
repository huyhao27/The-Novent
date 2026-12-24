namespace Novent.Gameplay.Creatures
{
    /// <summary>What a free creature is up to. Being held, stunned or mid-attack comes on top of it.</summary>
    public enum CreatureMode
    {
        Calm = 0,
        Alert = 1,
        Chasing = 2,
        Returning = 3,
        Fleeing = 4,
        Resting = 5
    }
}

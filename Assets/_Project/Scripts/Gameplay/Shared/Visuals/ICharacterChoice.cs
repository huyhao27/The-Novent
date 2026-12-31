namespace Novent.Gameplay.Shared.Visuals
{
    /// <summary>
    /// The local profile's preferred character for the next session.
    /// </summary>
    public interface ICharacterChoice
    {
        string LocalCharacterId { get; }
    }
}

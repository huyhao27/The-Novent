namespace Novent.Gameplay.Shared.Visuals
{
    /// <summary>
    /// Who this machine's player looks like. Look only, and not synced: the others are drawn as the
    /// other character, so the two of a pair always differ.
    /// </summary>
    public interface ICharacterChoice
    {
        string LocalCharacterId { get; }

        string OtherCharacterId { get; }
    }
}

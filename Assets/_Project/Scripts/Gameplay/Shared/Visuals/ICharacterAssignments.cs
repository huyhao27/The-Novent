using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Visuals
{
    /// <summary>Character choices accepted by the host for the lifetime of the session.</summary>
    public interface ICharacterAssignments
    {
        bool TryGetCharacter(PlayerId player, out string id);
    }
}

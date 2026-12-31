namespace Novent.Core.Session
{
    /// <summary>Save identities that survive changes to connection ids.</summary>
    public interface IPlayerProfiles
    {
        string ProfileOf(PlayerId player);
    }
}

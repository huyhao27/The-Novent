namespace Novent.Core.Scenes
{
    /// <summary>
    /// Loads a scene for every machine in the session. Implemented in Novent.Net and plugged into
    /// SceneLoader while this machine hosts a networked session.
    /// </summary>
    public interface INetworkSceneLoader
    {
        void LoadForEveryone(string sceneName);
    }
}

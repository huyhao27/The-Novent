namespace Novent.Gameplay.Shared.Flow
{
    /// <summary>
    /// Moves the group between MainMenu, Station and Expedition. Only the host changes the scene
    /// (clients follow it); GoTo from a client asks the host. MainMenu leaves the session on this
    /// machine only. Get it with Services.Get&lt;ISceneFlow&gt;().
    /// </summary>
    public interface ISceneFlow
    {
        /// <summary>The active gameplay scene, or null in a scene outside the flow (Dev scenes).</summary>
        GameScene? Current { get; }

        void GoTo(GameScene scene);
    }
}

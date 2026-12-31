using System;

namespace Novent.Gameplay.Shared.Flow
{
    /// <summary>Asks the host to move everyone to another scene. Sent by ISceneFlow.GoTo.</summary>
    [Serializable]
    public struct ChangeSceneRequest
    {
        public GameScene Scene;
    }
}

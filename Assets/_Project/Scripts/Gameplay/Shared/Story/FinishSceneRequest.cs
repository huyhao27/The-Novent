using System;

namespace Novent.Gameplay.Shared.Story
{
    /// <summary>The dialogue scene on screen was read to the end.</summary>
    [Serializable]
    public struct FinishSceneRequest
    {
        public string SceneId;
    }
}

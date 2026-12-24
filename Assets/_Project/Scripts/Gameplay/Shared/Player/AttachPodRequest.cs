using System;

namespace Novent.Gameplay.Shared.Player
{
    /// <summary>The sender finished hooking the rope to a pod. Refused when someone else tows it or the sender is too far.</summary>
    [Serializable]
    public struct AttachPodRequest
    {
        public string PodId;
    }
}

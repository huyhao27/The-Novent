using System;
using UnityEngine;

namespace Novent.Gameplay.Shared.Player
{
    /// <summary>The sender lets go of the pod they tow; it stays where it is.</summary>
    [Serializable]
    public struct ReleasePodRequest
    {
        public string PodId;
        /// <summary>Where the pod is on the sender's machine, which simulates the rope.</summary>
        public Vector2 Position;
    }
}

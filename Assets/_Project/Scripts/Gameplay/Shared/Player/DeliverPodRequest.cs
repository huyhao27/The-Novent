using System;
using UnityEngine;

namespace Novent.Gameplay.Shared.Player
{
    /// <summary>The pod the sender tows reached the dock. The host publishes PodDeliveredEvent.</summary>
    [Serializable]
    public struct DeliverPodRequest
    {
        public string PodId;
        /// <summary>Where the pod is on the sender's machine, which simulates the rope.</summary>
        public Vector2 Position;
    }
}

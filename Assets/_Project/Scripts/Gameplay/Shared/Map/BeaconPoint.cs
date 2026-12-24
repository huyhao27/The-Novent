using UnityEngine;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>A recall beacon: known once someone came near, usable while active.</summary>
    public sealed class BeaconPoint
    {
        public BeaconPoint(string id, Vector2 position, string requiredDoorId)
        {
            Id = id;
            Position = position;
            RequiredDoorId = requiredDoorId;
            IsActive = requiredDoorId == null;
        }

        public string Id { get; }

        public Vector2 Position { get; }

        /// <summary>Lights up when this door opens; null = always on.</summary>
        public string RequiredDoorId { get; }

        public bool IsKnown { get; set; }

        public bool IsActive { get; set; }
    }
}

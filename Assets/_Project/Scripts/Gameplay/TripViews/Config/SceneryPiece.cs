using System;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>A fixed picture of one space: a hull, a mooring post, room furniture.</summary>
    [Serializable]
    public struct SceneryPiece
    {
        public string SceneId;
        public string ArtId;
        public string State;

        [Tooltip("Foot point on the map; ignored for room pictures that carry their own place.")]
        public Vector2 Position;
        public float Height;

        [Tooltip("Moves the picture back along the view, u, so nobody disappears behind a large hull.")]
        public float PushBack;

        [Tooltip("The solid this picture stands for; its gray block is then not drawn.")]
        public string SolidId;

        [Tooltip("Lamps keep their brightness at night.")]
        public bool IsLamp;
    }
}

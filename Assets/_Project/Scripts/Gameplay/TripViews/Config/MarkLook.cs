using System;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Art for map marks that stand in the space but do nothing.</summary>
    [Serializable]
    public struct MarkLook
    {
        [Tooltip("MapMark.Kind.")]
        public string Kind;
        public string ArtId;
        [Tooltip("Size of the gray box while there is no art: width, height, depth.")]
        public Vector3 BoxSize;
    }
}

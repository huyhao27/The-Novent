using System;
using UnityEngine;

namespace Novent.Gameplay.Shared.Visuals
{
    /// <summary>
    /// How one id looks in one state: a prefab, a sprite, or the textures of a solid.
    /// Views try them in that order.
    /// </summary>
    [Serializable]
    public sealed class VisualEntry
    {
        /// <summary>Replaces the placeholder art, e.g. with a 3D model.</summary>
        public GameObject Prefab;

        public Sprite Sprite;
        public TextAsset JointData;
        public Texture2D JointAtlas;
        public Texture2D JointOutline;
        public Texture2D TopTexture;
        public Texture2D SideTexture;

        /// <summary>Size in u that one copy of the top texture covers.</summary>
        public Vector2 TopTileSize;

        /// <summary>Size in u that one copy of the side texture covers.</summary>
        public Vector2 SideTileSize;

        /// <summary>World height in u.</summary>
        public float Height;

        /// <summary>Ground area in u the art was drawn for; zero when unknown.</summary>
        public Vector2 Footprint;

        /// <summary>The picture lies on the ground (floors) instead of standing up.</summary>
        public bool IsFlat;

        /// <summary>Plane position the art was painted for (Cinder room pieces).</summary>
        public Vector2 Anchor;

        public bool HasAnchor;

        /// <summary>Multiplied over the textures of a solid.</summary>
        public Color Tint = Color.white;
    }
}

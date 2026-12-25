using System;
using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>How the light of SceneLight.csv and LightSource.csv is put on screen.</summary>
    [Serializable]
    public sealed class LightSettings
    {
        [Tooltip("Size of one square of the light sheet, u on screen. Smaller = finer edges, more work.")]
        [Range(0.3f, 2f)] public float CellSize = 0.6f;
        [Tooltip("A spot gets at most this much brighter than its picture.")]
        [Range(1.01f, 1.35f)] public float MaxGain = 1.3f;
        [Tooltip("Seconds in which the light of one place gives way to the next.")]
        [Min(0.01f)] public float BlendSeconds = 0.9f;
        [Tooltip("Ember's own light: full up to the first distance from the airlock, gone at the second, u.")]
        public Vector2 MooringFade = new Vector2(6f, 22f);
        [Tooltip("Rooms of Cinder get this many times the light of the table, which was tuned for bright paintings. 1 once those are in.")]
        [Range(1f, 2f)] public float RoomGain = 1.5f;
        [Tooltip("Height of the walls of a room, u.")]
        public float WallHeight = 2.4f;
        [Tooltip("Width of the darker band along the walls, u.")]
        [Min(0.1f)] public float CornerWidth = 1.3f;
        [Tooltip("Layers of darkness piled up at the foot of a wall.")]
        public float CornerLayers = 2.5f;
        [Tooltip("Out in the open the night takes this share of the light and adds this share to the lamps.")]
        [Range(0f, 1f)] public float NightDark = 0.22f;
        [Range(0f, 1f)] public float NightLampGain = 0.15f;
        public Color SunColor = new Color32(190, 205, 255, 255);
        [Tooltip("How bright the edge of a character is in the sun; by a lamp it depends on the distance.")]
        [Range(0f, 1f)] public float SunRim = 0.6f;
        [Tooltip("The dark patch under everything that stands: how far it reaches out of the foot, u, and how dark it is.")]
        public Vector2[] ContactShadows = { new Vector2(0.22f, 0.16f), new Vector2(0.1f, 0.24f) };
        public Color ShadowColor = new Color32(8, 8, 30, 255);
        [Tooltip("Pools of the helmet lamp: distance ahead, radius, strength.")]
        public Vector3[] Headlamp = { new Vector3(0.9f, 1.3f, 0.2f), new Vector3(2f, 2f, 0.26f), new Vector3(3.3f, 2.7f, 0.16f) };
        public Color HeadlampColor = new Color32(255, 244, 220, 255);
    }
}

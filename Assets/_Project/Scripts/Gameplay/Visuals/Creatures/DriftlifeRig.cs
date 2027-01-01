using System;
using UnityEngine;

namespace Novent.Gameplay.Visuals.Creatures
{
    public sealed class DriftlifeRig
    {
        public const string DataFolder = "Assets/_Project/Art/CreatureRigs";

        [Serializable]
        internal sealed class Data
        {
            public string atlas;
            public string outline;
            public int[] atlasSize;
            public float pixelsPerUnit;
            public int[] size;
            public float[] anchor;
            public int[] padding;
            public Part[] parts;
            public Pose[] poses;
        }

        [Serializable]
        internal sealed class Part
        {
            public string name;
            public int parent;
            public int[] area;
            public float[] origin;
            public float[] pivot;
            public float axis;
            public float heading;
            public float[] rest;
            public float[] slice;

            public bool IsStrip => rest != null && rest.Length > 0;
            public int Channels => IsStrip ? rest.Length : 4;
        }

        [Serializable]
        internal sealed class Pose
        {
            public float seconds;
            public bool once;
            public float rest;
            public string tint;
            public int[] tintedParts;
            public Keyframe[] frames;
        }

        [Serializable]
        internal sealed class Keyframe
        {
            public float[] values;
        }

        internal Data Definition { get; }
        internal int[] Offsets { get; }
        internal int ChannelCount { get; }
        public string AtlasPath => Definition.atlas;
        public string OutlinePath => Definition.outline;

        private DriftlifeRig(Data data)
        {
            Definition = data;
            Offsets = new int[data.parts.Length];
            for (var i = 0; i < Offsets.Length; i++)
            {
                Offsets[i] = ChannelCount;
                ChannelCount += data.parts[i].Channels;
            }
        }

        public static bool TryRead(string json, out DriftlifeRig rig)
        {
            rig = null;
            if (string.IsNullOrEmpty(json))
            {
                return false;
            }

            Data data;
            try
            {
                data = JsonUtility.FromJson<Data>(json);
            }
            catch (ArgumentException)
            {
                return false;
            }

            if (data == null || string.IsNullOrEmpty(data.atlas) || !(data.pixelsPerUnit > 0f) ||
                !HasSize(data.size) || !HasSize(data.atlasSize) || data.anchor?.Length != 2 ||
                data.padding?.Length != 2 || data.padding[0] < 0 || data.padding[1] < 0 ||
                data.parts == null || data.parts.Length == 0 || data.poses?.Length != DriftlifePose.PoseCount)
            {
                return false;
            }

            var channels = 0;
            foreach (var part in data.parts)
            {
                if (part == null || string.IsNullOrEmpty(part.name) || part.parent < -1 ||
                    part.parent >= data.parts.Length || part.area?.Length != 4 ||
                    part.origin?.Length != 2 || part.pivot?.Length != 2 ||
                    part.area[0] < 0 || part.area[1] < 0 || part.area[2] <= 0 || part.area[3] <= 0 ||
                    part.area[0] + (long)part.area[2] > data.atlasSize[0] ||
                    part.area[1] + (long)part.area[3] > data.atlasSize[1])
                {
                    return false;
                }

                if (part.IsStrip && (part.slice?.Length != 2 || part.pivot[0] < part.origin[0] ||
                    part.pivot[0] - part.origin[0] >= part.area[2]))
                {
                    return false;
                }
                channels += part.Channels;
            }

            foreach (var part in data.parts)
            {
                var parent = part.parent;
                for (var depth = 0; parent >= 0; depth++)
                {
                    if (depth == data.parts.Length || data.parts[parent].IsStrip)
                    {
                        return false;
                    }
                    parent = data.parts[parent].parent;
                }
            }

            for (var i = 0; i < data.poses.Length; i++)
            {
                var pose = data.poses[i];
                if (i >= DriftlifePose.RequiredPoses && pose != null && pose.seconds == 0f)
                {
                    continue;
                }
                if (pose == null || !(pose.seconds > 0f) || pose.frames == null || pose.frames.Length == 0)
                {
                    return false;
                }
                foreach (var frame in pose.frames)
                {
                    if (frame?.values?.Length != channels)
                    {
                        return false;
                    }
                }
                if (pose.tintedParts != null)
                {
                    foreach (var part in pose.tintedParts)
                    {
                        if (part < 0 || part >= data.parts.Length)
                        {
                            return false;
                        }
                    }
                }
            }

            rig = new DriftlifeRig(data);
            return true;
        }

        internal bool Fits(Texture2D texture)
        {
            return texture != null && texture.width == Definition.atlasSize[0] &&
                texture.height == Definition.atlasSize[1];
        }

        public int FindPart(string name)
        {
            for (var i = 0; i < Definition.parts.Length; i++)
            {
                if (Definition.parts[i].name == name)
                {
                    return i;
                }
            }
            return -1;
        }

        private static bool HasSize(int[] size)
        {
            return size?.Length == 2 && size[0] > 0 && size[1] > 0;
        }
    }
}

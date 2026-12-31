using System;
using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>Which 1 u cells of one scene the crew has flown near. A cell once open stays open.</summary>
    public sealed class FogGrid
    {
        private const int MaxCells = 1_000_000;

        private readonly bool[] _open;
        private readonly List<int> _opened = new();

        public FogGrid(int minX, int minZ, int width, int height)
        {
            MinX = minX;
            MinZ = minZ;
            Width = width;
            Height = height;
            _open = new bool[width * height];
        }

        public int MinX { get; }

        public int MinZ { get; }

        public int Width { get; }

        public int Height { get; }

        /// <summary>Open cells (row * Width + column) in the order they opened; a screen draws only the new tail.</summary>
        public IReadOnlyList<int> Opened => _opened;

        public bool IsOpen(Vector2 point)
        {
            var x = Mathf.FloorToInt(point.x) - MinX;
            var z = Mathf.FloorToInt(point.y) - MinZ;
            return x >= 0 && z >= 0 && x < Width && z < Height && _open[z * Width + x];
        }

        /// <summary>Opens the cells whose centre lies within the radius.</summary>
        public void Open(Vector2 center, float radius)
        {
            var toX = Math.Min(Width - 1, Mathf.FloorToInt(center.x + radius) - MinX);
            var toZ = Math.Min(Height - 1, Mathf.FloorToInt(center.y + radius) - MinZ);
            for (var z = Math.Max(0, Mathf.FloorToInt(center.y - radius) - MinZ); z <= toZ; z++)
            {
                for (var x = Math.Max(0, Mathf.FloorToInt(center.x - radius) - MinX); x <= toX; x++)
                {
                    var dx = MinX + x + 0.5f - center.x;
                    var dz = MinZ + z + 0.5f - center.y;
                    if (dx * dx + dz * dz <= radius * radius)
                    {
                        Set(x, z);
                    }
                }
            }
        }

        public SavedFog Capture(string sceneId)
        {
            var bits = new byte[(_open.Length + 7) / 8];
            foreach (var cell in _opened)
            {
                bits[cell >> 3] |= (byte)(1 << (cell & 7));
            }
            return new SavedFog
            {
                SceneId = sceneId, X = MinX, Z = MinZ, Width = Width, Height = Height,
                Bits = Convert.ToBase64String(bits)
            };
        }

        /// <summary>Adds saved cells by their place in the world, so a grid of another size still lines up.
        /// Broken data opens nothing.</summary>
        public void Merge(SavedFog saved)
        {
            if (saved.Width <= 0 || saved.Height <= 0 || (long)saved.Width * saved.Height > MaxCells || saved.Bits == null)
            {
                return;
            }
            byte[] bits;
            try
            {
                bits = Convert.FromBase64String(saved.Bits);
            }
            catch (FormatException)
            {
                return;
            }
            var cells = saved.Width * saved.Height;
            if (bits.Length != (cells + 7) / 8)
            {
                return;
            }
            for (var i = 0; i < cells; i++)
            {
                if ((bits[i >> 3] & (1 << (i & 7))) == 0)
                {
                    continue;
                }
                var x = saved.X + i % saved.Width - MinX;
                var z = saved.Z + i / saved.Width - MinZ;
                if (x >= 0 && z >= 0 && x < Width && z < Height)
                {
                    Set(x, z);
                }
            }
        }

        private void Set(int x, int z)
        {
            var cell = z * Width + x;
            if (!_open[cell])
            {
                _open[cell] = true;
                _opened.Add(cell);
            }
        }
    }
}

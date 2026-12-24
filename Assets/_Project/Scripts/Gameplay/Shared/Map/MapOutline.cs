using System;
using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>
    /// A closed polyline such as the shore of the belt; the last point joins the first. Edges are grouped in
    /// horizontal bands, so Contains only looks at the few edges level with the point.
    /// </summary>
    public sealed class MapOutline
    {
        private const double BandHeight = 4;

        private readonly double[] _x;
        private readonly double[] _z;
        private readonly int[] _bandStart;
        private readonly int[] _bandEdges;
        private readonly int _firstBand;

        public MapOutline(IReadOnlyList<Vector2> points)
        {
            _x = new double[points.Count];
            _z = new double[points.Count];
            for (int i = 0; i < points.Count; i++)
            {
                _x[i] = points[i].x;
                _z[i] = points[i].y;
            }

            Measure();
            _firstBand = BandOf(MinZ);
            BuildBands(out _bandStart, out _bandEdges);
        }

        public MapOutline(double[] x, double[] z)
        {
            if (x.Length != z.Length)
            {
                throw new ArgumentException("An outline needs as many z values as x values.", nameof(z));
            }

            _x = x;
            _z = z;
            Measure();
            _firstBand = BandOf(MinZ);
            BuildBands(out _bandStart, out _bandEdges);
        }

        public int Count => _x.Length;

        public double MinX { get; private set; }

        public double MaxX { get; private set; }

        public double MinZ { get; private set; }

        public double MaxZ { get; private set; }

        public double X(int index)
        {
            return _x[index];
        }

        public double Z(int index)
        {
            return _z[index];
        }

        public Vector2[] ToPoints()
        {
            var points = new Vector2[_x.Length];
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = new Vector2((float)_x[i], (float)_z[i]);
            }

            return points;
        }

        public bool Contains(Vector2 point)
        {
            return Contains(point.x, point.y);
        }

        public bool Contains(double x, double z)
        {
            int band = BandOf(z) - _firstBand;
            if (!(z >= MinZ && z <= MaxZ) || band < 0 || band >= _bandStart.Length - 1)
            {
                return false;
            }

            bool inside = false;
            for (int k = _bandStart[band]; k < _bandStart[band + 1]; k++)
            {
                int i = _bandEdges[k];
                int j = i == 0 ? _x.Length - 1 : i - 1;
                if (_z[i] > z != _z[j] > z && x < CrossingX(i, j, z))
                {
                    inside = !inside;
                }
            }

            return inside;
        }

        /// <summary>Closest point on the line itself and how far away it is, from either side.</summary>
        public double Nearest(double x, double z, out double nearestX, out double nearestZ)
        {
            double best = double.PositiveInfinity;
            nearestX = x;
            nearestZ = z;
            for (int i = 0, j = _x.Length - 1; i < _x.Length; j = i++)
            {
                double edgeX = _x[i] - _x[j];
                double edgeZ = _z[i] - _z[j];
                double squared = edgeX * edgeX + edgeZ * edgeZ;
                double t = squared > 0 ? ((x - _x[j]) * edgeX + (z - _z[j]) * edgeZ) / squared : 0;
                t = Math.Max(0, Math.Min(1, t));
                double onX = _x[j] + t * edgeX;
                double onZ = _z[j] + t * edgeZ;
                double distance = (onX - x) * (onX - x) + (onZ - z) * (onZ - z);
                if (distance < best)
                {
                    best = distance;
                    nearestX = onX;
                    nearestZ = onZ;
                }
            }

            return Math.Sqrt(best);
        }

        /// <summary>Appends where the outline crosses a horizontal line, unsorted.</summary>
        public void CollectCrossings(double z, List<double> crossings)
        {
            for (int i = 0, j = _x.Length - 1; i < _x.Length; j = i++)
            {
                if (_z[i] > z != _z[j] > z)
                {
                    crossings.Add(CrossingX(i, j, z));
                }
            }
        }

        private static int BandOf(double z)
        {
            return (int)Math.Floor(z / BandHeight);
        }

        private double CrossingX(int i, int j, double z)
        {
            return (_x[j] - _x[i]) * (z - _z[i]) / (_z[j] - _z[i]) + _x[i];
        }

        private void Measure()
        {
            if (_x.Length < 3)
            {
                throw new ArgumentException("An outline needs at least three points.");
            }

            MinX = MinZ = double.PositiveInfinity;
            MaxX = MaxZ = double.NegativeInfinity;
            for (int i = 0; i < _x.Length; i++)
            {
                MinX = Math.Min(MinX, _x[i]);
                MaxX = Math.Max(MaxX, _x[i]);
                MinZ = Math.Min(MinZ, _z[i]);
                MaxZ = Math.Max(MaxZ, _z[i]);
            }
        }

        private void BuildBands(out int[] start, out int[] edges)
        {
            start = new int[BandOf(MaxZ) - _firstBand + 2];
            for (int i = 0, j = _x.Length - 1; i < _x.Length; j = i++)
            {
                int last = BandOf(Math.Max(_z[i], _z[j])) - _firstBand;
                for (int band = BandOf(Math.Min(_z[i], _z[j])) - _firstBand; band <= last; band++)
                {
                    start[band + 1]++;
                }
            }

            for (int band = 1; band < start.Length; band++)
            {
                start[band] += start[band - 1];
            }

            edges = new int[start[start.Length - 1]];
            var next = (int[])start.Clone();
            for (int i = 0, j = _x.Length - 1; i < _x.Length; j = i++)
            {
                int last = BandOf(Math.Max(_z[i], _z[j])) - _firstBand;
                for (int band = BandOf(Math.Min(_z[i], _z[j])) - _firstBand; band <= last; band++)
                {
                    edges[next[band]++] = i;
                }
            }
        }
    }
}

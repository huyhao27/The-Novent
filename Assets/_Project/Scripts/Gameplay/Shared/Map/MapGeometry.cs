using System;
using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>
    /// IMapGeometry over a list of solids inside a rectangle. Used by trips, the station and the port.
    /// Queries do not allocate; opening a door (IsBlocking) counts from the next query.
    /// </summary>
    public sealed class MapGeometry : IMapGeometry
    {
        // Leaves a hair of air so the next step does not start in contact.
        private const double Skin = 1e-4;

        // Deeper than this after resolving means the body is stuck in a corner.
        private const double Stuck = 1e-3;
        private const int SweepPasses = 8;
        private const int SlidePasses = 4;
        private const int BackOffPasses = 10;
        private const int SearchRings = 60;
        private const int SearchDirections = 24;
        private const double SearchRingStep = 0.2;

        private readonly SolidGrid _grid;
        private readonly double _minX;
        private readonly double _maxX;
        private readonly double _minZ;
        private readonly double _maxZ;

        /// <param name="boundary">
        /// Shore of an open space. Slide keeps creatures and drops inside it; players may leave it (Sweep and IsFree
        /// only know the bounds) and are brought back by ITripMap.RimPush.
        /// </param>
        public MapGeometry(IReadOnlyList<MapSolid> solids, Rect bounds, MapOutline boundary = null)
        {
            Solids = solids;
            Bounds = bounds;
            Boundary = boundary;
            _grid = new SolidGrid(solids);
            _minX = bounds.xMin;
            _maxX = bounds.xMax;
            _minZ = bounds.yMin;
            _maxZ = bounds.yMax;
        }

        public IReadOnlyList<MapSolid> Solids { get; }

        public Rect Bounds { get; }

        /// <summary>Null when the space ends at its bounds.</summary>
        public MapOutline Boundary { get; }

        public SweepResult Sweep(Vector2 position, Vector2 displacement, float radius, float cornerCorrection)
        {
            double x = position.x;
            double z = position.y;
            double length = Math.Sqrt((double)displacement.x * displacement.x + (double)displacement.y * displacement.y);
            int steps = StepCount(length, radius);
            double moveX = displacement.x / (double)steps;
            double moveZ = displacement.y / (double)steps;
            var touched = new Touched { SolidIndex = -1 };
            Span<Direction> normals = stackalloc Direction[SweepPasses];
            for (int step = 0; step < steps; step++)
            {
                double fromX = x;
                double fromZ = z;
                x += moveX;
                z += moveZ;
                int normalCount = 0;
                for (int pass = 0; pass < SweepPasses && TryDeepest(x, z, radius, out SolidContact contact, out int solid, out string edge); pass++)
                {
                    if (TryRoundCorner(contact, fromX, fromZ, moveX, moveZ, radius, cornerCorrection, ref x, ref z))
                    {
                        continue;
                    }

                    x += contact.NormalX * (contact.Depth + Skin);
                    z += contact.NormalZ * (contact.Depth + Skin);
                    normals[normalCount++] = new Direction(contact.NormalX, contact.NormalZ);
                    touched.Add(contact, solid, edge);
                    RemoveInto(normals.Slice(0, normalCount), ref moveX, ref moveZ);
                }

                if (normalCount > 0 && DepthAt(x, z, radius) > Stuck && DepthAt(fromX, fromZ, radius) <= Stuck)
                {
                    BackOff(fromX, fromZ, radius, ref x, ref z);
                }
            }

            var end = new Vector2((float)x, (float)z);
            if (!touched.Any)
            {
                return new SweepResult(end, false, Vector2.zero, null);
            }

            string id = touched.Edge ?? _grid.IdOf(touched.SolidIndex);
            return new SweepResult(end, true, touched.Last.ToVector(), id, touched.Other.ToVector());
        }

        public Vector2 Slide(Vector2 position, Vector2 displacement, float radius)
        {
            double x = position.x;
            double z = position.y;
            double length = Math.Sqrt((double)displacement.x * displacement.x + (double)displacement.y * displacement.y);
            int steps = StepCount(length, radius);
            for (int step = 0; step < steps; step++)
            {
                double fromX = x;
                double fromZ = z;
                x += displacement.x / (double)steps;
                z += displacement.y / (double)steps;
                KeepInside(radius, ref x, ref z);
                bool isTouching = _grid.TryDeepest(x, z, radius, out SolidContact contact, out _);
                for (int pass = 0; isTouching && pass < SlidePasses; pass++)
                {
                    x += contact.NormalX * (contact.Depth + Skin);
                    z += contact.NormalZ * (contact.Depth + Skin);
                    isTouching = _grid.TryDeepest(x, z, radius, out contact, out _);
                }

                if (isTouching && contact.Depth > Stuck)
                {
                    return new Vector2((float)fromX, (float)fromZ);
                }
            }

            return new Vector2((float)x, (float)z);
        }

        public bool IsFree(Vector2 position, float radius)
        {
            return DepthAt(position.x, position.y, radius) <= 0;
        }

        public Vector2 NearestFree(Vector2 position, float radius)
        {
            if (IsFree(position, radius))
            {
                return position;
            }

            for (int ring = 1; ring <= SearchRings; ring++)
            {
                double distance = ring * SearchRingStep;
                for (int k = 0; k < SearchDirections; k++)
                {
                    double angle = k * 2 * Math.PI / SearchDirections;
                    var candidate = new Vector2(
                        (float)(position.x + Math.Cos(angle) * distance), (float)(position.y + Math.Sin(angle) * distance));
                    if (IsFree(candidate, radius))
                    {
                        return candidate;
                    }
                }
            }

            return position;
        }

        public bool HasLineOfSight(Vector2 from, Vector2 to)
        {
            return !_grid.IsSightBlocked(from.x, from.y, to.x, to.y);
        }

        public float RayDistance(Vector2 origin, Vector2 direction, float max)
        {
            return (float)_grid.RayDistance(origin.x, origin.y, direction.x, direction.y, max);
        }

        // Sub-steps of half a radius cannot jump through anything.
        private static int StepCount(double length, double radius)
        {
            double stride = radius > 0 ? radius * 0.5 : 0.1;
            return Math.Max(1, (int)Math.Ceiling(length / stride));
        }

        /// <summary>Slips past a box corner that is only clipped a little, keeping full speed.</summary>
        private static bool TryRoundCorner(
            in SolidContact contact, double fromX, double fromZ, double moveX, double moveZ, double radius, double limit, ref double x, ref double z)
        {
            double length = Math.Sqrt(moveX * moveX + moveZ * moveZ);
            if (!contact.HasCorner || limit <= 0 || length <= 1e-9)
            {
                return false;
            }

            double alongX = moveX / length;
            double alongZ = moveZ / length;
            double ahead = (contact.CornerX - fromX) * alongX + (contact.CornerZ - fromZ) * alongZ;
            double side = (z - contact.CornerZ) * alongX - (x - contact.CornerX) * alongZ;
            double overlap = radius - Math.Abs(side);
            if (ahead <= 0 || overlap <= 0 || overlap > limit)
            {
                return false;
            }

            double push = (side < 0 ? -1 : 1) * (overlap + Skin);
            x -= alongZ * push;
            z += alongX * push;
            return true;
        }

        private static void RemoveInto(ReadOnlySpan<Direction> normals, ref double x, ref double z)
        {
            foreach (Direction normal in normals)
            {
                double into = x * normal.X + z * normal.Z;
                if (into < 0)
                {
                    x -= normal.X * into;
                    z -= normal.Z * into;
                }
            }

            foreach (Direction normal in normals)
            {
                if (x * normal.X + z * normal.Z < -1e-7)
                {
                    x = 0;
                    z = 0;
                    return;
                }
            }
        }

        // A narrow notch can push a body back and forth without ever freeing it: stop at the last free point.
        private void BackOff(double fromX, double fromZ, double radius, ref double x, ref double z)
        {
            double free = 0;
            double blocked = 1;
            for (int pass = 0; pass < BackOffPasses; pass++)
            {
                double t = (free + blocked) / 2;
                if (DepthAt(fromX + (x - fromX) * t, fromZ + (z - fromZ) * t, radius) <= Stuck)
                {
                    free = t;
                }
                else
                {
                    blocked = t;
                }
            }

            x = fromX + (x - fromX) * free;
            z = fromZ + (z - fromZ) * free;
        }

        private void KeepInside(double radius, ref double x, ref double z)
        {
            if (Boundary == null)
            {
                x = Math.Max(_minX + radius, Math.Min(_maxX - radius, x));
                z = Math.Max(_minZ + radius, Math.Min(_maxZ - radius, z));
                return;
            }

            if (Boundary.Contains(x, z))
            {
                return;
            }

            double distance = Boundary.Nearest(x, z, out double nearestX, out double nearestZ);
            double reach = distance > 0 ? (distance + radius) / distance : 1;
            x += (nearestX - x) * reach;
            z += (nearestZ - z) * reach;
        }

        private double DepthAt(double x, double z, double radius)
        {
            return TryDeepest(x, z, radius, out SolidContact contact, out _, out _) ? contact.Depth : 0;
        }

        private bool TryDeepest(double x, double z, double radius, out SolidContact contact, out int solid, out string edge)
        {
            bool hasSolid = _grid.TryDeepest(x, z, radius, out contact, out solid);
            edge = null;
            double depth = hasSolid ? contact.Depth : 0;
            CompareEdge("bounds:W", _minX + radius - x, 1, 0, ref depth, ref contact, ref edge);
            CompareEdge("bounds:E", x + radius - _maxX, -1, 0, ref depth, ref contact, ref edge);
            CompareEdge("bounds:S", _minZ + radius - z, 0, 1, ref depth, ref contact, ref edge);
            CompareEdge("bounds:N", z + radius - _maxZ, 0, -1, ref depth, ref contact, ref edge);
            return hasSolid || edge != null;
        }

        private static void CompareEdge(
            string id, double edgeDepth, double normalX, double normalZ, ref double depth, ref SolidContact contact, ref string edge)
        {
            if (edgeDepth > depth)
            {
                depth = edgeDepth;
                contact = new SolidContact(edgeDepth, normalX, normalZ);
                edge = id;
            }
        }

        private readonly struct Direction
        {
            public Direction(double x, double z)
            {
                X = x;
                Z = z;
            }

            public double X { get; }

            public double Z { get; }

            public Vector2 ToVector()
            {
                return new Vector2((float)X, (float)Z);
            }
        }

        private struct Touched
        {
            private const double SameDirection = 0.999;

            public int SolidIndex;
            public string Edge;
            public Direction Last;
            public Direction Other;

            public bool Any => Edge != null || SolidIndex >= 0;

            public void Add(in SolidContact contact, int solid, string edge)
            {
                bool isNewDirection = Last.X * contact.NormalX + Last.Z * contact.NormalZ < SameDirection;
                if (Any && isNewDirection)
                {
                    Other = Last;
                }

                Last = new Direction(contact.NormalX, contact.NormalZ);
                SolidIndex = solid;
                Edge = edge;
            }
        }
    }
}

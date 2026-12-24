using System;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>
    /// A circle or rotated box with its distance, contact and ray maths. Double precision because the map
    /// generator decides with it, and one flipped comparison would change every later roll of the seed.
    /// </summary>
    public readonly struct SolidShape
    {
        /// <summary>Gaps and overlaps below this are rounding, u.</summary>
        public const double TouchTolerance = 1e-6;

        private readonly double _cos;
        private readonly double _sin;

        private SolidShape(bool isCircle, double x, double z, double radius, double width, double depth, double rotationDegrees)
        {
            IsCircle = isCircle;
            X = x;
            Z = z;
            Radius = radius;
            Width = width;
            Depth = depth;
            RotationDegrees = rotationDegrees;
            double radians = rotationDegrees * Math.PI / 180.0;
            _cos = isCircle ? 1 : Math.Cos(radians);
            _sin = isCircle ? 0 : Math.Sin(radians);
        }

        public bool IsCircle { get; }

        public double X { get; }

        public double Z { get; }

        public double Radius { get; }

        public double Width { get; }

        public double Depth { get; }

        public double RotationDegrees { get; }

        /// <summary>Radius of the circle that surely contains the shape.</summary>
        public double OuterRadius => IsCircle ? Radius : Math.Sqrt(Width * Width + Depth * Depth) / 2;

        /// <summary>Half width of the axis-aligned box around the shape.</summary>
        public double ExtentX => IsCircle ? Radius : (Math.Abs(Width * _cos) + Math.Abs(Depth * _sin)) / 2;

        public double ExtentZ => IsCircle ? Radius : (Math.Abs(Width * _sin) + Math.Abs(Depth * _cos)) / 2;

        public static SolidShape Circle(double x, double z, double radius)
        {
            return new SolidShape(true, x, z, radius, 0, 0, 0);
        }

        public static SolidShape Box(double x, double z, double width, double depth, double rotationDegrees)
        {
            return new SolidShape(false, x, z, 0, width, depth, rotationDegrees);
        }

        public static SolidShape Of(MapSolid solid)
        {
            return solid.IsCircle
                ? Circle(solid.Center.x, solid.Center.y, solid.Radius)
                : Box(solid.Center.x, solid.Center.y, solid.Size.x, solid.Size.y, solid.RotationDegrees);
        }

        /// <summary>Corner 0..3 of a box, counted around it.</summary>
        public void Corner(int index, out double x, out double z)
        {
            double sideX = index == 0 || index == 3 ? -1 : 1;
            double sideZ = index < 2 ? -1 : 1;
            x = X + (sideX * Width * _cos - sideZ * Depth * _sin) / 2;
            z = Z + (sideX * Width * _sin + sideZ * Depth * _cos) / 2;
        }

        /// <summary>Distance from a point to the edge; zero or negative inside.</summary>
        public double DistanceTo(double x, double z)
        {
            double dx = x - X;
            double dz = z - Z;
            if (IsCircle)
            {
                return Math.Sqrt(dx * dx + dz * dz) - Radius;
            }

            double outX = Math.Abs(dx * _cos + dz * _sin) - Width / 2;
            double outZ = Math.Abs(-dx * _sin + dz * _cos) - Depth / 2;
            if (outX <= 0 && outZ <= 0)
            {
                return Math.Max(outX, outZ);
            }

            outX = Math.Max(outX, 0);
            outZ = Math.Max(outZ, 0);
            return Math.Sqrt(outX * outX + outZ * outZ);
        }

        /// <summary>Contact of a circle at (x, z); false when they do not overlap.</summary>
        public bool TryContact(double x, double z, double radius, out SolidContact contact)
        {
            contact = default;
            double dx = x - X;
            double dz = z - Z;
            if (IsCircle)
            {
                double reach = radius + Radius;
                double squared = dx * dx + dz * dz;
                if (squared >= reach * reach)
                {
                    return false;
                }

                double distance = Math.Sqrt(squared);
                contact = distance > 1e-9
                    ? new SolidContact(reach - distance, dx / distance, dz / distance)
                    : new SolidContact(reach - distance, 1, 0);
                return true;
            }

            double localX = dx * _cos + dz * _sin;
            double localZ = -dx * _sin + dz * _cos;
            double halfWidth = Width / 2;
            double halfDepth = Depth / 2;
            double nearX = Math.Max(-halfWidth, Math.Min(halfWidth, localX));
            double nearZ = Math.Max(-halfDepth, Math.Min(halfDepth, localZ));
            if (localX == nearX && localZ == nearZ)
            {
                contact = ContactFromInside(localX, localZ, halfWidth, halfDepth, radius);
                return true;
            }

            double outX = localX - nearX;
            double outZ = localZ - nearZ;
            double gap = Math.Sqrt(outX * outX + outZ * outZ);
            if (gap >= radius)
            {
                return false;
            }

            outX /= gap;
            outZ /= gap;
            double normalX = outX * _cos - outZ * _sin;
            double normalZ = outX * _sin + outZ * _cos;
            contact = localX != nearX && localZ != nearZ
                ? new SolidContact(radius - gap, normalX, normalZ, X + nearX * _cos - nearZ * _sin, Z + nearX * _sin + nearZ * _cos)
                : new SolidContact(radius - gap, normalX, normalZ);
            return true;
        }

        /// <summary>True when the straight segment passes through the shape.</summary>
        public bool CrossesSegment(double fromX, double fromZ, double toX, double toZ)
        {
            double dx = toX - fromX;
            double dz = toZ - fromZ;
            if (IsCircle)
            {
                double squared = dx * dx + dz * dz;
                double t = ((X - fromX) * dx + (Z - fromZ) * dz) / (squared > 0 ? squared : 1);
                t = Math.Max(0, Math.Min(1, t));
                double gapX = fromX + dx * t - X;
                double gapZ = fromZ + dz * t - Z;
                return gapX * gapX + gapZ * gapZ < Radius * Radius;
            }

            ToLocal(fromX - X, fromZ - Z, out double startX, out double startZ);
            ToLocal(dx, dz, out double alongX, out double alongZ);
            double enter = 0;
            double leave = 1;
            return ClipSlab(startX, alongX, Width / 2, 1e-9, true, ref enter, ref leave)
                && ClipSlab(startZ, alongZ, Depth / 2, 1e-9, true, ref enter, ref leave);
        }

        /// <summary>Distance along a unit direction to the shape, 0 when starting inside; false on a miss.</summary>
        public bool TryRay(double x, double z, double directionX, double directionZ, out double distance)
        {
            distance = 0;
            if (IsCircle)
            {
                double dx = X - x;
                double dz = Z - z;
                double along = dx * directionX + dz * directionZ;
                double side = Math.Abs(dx * directionZ - dz * directionX);
                if (side > Radius)
                {
                    return false;
                }

                double half = Math.Sqrt(Radius * Radius - side * side);
                distance = Math.Max(0, along - half);
                return along + half >= 0;
            }

            ToLocal(x - X, z - Z, out double startX, out double startZ);
            ToLocal(directionX, directionZ, out double alongX, out double alongZ);
            double enter = 0;
            double leave = double.PositiveInfinity;
            bool hit = ClipSlab(startX, alongX, Width / 2, 1e-12, false, ref enter, ref leave)
                && ClipSlab(startZ, alongZ, Depth / 2, 1e-12, false, ref enter, ref leave);
            distance = enter;
            return hit;
        }

        /// <summary>
        /// Gap between two shapes, 0 when they touch or overlap. Pieces laid edge to edge and then turned are apart by
        /// the last digits only; those count as touching, or the answer would depend on the machine's sine.
        /// </summary>
        public double GapTo(in SolidShape other)
        {
            double gap = RawGapTo(other);
            return gap > TouchTolerance ? gap : 0;
        }

        private double RawGapTo(in SolidShape other)
        {
            if (IsCircle)
            {
                return other.DistanceTo(X, Z) - Radius;
            }

            if (other.IsCircle)
            {
                return DistanceTo(other.X, other.Z) - other.Radius;
            }

            if (!IsSeparatedFrom(other) && !other.IsSeparatedFrom(this))
            {
                return 0;
            }

            double gap = double.PositiveInfinity;
            for (int i = 0; i < 4; i++)
            {
                Corner(i, out double x, out double z);
                gap = Math.Min(gap, other.DistanceTo(x, z));
                other.Corner(i, out x, out z);
                gap = Math.Min(gap, DistanceTo(x, z));
            }

            return gap;
        }

        private static bool ClipSlab(double start, double along, double half, double parallel, bool edgeMisses, ref double enter, ref double leave)
        {
            if (Math.Abs(along) < parallel)
            {
                return edgeMisses ? Math.Abs(start) < half : Math.Abs(start) <= half;
            }

            double first = (-half - start) / along;
            double second = (half - start) / along;
            enter = Math.Max(enter, Math.Min(first, second));
            leave = Math.Min(leave, Math.Max(first, second));
            return enter <= leave;
        }

        // Teleports and closing doors can put a body's centre inside a box: leave by the nearest side.
        private SolidContact ContactFromInside(double localX, double localZ, double halfWidth, double halfDepth, double radius)
        {
            double outX = halfWidth - Math.Abs(localX);
            double outZ = halfDepth - Math.Abs(localZ);
            if (outX < outZ)
            {
                double side = localX < 0 ? -1 : 1;
                return new SolidContact(outX + radius, side * _cos, side * _sin);
            }
            else
            {
                double side = localZ < 0 ? -1 : 1;
                return new SolidContact(outZ + radius, -side * _sin, side * _cos);
            }
        }

        private bool IsSeparatedFrom(in SolidShape other)
        {
            return IsSeparatedAlong(_cos, _sin, Width / 2, other) || IsSeparatedAlong(-_sin, _cos, Depth / 2, other);
        }

        private bool IsSeparatedAlong(double axisX, double axisZ, double half, in SolidShape other)
        {
            double min = double.PositiveInfinity;
            double max = double.NegativeInfinity;
            for (int i = 0; i < 4; i++)
            {
                other.Corner(i, out double x, out double z);
                double along = (x - X) * axisX + (z - Z) * axisZ;
                min = Math.Min(min, along);
                max = Math.Max(max, along);
            }

            return max < -half || half < min;
        }

        private void ToLocal(double x, double z, out double localX, out double localZ)
        {
            localX = x * _cos + z * _sin;
            localZ = -x * _sin + z * _cos;
        }
    }
}

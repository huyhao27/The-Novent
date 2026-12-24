using Novent.Gameplay.Shared.Map;

namespace Novent.Gameplay.Map.Data
{
    /// <summary>A solid as the generator handles it, before it becomes a MapSolid.</summary>
    internal sealed class SolidData
    {
        public SolidData(string id, string kind, in SolidShape shape, double height, bool isFixture = false)
        {
            Id = id;
            Kind = kind;
            Shape = shape;
            Height = height;
            IsFixture = isFixture;
            OuterRadius = shape.OuterRadius;
        }

        public string Id { get; }

        public string Kind { get; }

        public SolidShape Shape { get; }

        public double Height { get; }

        /// <summary>A landmark nothing may overlap; other wrecks may be merged into a bank.</summary>
        public bool IsFixture { get; }

        public double OuterRadius { get; }

        public MapSolid ToSolid()
        {
            var center = new UnityEngine.Vector2((float)Shape.X, (float)Shape.Z);
            return Shape.IsCircle
                ? MapSolid.Circle(Id, Kind, center, (float)Shape.Radius, (float)Height)
                : MapSolid.Box(
                    Id, Kind, center, new UnityEngine.Vector2((float)Shape.Width, (float)Shape.Depth), (float)Shape.RotationDegrees, (float)Height);
        }
    }
}

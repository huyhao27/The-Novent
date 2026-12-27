using Novent.Gameplay.Shared.Cameras;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>One background layer worked out from the settings and the map file: how dense, how bright, how fast.</summary>
    public sealed class BackdropLayer
    {
        // Full cells everywhere would show the grid.
        private const float FullestCell = 0.7f;
        // Behind the haze of its own layer, before that of the next.
        private const float BehindHaze = 1f;
        // Radians a second of the slow circle every piece drifts on.
        private const float DriftRate = 0.25f;

        private readonly BackdropSettings _settings;
        private readonly LayerCoverage _coverage;
        private readonly float _pieceArea;
        private readonly int _index;

        public BackdropLayer(BackdropSettings settings, LayerTable table, int index)
        {
            _settings = settings;
            _index = index;
            Id = $"L{index + 2}";
            Look = settings.Layers[index];
            Numbers = table.Of(Id);
            _coverage = table.CoverageOf(Id);
            var size = settings.LayerArtSize[Mathf.Min(index, settings.LayerArtSize.Length - 1)];
            var scale = (Look.MinScale + Look.MaxScale) / 2f;
            // The plane is foreshortened on screen, the pictures are not.
            _pieceArea = size.x * size.y * scale * scale / IsoView.Squash;
            CellSize = _coverage.Max > 0f
                ? Mathf.Min(Look.CellSize, Mathf.Sqrt(_pieceArea * FullestCell / _coverage.Max))
                : Look.CellSize;
            PushBack = settings.LayerPushBack + settings.LayerSpacing * index;
        }

        public string Id { get; }

        public DepthLayer Look { get; }

        public LayerNumbers Numbers { get; }

        public float CellSize { get; }

        /// <summary>u behind the play plane.</summary>
        public float PushBack { get; }

        /// <summary>Chance that the cell at a place holds a piece.</summary>
        public float DensityAt(Vector2 place, bool isMooring)
        {
            if (_coverage.Max <= 0f)
            {
                return Mathf.Lerp(Look.NearDensity, Look.FarDensity, place.x / _settings.SkyTravel);
            }

            return _coverage.At(place, isMooring) * CellSize * CellSize / _pieceArea;
        }

        public Color TintAt(Vector2 place, bool isMooring)
        {
            var area = Mathf.Clamp(_coverage.AreaAt(place.x), 0, _settings.AreaBrightness.Length - 1);
            var gain = _settings.LayerArtGain[Mathf.Min(_index, _settings.LayerArtGain.Length - 1)];
            var tint = Look.Tint * (Numbers.Brightness * gain * (isMooring ? _settings.MooringBrightness : _settings.AreaBrightness[area]));
            tint.a = 1f;
            return tint;
        }

        /// <summary>Where a painting of this layer hangs, u behind the play plane.</summary>
        public float PaintingDepth(float halfHeight)
        {
            return HazeDepth(halfHeight) + BehindHaze;
        }

        public float HazeDepth(float halfHeight)
        {
            return ParallaxMath.FrontOf(PushBack, Numbers.MaxHeight, halfHeight);
        }

        /// <summary>How far a piece has drifted from its place.</summary>
        public Vector2 Drift(float time, float phase)
        {
            var angle = time * DriftRate + phase * Mathf.PI * 2f;
            return new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * (Numbers.MaxDriftSpeed / DriftRate);
        }

        /// <summary>Haze needed so the layer loses both contrast and colour as asked; the map gives the colour share.</summary>
        public float HazeOf(float fog)
        {
            return 1f - (1f - fog) * Numbers.Saturation;
        }
    }
}

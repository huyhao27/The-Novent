using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>Short flashes at a torn cable. Driven by time alone, so it keeps no state.</summary>
    public sealed class SparkView
    {
        // Any two odd factors work; they only keep the flashes from looking like a loop.
        private const float SizeFactor = 12.9898f;
        private const float SpreadFactor = 78.233f;

        private readonly IShapeDecal _flash;
        private readonly Vector2 _position;
        private readonly float _offset;
        private readonly StationViewsSettings _settings;

        public SparkView(IShapeDecal flash, Vector2 position, string roomId, StationViewsSettings settings)
        {
            _flash = flash;
            _position = position;
            _settings = settings;
            // Rooms must not flash together.
            foreach (var letter in roomId)
            {
                _offset += letter * 0.37f;
            }
        }

        public void Refresh(float time)
        {
            var beat = time * _settings.SparkRate + _offset;
            var burst = Mathf.Floor(beat);
            var progress = beat - burst;
            if (progress >= _settings.SparkShare)
            {
                _flash.Hide();
                return;
            }
            var size = Mathf.Repeat(Mathf.Sin(burst * SizeFactor) * 43.7f, 1f);
            var turn = Mathf.Repeat(Mathf.Sin(burst * SpreadFactor) * 43.7f, 1f) * 2f * Mathf.PI;
            var radius = _settings.SparkRadius * Mathf.Lerp(0.4f, 1f, size) * (1f - progress / _settings.SparkShare);
            _flash.ShowDisc(_position + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * _settings.SparkRadius, radius, _settings.Spark);
        }

        public void Hide()
        {
            _flash.Hide();
        }
    }
}

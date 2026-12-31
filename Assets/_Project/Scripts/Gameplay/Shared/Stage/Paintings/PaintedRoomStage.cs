using System;
using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>
    /// One painted room at a time, over the surroundings of the place it belongs to. On going through a door
    /// the old room fades away over the new one.
    /// </summary>
    public sealed class PaintedRoomStage : IDisposable
    {
        private const float FadeSeconds = 0.3f;

        private readonly PaintedLibrary _library;
        private readonly Transform _parent;
        private readonly Dictionary<string, PaintedView> _rooms = new();
        private PaintedView _surroundings;
        private PaintedView _shown;
        private PaintedView _leaving;
        private float _fade;

        public PaintedRoomStage(PaintedLibrary library, Transform parent)
        {
            _library = library;
            _parent = parent;
        }

        /// <summary>Pieces of the rooms to leave out; set before the first Show. Null = all show.</summary>
        public Func<PaintedPiece, bool> Filter { get; set; }

        /// <summary>The painting on show; null = this room has none.</summary>
        public PaintedPlace Shown => _shown?.Place;

        /// <summary>Whose outside lies under every room.</summary>
        public void SetSurroundings(string placeId)
        {
            var place = _library.Load(placeId);
            if (place == _surroundings?.Place)
            {
                return;
            }

            _surroundings?.Dispose();
            _surroundings = null;
            if (place != null)
            {
                _surroundings = new PaintedView(place, _parent, 0) { Filter = piece => piece.Layer == PaintedLayer.Outside };
            }
        }

        public void Show(string placeId, bool fades)
        {
            var next = ViewOf(placeId);
            if (next == _shown)
            {
                return;
            }

            _leaving?.Hide();
            _leaving = fades ? _shown : null;
            if (!fades)
            {
                _shown?.Hide();
            }

            _shown = next;
            _fade = 1f;
            _shown?.SetRank(1);
            _leaving?.SetRank(2);
        }

        public void Refresh(in ViewWindow window, float time, float deltaTime, bool hasGlow, bool isCalm, bool isSteady)
        {
            _surroundings?.Refresh(window, time, 1f, hasGlow, isCalm, isSteady, null, Vector2.zero);
            _shown?.Refresh(window, time, 1f, hasGlow, isCalm, isSteady, null, Vector2.zero);
            if (_leaving != null)
            {
                _fade = isCalm ? 0f : _fade - deltaTime / FadeSeconds;
                _leaving.Refresh(window, time, _fade, hasGlow, isCalm, isSteady, null, Vector2.zero);
                _leaving = _fade > 0f ? _leaving : null;
            }
        }

        public void Dispose()
        {
            _surroundings?.Dispose();
            foreach (var room in _rooms.Values)
            {
                room?.Dispose();
            }

            _rooms.Clear();
        }

        private PaintedView ViewOf(string placeId)
        {
            if (!_rooms.TryGetValue(placeId, out var view))
            {
                var place = _library.Load(placeId);
                view = place != null ? new PaintedView(place, _parent, 0) { Filter = Filter } : null;
                _rooms[placeId] = view;
            }

            return view;
        }
    }
}

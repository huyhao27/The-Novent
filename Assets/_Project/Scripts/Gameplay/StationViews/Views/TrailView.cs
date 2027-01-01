using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>The way on the floor from the walker's feet to the room the objective names (web 164, veVet).</summary>
    public sealed class TrailView : IDisposable
    {
        private const string TrailPicture = "MARK_Trail_Teal";
        private const string TargetPicture = "MARK_Target_Teal";
        private const float PixelsPerUnit = 216f;
        private const float TargetPulseSeconds = 1.2f;
        private const float ArrivedRadius = 0.85f;
        private const float FadeSeconds = 0.3f;
        // Over the floor, under everything that stands on it.
        private const int Order = DrawOrder.Standing - 30;

        private readonly IVisualCatalog _catalog;
        private readonly Transform _parent;
        private readonly Shader _shader;
        private readonly GridPathfinder _paths;
        private readonly List<Vector2> _path = new();
        private readonly List<TrailPath.Mark> _marks = new();
        private readonly List<FlatPicture> _pictures = new();
        private FlatPicture _target;
        private Vector2? _goal;
        private bool _isReachable;
        private float _targetAlpha = 1f;

        public TrailView(IVisualCatalog catalog, Transform parent, Shader shader, IMapGeometry station, float bodyRadius)
        {
            _catalog = catalog;
            _parent = parent;
            _shader = shader;
            _paths = new GridPathfinder(station, bodyRadius, 0.25f);
        }

        /// <param name="goal">Where to stand; null shows nothing.</param>
        public void Refresh(Vector2 feet, Vector2? goal, float time, float deltaTime, bool isCalm)
        {
            if (goal != _goal)
            {
                _goal = goal;
                _isReachable = goal is { } to && _paths.SetTarget(to);
            }
            if (!_isReachable || !_paths.TryGetPath(feet, _path))
            {
                Hide();
                return;
            }
            _path.Insert(0, feet);
            TrailPath.Lay(_path, _marks);
            var trail = Picture(TrailPicture);
            for (var i = 0; i < _marks.Count; i++)
            {
                if (i == _pictures.Count)
                {
                    _pictures.Add(new FlatPicture("Trail", _parent, _shader, false, Order));
                }
                var mark = _marks[i];
                _pictures[i].ShowAlong(trail, mark.Position, mark.Heading, PixelsPerUnit, TrailPath.Alpha(mark.Along, time, isCalm));
            }
            for (var i = _marks.Count; i < _pictures.Count; i++)
            {
                _pictures[i].Hide();
            }

            var end = _path[_path.Count - 1];
            var isThere = Vector2.Distance(feet, end) <= ArrivedRadius;
            _targetAlpha = Mathf.MoveTowards(_targetAlpha, isThere ? 0f : 1f, deltaTime / FadeSeconds);
            var pulse = isCalm ? 1f : 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * time / TargetPulseSeconds);
            _target ??= new FlatPicture("Trail Target", _parent, _shader, false, Order);
            _target.ShowAlong(Picture(TargetPicture), end, Vector2.right, PixelsPerUnit, _targetAlpha * pulse);
        }

        public void Dispose()
        {
            foreach (var picture in _pictures)
            {
                picture.Dispose();
            }
            _pictures.Clear();
            _target?.Dispose();
            _target = null;
        }

        private void Hide()
        {
            foreach (var picture in _pictures)
            {
                picture.Hide();
            }
            _target?.Hide();
        }

        private Sprite Picture(string id)
        {
            return _catalog.TryGet(id, VisualStates.Default, out var entry) ? entry.Sprite : null;
        }
    }
}

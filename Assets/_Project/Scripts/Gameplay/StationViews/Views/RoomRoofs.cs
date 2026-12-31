using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>The rooms the walker is not in: dark roofs, high behind the walker's room and low before it.</summary>
    public sealed class RoomRoofs
    {
        private const float EdgeWidth = 0.06f;

        // While a room opens or closes, its roof must clear walls and furniture. Not seen in this view.
        private const float FadeLift = 4f;

        private readonly StationViewsSettings _settings;
        private readonly List<StationSpace> _farFirst = new();

        public RoomRoofs(StationPlan plan, StationViewsSettings settings)
        {
            _settings = settings;
            foreach (var space in plan.Spaces)
            {
                if (space.Rim != null)
                {
                    _farFirst.Add(space);
                }
            }
            _farFirst.Sort((a, b) => DepthOf(b).CompareTo(DepthOf(a)));
        }

        public void Draw(ShapeBatch batch, string current, Func<string, float> shareOf)
        {
            foreach (var space in _farFirst)
            {
                var share = shareOf(space.Id);
                if (share < 1f)
                {
                    Draw(batch, space.Rim.Points, HeightOf(space.Id, current), 1f - share, share > 0f ? FadeLift : 0f);
                }
            }
        }

        /// <summary>A dashed line around the room to go to.</summary>
        public void DrawHint(ShapeBatch batch, string roomId, string current)
        {
            var points = Find(roomId).Rim.Points;
            var height = HeightOf(roomId, current);
            var line = _settings.HintLine;
            for (var i = 0; i < points.Length; i++)
            {
                var from = points[i];
                var to = points[(i + 1) % points.Length];
                var length = Vector2.Distance(from, to);
                var along = (to - from) / length;
                for (var start = 0f; start < length; start += line.y + line.z)
                {
                    batch.AddTopLine((from + along * start).ToWorld(height),
                        (from + along * Mathf.Min(length, start + line.y)).ToWorld(height), line.x, _settings.SignColor);
                }
            }
        }

        /// <summary>Height in u of a room's roof seen from the space the walker is in.</summary>
        public float HeightOf(string roomId, string current)
        {
            var isBehind = DepthOf(Find(roomId)) > DepthOf(Find(current)) - _settings.RoofSlack;
            return isBehind ? _settings.RoofHeights.x : _settings.RoofHeights.y;
        }

        private void Draw(ShapeBatch batch, Vector2[] rim, float height, float strength, float lift)
        {
            var side = _settings.RoofSide;
            side.a *= strength;
            var top = _settings.Roof;
            top.a *= strength;
            var edge = _settings.RoofEdge;
            edge.a *= strength;
            for (var i = 0; i < rim.Length; i++)
            {
                var from = rim[i];
                var to = rim[(i + 1) % rim.Length];
                var outward = new Vector2(to.y - from.y, from.x - to.x);
                if (Vector2.Dot(outward, IsoView.PlaneAway) >= 0f)
                {
                    continue;
                }
                var first = batch.AddPoint(Lifted(from, 0f, lift), side);
                batch.AddPoint(Lifted(from, height, lift), side);
                batch.AddPoint(Lifted(to, height, lift), side);
                batch.AddPoint(Lifted(to, 0f, lift), side);
                batch.AddTriangle(first, first + 1, first + 2);
                batch.AddTriangle(first, first + 2, first + 3);
            }
            var corner = batch.Vertices.Count;
            for (var i = 0; i < rim.Length; i++)
            {
                batch.AddPoint(Lifted(rim[i], height, lift), top);
                if (i > 1)
                {
                    batch.AddTriangle(corner, corner + i - 1, corner + i);
                }
            }
            for (var i = 0; i < rim.Length; i++)
            {
                batch.AddLine(Lifted(rim[i], height, lift), Lifted(rim[(i + 1) % rim.Length], height, lift), EdgeWidth, edge);
            }
        }

        private static Vector3 Lifted(Vector2 plane, float height, float lift)
        {
            return IsoView.PushBack(plane.ToWorld(height), -lift);
        }

        private static float DepthOf(StationSpace space)
        {
            return space.Plan.Center.x + space.Plan.Center.y;
        }

        private StationSpace Find(string roomId)
        {
            foreach (var space in _farFirst)
            {
                if (space.Id == roomId)
                {
                    return space;
                }
            }
            throw new System.ArgumentException($"The station has no room '{roomId}'.", nameof(roomId));
        }
    }
}

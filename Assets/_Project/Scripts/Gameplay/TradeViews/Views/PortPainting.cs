using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Trade;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>
    /// The painting of the trading hour. It replaces the room, the machines and the dock frames; ships, goods
    /// and people are drawn over it.
    /// </summary>
    public sealed class PortPainting : IDisposable
    {
        // The pile lies in the painted tray; nearer to the camera, so the picture does not cut it.
        private const float PileLift = 1f;
        private const float LeftShade = 0.82f;
        private const float RightShade = 0.66f;

        // Towards the camera, so the ground never hides the fade; the sorting order keeps it under the walls.
        private const float FadeLift = 20f;

        // The sky changes from top to bottom, so a side fades in short steps of its colour.
        private const int FadeSteps = 8;

        private readonly PortViewsSettings _settings;
        private readonly IPortLayout _layout;
        private readonly PaintedView _view;
        private readonly Dictionary<PaintedPiece, int> _dockLamps = new();
        private readonly List<ShadowCaster> _casters = new();
        // The widest piece outside the walls, null when the painting has none.
        private readonly PaintedPiece _surroundings;
        private ITradeSession _session;

        private PortPainting(PaintedPlace place, IPortLayout layout, PortViewsSettings settings, Transform parent)
        {
            _settings = settings;
            _layout = layout;
            _view = new PaintedView(place, parent, 0) { Filter = IsShown };
            foreach (var piece in place.Pieces)
            {
                if (piece.Layer == PaintedLayer.Outside && (_surroundings == null || piece.Size.x > _surroundings.Size.x))
                {
                    _surroundings = piece;
                }
                if (piece.Layer == PaintedLayer.Glow)
                {
                    var dock = DockLamps.DockAt(piece.Middle, layout, settings);
                    if (dock >= 0)
                    {
                        _dockLamps[piece] = dock;
                    }
                }
                else if (piece.Layer == PaintedLayer.Standing && !piece.IsWall && piece.Foot != null && piece.Foot.Length > 2)
                {
                    _casters.Add(ShadowCaster.Standing(piece.Foot, piece.Height));
                }
            }
        }

        public IReadOnlyList<ShadowCaster> Casters => _casters;

        /// <summary>Null when the painting is not in the project yet.</summary>
        public static PortPainting Open(IPortLayout layout, PortViewsSettings settings, Transform parent)
        {
            var place = new PaintedLibrary().Load(TradingLight.Id);
            return place != null && place.Pieces.Length > 0 ? new PortPainting(place, layout, settings, parent) : null;
        }

        /// <param name="session">Null once closed: the lamps stay as they were.</param>
        public void Draw(PortCanvas canvas, ITradeSession session, in ViewWindow window, float time)
        {
            _session = session ?? _session;
            var comfort = canvas.Comfort;
            _view.Refresh(window, time, 1f, comfort.HasLights, comfort.IsMotionReduced, comfort.IsFlickerReduced, null, Vector2.zero);
            DrawEdges(canvas.Floor, window);
            if (_session == null)
            {
                return;
            }
            DrawWaste(canvas.UnderActors);
            if (_session.IsOverheated)
            {
                var pulse = comfort.IsMotionReduced || !comfort.HasLights
                    ? _settings.HeatGlowSteady
                    : _settings.HeatGlowPulse.x + _settings.HeatGlowPulse.y * Mathf.Sin(time * _settings.HeatGlowPulse.z);
                var color = _settings.HeatGlow;
                color.a *= pulse;
                var middle = _layout.Fabricator.ToWorld(_settings.HeatGlowAt.x);
                canvas.UnderActors.AddGlow(IsoView.PushBack(middle, -PileLift), _settings.HeatGlowAt.y, color);
            }
        }

        public void Dispose()
        {
            _view.Dispose();
        }

        /// <summary>
        /// The picture ends inside the view, and a straight cut against the sky looks like a mistake: its
        /// surroundings go over into the sky.
        /// </summary>
        private void DrawEdges(ShapeBatch batch, in ViewWindow window)
        {
            if (_surroundings == null)
            {
                return;
            }
            var min = new Vector2(_surroundings.Corner.x, _surroundings.Corner.y - _surroundings.Size.y);
            var max = new Vector2(_surroundings.Corner.x + _surroundings.Size.x, _surroundings.Corner.y);
            for (var i = 0; i < FadeSteps; i++)
            {
                var low = Mathf.Lerp(min.y, max.y, (float)i / FadeSteps);
                var high = Mathf.Lerp(min.y, max.y, (i + 1f) / FadeSteps);
                AddFade(batch, new Vector2(min.x, low), new Vector2(min.x, high), Vector2.right, window);
                AddFade(batch, new Vector2(max.x, low), new Vector2(max.x, high), Vector2.left, window);
            }
            AddFade(batch, min, new Vector2(max.x, min.y), Vector2.up, window);
            AddFade(batch, new Vector2(min.x, max.y), max, Vector2.down, window);
        }

        private void AddFade(ShapeBatch batch, Vector2 from, Vector2 to, Vector2 inward, in ViewWindow window)
        {
            var width = inward * _settings.EdgeFade;
            var fromSky = PortSky.ColorAt(from.y, window, _settings);
            var toSky = PortSky.ColorAt(to.y, window, _settings);
            var first = batch.AddPoint(OnScreen(from), fromSky);
            batch.AddPoint(OnScreen(to), toSky);
            batch.AddPoint(OnScreen(to + width), Clear(toSky));
            batch.AddPoint(OnScreen(from + width), Clear(fromSky));
            batch.AddTriangle(first, first + 1, first + 2);
            batch.AddTriangle(first, first + 2, first + 3);
        }

        private static Vector3 OnScreen(Vector2 point)
        {
            return IsoView.PushBack(IsoView.Right * point.x + IsoView.Up * point.y, -FadeLift);
        }

        private static Color Clear(Color color)
        {
            color.a = 0f;
            return color;
        }

        private bool IsShown(PaintedPiece piece)
        {
            return !_dockLamps.TryGetValue(piece, out var dock)
                || (_session != null && dock < _session.Docks.Count && _session.Docks[dock].Ship != null);
        }

        private void DrawWaste(ShapeBatch batch)
        {
            if (_session.Waste <= 0f || _session.WasteCapacity <= 0f)
            {
                return;
            }
            var half = _settings.WastePile.x * 0.5f;
            var bottom = _settings.WastePile.y;
            var top = bottom + _settings.WastePile.z * _session.Waste / _session.WasteCapacity;
            var center = _layout.Waste;
            var left = center + new Vector2(-half, half);
            var near = center + new Vector2(-half, -half);
            var right = center + new Vector2(half, -half);
            var far = center + new Vector2(half, half);
            AddFace(batch, left, near, bottom, top, LeftShade);
            AddFace(batch, near, right, bottom, top, RightShade);
            Quad(batch, left.ToWorld(top), far.ToWorld(top), right.ToWorld(top), near.ToWorld(top), _settings.WasteColor);
        }

        private void AddFace(ShapeBatch batch, Vector2 from, Vector2 to, float bottom, float top, float shade)
        {
            var color = _settings.WasteColor * shade;
            color.a = _settings.WasteColor.a;
            Quad(batch, from.ToWorld(bottom), from.ToWorld(top), to.ToWorld(top), to.ToWorld(bottom), color);
        }

        private static void Quad(ShapeBatch batch, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            var first = batch.AddPoint(IsoView.PushBack(a, -PileLift), color);
            batch.AddPoint(IsoView.PushBack(b, -PileLift), color);
            batch.AddPoint(IsoView.PushBack(c, -PileLift), color);
            batch.AddPoint(IsoView.PushBack(d, -PileLift), color);
            batch.AddTriangle(first, first + 1, first + 2);
            batch.AddTriangle(first, first + 2, first + 3);
        }
    }
}

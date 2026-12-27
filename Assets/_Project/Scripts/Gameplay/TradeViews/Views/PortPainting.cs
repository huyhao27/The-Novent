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

        private readonly PortViewsSettings _settings;
        private readonly IPortLayout _layout;
        private readonly PaintedView _view;
        private readonly Dictionary<PaintedPiece, int> _dockLamps = new();
        private readonly List<ShadowCaster> _casters = new();
        private ITradeSession _session;

        private PortPainting(PaintedPlace place, IPortLayout layout, PortViewsSettings settings, Transform parent)
        {
            _settings = settings;
            _layout = layout;
            _view = new PaintedView(place, parent, 0) { Filter = IsShown };
            foreach (var piece in place.Pieces)
            {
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

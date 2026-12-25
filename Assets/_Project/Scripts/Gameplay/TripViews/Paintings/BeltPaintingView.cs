using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>The painted belt: the mooring at Ember and the wreckage below, area by area.</summary>
    public sealed class BeltPaintingView : TripView
    {
        // Behind the haze of its own layer, before that of the next.
        private const float BehindHaze = 1f;

        private readonly List<PaintedView> _views = new();
        private readonly HashSet<string> _waiting = new();
        private readonly Dictionary<PaintedLayer, BackdropLayer> _layers = new();
        private readonly Func<PaintedLayer, PaintedDepth> _depths;
        private float _halfHeight;

        public BeltPaintingView(TripViewKit kit)
            : base(kit)
        {
            for (var i = 0; i < kit.Settings.Backdrop.Layers.Length; i++)
            {
                _layers[PaintedLayer.L2 + i] = new BackdropLayer(kit.Settings.Backdrop, kit.Layers, i);
            }

            _depths = DepthOf;
        }

        public override void Refresh(in TripFrame frame)
        {
            if (Scene.Id != SceneIds.Belt)
            {
                return;
            }

            _halfHeight = frame.Window.HalfView.y;
            LoadNext();
            var here = frame.Window.Focus;
            var tint = Kit.SceneryTint(Scene.Id, here);
            var chest = IsoView.ToScreen(Kit.LocalPosition);
            foreach (var view in _views)
            {
                view.Tint = tint;
                view.Refresh(frame.Window, frame.Time, PaintedArea.ShareAt(view.Place, here), Kit.Comfort.HasLights,
                    Kit.Comfort.IsMotionReduced, Kit.Comfort.IsFlickerReduced, _depths, chest);
            }
        }

        protected override void OnEnter()
        {
            if (Scene.Id != SceneIds.Belt)
            {
                return;
            }

            // Where a trip begins must be there at once; the rest loads on the way.
            if (_views.Count == 0)
            {
                Show(Kit.Paintings.Load(PaintedIds.Mooring));
                Show(Kit.Paintings.Load(PaintedIds.Channels));
                _waiting.UnionWith(PaintedIds.Areas);
            }
        }

        protected override void OnLeave()
        {
            foreach (var view in _views)
            {
                view.Hide();
            }
        }

        public override void Dispose()
        {
            foreach (var view in _views)
            {
                view.Dispose();
            }
        }

        // One area a frame, so none of them costs a visible stop.
        private void LoadNext()
        {
            foreach (var id in PaintedIds.Areas)
            {
                if (_waiting.Contains(id) && Kit.Paintings.TryGet(id, out var place))
                {
                    _waiting.Remove(id);
                    Show(place);
                    return;
                }
            }
        }

        private void Show(PaintedPlace place)
        {
            if (place != null)
            {
                _views.Add(new PaintedView(place, Kit.Root, _views.Count));
            }
        }

        private PaintedDepth DepthOf(PaintedLayer layer)
        {
            if (!_layers.TryGetValue(layer, out var numbers))
            {
                return new PaintedDepth(Kit.Layers.Of(layer == PaintedLayer.Front ? "L0" : layer.ToString()).Parallax, 0f);
            }

            return new PaintedDepth(numbers.Numbers.Parallax,
                ParallaxMath.FrontOf(numbers.PushBack, numbers.Numbers.MaxHeight, _halfHeight) + BehindHaze);
        }
    }
}

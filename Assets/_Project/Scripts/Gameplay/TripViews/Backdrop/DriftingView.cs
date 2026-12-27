using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// Loose wreckage turning over the painted background, under the floor of the belt. Shadows look for it in
    /// the kit.
    /// </summary>
    public sealed class DriftingView : TripView
    {
        private const string LayerId = "L2";
        // Nothing in the last depth column is near Ember.
        private const int FarArea = 2;
        private const float PieceReach = 2f;

        private readonly LayerNumbers _numbers;
        private readonly LayerCoverage _areas;
        private readonly BackdropLayer _layer;
        private readonly List<Sprite> _near = new();
        private readonly List<Sprite> _far = new();
        private LayerPictures _pictures;

        public DriftingView(TripViewKit kit)
            : base(kit)
        {
            _numbers = kit.Layers.Of(LayerId);
            _areas = kit.Layers.CoverageOf(LayerId);
            _layer = new BackdropLayer(kit.Settings.Backdrop, kit.Layers, 0);
            Find(kit.Settings.Backdrop.Debris, _near);
            _far.AddRange(_near);
            Find(kit.Settings.Backdrop.FarDebris, _far);
        }

        public override void Refresh(in TripFrame frame)
        {
            if (_pictures == null || Scene.Id != SceneIds.Belt || _far.Count == 0)
            {
                return;
            }

            var focus = frame.Window.Focus;
            var pieces = Kit.Drifting;
            DriftingField.Collect(pieces, _numbers, _areas, Kit.Game.Expedition.Current.Seed, focus, frame.Time,
                Kit.Comfort.IsMotionReduced, Kit.Comfort.DustShare);
            var tint = Kit.SceneryTint(Scene.Id, focus) * _numbers.Brightness;
            tint.a = 1f;
            var depth = _layer.PaintingDepth(frame.Window.HalfView.y);
            _pictures.Begin();
            for (var i = 0; i < pieces.Count; i++)
            {
                var piece = pieces[i];
                var sprites = piece.Area >= FarArea || _near.Count == 0 ? _far : _near;
                var sprite = sprites[Mathf.Min((int)(piece.ArtShare * sprites.Count), sprites.Count - 1)];
                piece.Radius = sprite.bounds.size.x * Kit.Settings.Backdrop.DebrisReach;
                pieces[i] = piece;
                if (!frame.Window.Contains(piece.Position, piece.Height, PieceReach))
                {
                    continue;
                }

                var middle = ParallaxMath.OnSheet(focus, IsoView.ToScreen(piece.Position - focus, piece.Height), depth);
                var shape = _pictures.ShapeOf(sprite, middle, piece.Tilt, Vector2.one);
                _pictures.Draw(shape, tint);
                if (Kit.WantsDeepShapes)
                {
                    shape.Layer = PaintedLayer.L2;
                    Kit.DeepShapes.Add(shape);
                }
            }

            _pictures.End();
        }

        public override void Dispose()
        {
            _pictures?.Dispose();
        }

        protected override void OnEnter()
        {
            var place = Scene.Id == SceneIds.Belt ? Kit.Paintings.Load(PaintedIds.Channels) : null;
            if (_pictures == null && place != null)
            {
                _pictures = new LayerPictures(Kit.Root, place.Shader, new DrawSlot(DrawOrder.Drifting, DrawOrder.PaintedQueue),
                    LayerPictureStyle.Picture, true);
            }
        }

        protected override void OnLeave()
        {
            Kit.Drifting.Clear();
            _pictures?.Clear();
        }

        private void Find(string[] ids, List<Sprite> into)
        {
            foreach (var id in ids)
            {
                if (Kit.TryGetArt(id, VisualStates.Default, out var art) && art.Sprite != null)
                {
                    into.Add(art.Sprite);
                }
            }
        }
    }
}

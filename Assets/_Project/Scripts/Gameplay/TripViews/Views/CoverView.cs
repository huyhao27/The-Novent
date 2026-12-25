using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>A player behind a solid shows through a hole in it and gets a dashed outline.</summary>
    public sealed class CoverView : TripView
    {
        private static readonly int s_center = Shader.PropertyToID("_NoventHoleCenter");
        private static readonly int s_shape = Shader.PropertyToID("_NoventHoleShape");

        private const float ChestHeight = 0.5f;

        private readonly List<MapSolid> _solids = new();
        private readonly Vector3[] _outline = new Vector3[CoverMath.OutlinePoints];
        private float _open;

        public CoverView(TripViewKit kit)
            : base(kit)
        {
        }

        public override void Refresh(in TripFrame frame)
        {
            var settings = Kit.Settings.Cover;
            var local = Kit.Game.Flyers.Local;
            var isHidden = local != null && IsHidden(Kit.LocalPosition, settings);
            var goal = isHidden ? 1f : 0f;
            _open = Kit.Comfort.IsMotionReduced
                ? goal
                : Mathf.MoveTowards(_open, goal, frame.DeltaTime / (isHidden ? settings.OpenSeconds : settings.CloseSeconds));
            Vector4 center = Kit.LocalPosition.ToWorld(ChestHeight);
            center.w = _open * (1f - settings.Keep);
            Shader.SetGlobalVector(s_center, center);
            Shader.SetGlobalVector(s_shape, new Vector4(settings.Hole.x, settings.Hole.y, settings.SoftEdge, 0f));
            if (isHidden)
            {
                var count = CoverMath.BodyOutline(_outline, Kit.LocalPosition, local.Radius, settings.BodyHeight);
                var colors = Kit.Settings.Colors;
                DashedLine.Add(Kit.Shapes, _outline, count, true, settings.OutlineDash, settings.OutlineInkWidth, colors.Ink);
                DashedLine.Add(Kit.Shapes, _outline, count, true, settings.OutlineDash, settings.OutlineWidth, AccentOfLocal(colors));
            }
        }

        public override void Dispose()
        {
            Close();
        }

        protected override void OnEnter()
        {
            foreach (var solid in Scene.Geometry.Solids)
            {
                if (solid.Height > Kit.Settings.Cover.MinHeight && !IsPaintedBehind(solid))
                {
                    _solids.Add(solid);
                }
            }
        }

        protected override void OnLeave()
        {
            _solids.Clear();
            Close();
        }

        private void Close()
        {
            _open = 0f;
            Shader.SetGlobalVector(s_center, Vector4.zero);
        }

        private bool IsHidden(Vector2 place, CoverSettings settings)
        {
            for (var i = 0; i < _solids.Count; i++)
            {
                // An open door has slid into the wall.
                if (!_solids[i].IsBlocking)
                {
                    continue;
                }

                for (var probe = 0; probe < settings.Probes.Length; probe++)
                {
                    if (CoverMath.Hides(_solids[i], place, settings.Probes[probe]))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // Large hulls are painted far behind the play plane and hide nobody.
        private bool IsPaintedBehind(MapSolid solid)
        {
            foreach (var piece in Kit.Settings.Scenery)
            {
                if (piece.SolidId == solid.Id && piece.SceneId == Scene.Id && piece.PushBack > 0f)
                {
                    return Kit.HasArt(piece.ArtId, piece.State);
                }
            }

            return false;
        }

        private Color AccentOfLocal(ViewColors colors)
        {
            var flyers = Kit.Game.Flyers.All;
            for (var i = 0; i < flyers.Count && colors.Players.Length > 0; i++)
            {
                if (flyers[i] == Kit.Game.Flyers.Local)
                {
                    return colors.Players[i % colors.Players.Length];
                }
            }

            return Color.white;
        }
    }
}

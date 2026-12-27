using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Blinking lamps at the open side rooms, and the floor and roof of the hollow inside The Keel.</summary>
    public sealed class PocketView : TripView
    {
        private const string OpenPocket = "PocketOpen";

        // Just under the play plane, and just under the tops of the hull walls.
        private const float FloorTop = -0.02f;
        private const float RoofSink = 0.03f;

        private static readonly int s_fade = Shader.PropertyToID("_Fade");

        private readonly PocketTable _table;
        private readonly MarkerSet _lamps;
        private readonly List<(Vector2 Place, Color Color)> _sites = new();
        private readonly MaterialPropertyBlock _block = new();
        private GameObject _floor;
        private GameObject _roof;
        private MeshRenderer[] _roofParts;
        private float _roofShare = 1f;
        private bool _hasPaintedFloor;

        public PocketView(TripViewKit kit)
            : base(kit)
        {
            _table = kit.Pockets;
            _lamps = new MarkerSet(kit);
        }

        public override void Refresh(in TripFrame frame)
        {
            if (Scene.Id != SceneIds.Belt)
            {
                return;
            }

            DrawLamps(frame);
            ShowKeel(frame);
        }

        protected override void OnEnter()
        {
            if (Scene.Id != SceneIds.Belt)
            {
                return;
            }

            foreach (var mark in Scene.Marks)
            {
                if (mark.Kind == OpenPocket && _table.TryGetMouth(mark.Id, out var mouth))
                {
                    var settings = Kit.Settings.Ambient;
                    var color = PocketTable.LampColor(mouth, settings);
                    _sites.Add((mouth.Lamp(-1, settings.MouthInset), color));
                    _sites.Add((mouth.Lamp(1, settings.MouthInset), color));
                }
            }

            _lamps.Resize(_sites.Count);
            if (_floor == null)
            {
                _floor = BuildPlate(_table.KeelFloor, FloorTop);
                _roof = BuildPlate(_table.KeelRoof, _table.RoofHeight - RoofSink);
                _roofParts = _roof.GetComponentsInChildren<MeshRenderer>();
                _hasPaintedFloor = Kit.Paintings.Load(PaintedIds.Keel) != null;
            }

            _floor.SetActive(!_hasPaintedFloor);
            SetRoof(IsUnderRoof() ? 0f : 1f);
        }

        protected override void OnLeave()
        {
            _lamps.Clear();
            _sites.Clear();
            if (_floor != null)
            {
                _floor.SetActive(false);
                _roof.SetActive(false);
            }
        }

        private void DrawLamps(in TripFrame frame)
        {
            var settings = Kit.Settings.Ambient;
            var isOn = Kit.Comfort.IsFlickerReduced || Kit.Comfort.IsMotionReduced ||
                BlinkMath.IsOn(frame.Time, settings.MouthPeriod, settings.MouthOnSeconds);
            for (var i = 0; i < _sites.Count; i++)
            {
                var (place, color) = _sites[i];
                var isSeen = _lamps.Draw(i, Marker.Of(VisualIds.CorridorBuoy, VisualStates.Default, place), frame.Window);
                if (isSeen && isOn && Kit.Comfort.HasLights)
                {
                    color.a = settings.GlowAlpha;
                    Kit.Shapes.AddGlow(place.ToWorld(settings.MouthGlowHeight), settings.MouthGlowRadius, color);
                }
            }
        }

        private void ShowKeel(in TripFrame frame)
        {
            var goal = IsUnderRoof() ? 0f : 1f;
            if (_roofShare != goal)
            {
                SetRoof(Kit.Comfort.IsMotionReduced
                    ? goal
                    : Mathf.MoveTowards(_roofShare, goal, frame.DeltaTime / Kit.Settings.Ambient.RoofSeconds));
            }
        }

        private bool IsUnderRoof()
        {
            var here = Kit.LocalPosition;
            return _table.Hollow.Contains(here) ||
                _table.Hollow.Nearest(here.x, here.y, out _, out _) < Kit.Settings.Ambient.RoofMargin;
        }

        private void SetRoof(float share)
        {
            _roofShare = share;
            _roof.SetActive(share > 0f);
            _block.SetFloat(s_fade, 1f - share);
            foreach (var part in _roofParts)
            {
                // Only while fading: a property block takes the renderer out of the SRP batch.
                part.SetPropertyBlock(share < 1f ? _block : null);
            }
        }

        private GameObject BuildPlate(MapSolid plate, float top)
        {
            var built = Kit.Game.Factory.CreateSolid(plate, Kit.Root);
            built.transform.position = new Vector3(0f, top - plate.Height, 0f);
            return built;
        }
    }
}

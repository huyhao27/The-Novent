using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.UI.Theme;
using UnityEngine;

namespace Novent.UI.Hud
{
    /// <summary>Arrows at the screen edge to the way home and to every beacon that works.</summary>
    public sealed class CompassPart : HudPart
    {
        [SerializeField] private RectTransform _area;
        [SerializeField] private EdgeArrow _home;
        [SerializeField] private EdgeArrow[] _beacons = Array.Empty<EdgeArrow>();

        private readonly List<Vector2> _taken = new();

        private ITripMap _map;
        private IFlyers _flyers;

        protected override void OnBegin()
        {
            _map = Services.Get<ITripMap>();
            _flyers = Services.Get<IFlyers>();
        }

        public override void Refresh(float deltaTime)
        {
            var scene = _map.Current;
            var flyer = _flyers.Local;
            var used = 0;
            _taken.Clear();
            if (scene != null && flyer != null)
            {
                Point(_home, TryFindHome(scene, out var home), flyer.Position, home);
                for (var i = 0; i < scene.Beacons.Count && used < _beacons.Length; i++)
                {
                    var beacon = scene.Beacons[i];
                    if (beacon.IsKnown && beacon.IsActive)
                    {
                        Point(_beacons[used++], true, flyer.Position, beacon.Position);
                    }
                }
            }
            else
            {
                SetActive(_home, false);
            }
            for (var i = used; i < _beacons.Length; i++)
            {
                SetActive(_beacons[i], false);
            }
        }

        /// <summary>The recovery corridor, or inside a wreck the gate back to where the corridor is.</summary>
        public static bool TryFindHome(MapScene scene, out Vector2 home)
        {
            if (scene.ReturnArea.HasValue)
            {
                home = scene.ReturnArea.Value.center;
                return true;
            }
            foreach (var portal in scene.Portals)
            {
                if (portal.ToSceneId == SceneIds.Belt)
                {
                    home = portal.Area.center;
                    return true;
                }
            }
            home = default;
            return false;
        }

        private void Point(EdgeArrow arrow, bool hasTarget, Vector2 from, Vector2 to)
        {
            var isShown = hasTarget && ScreenAnchor.TryProject(_area, to, 0f, out var local)
                && arrow.TryPlace(_area.rect, Settings.EdgeMargin, Settings.EdgeArrowGap, _taken, local);
            SetActive(arrow, isShown);
            if (isShown)
            {
                arrow.ShowDistance(Text, Mathf.RoundToInt(Vector2.Distance(from, to)));
            }
        }
    }
}

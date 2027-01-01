using System.Collections.Generic;
using Novent.Core;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.UI.Theme;
using UnityEngine;

namespace Novent.UI.Hud
{
    /// <summary>Names the area on entering it.</summary>
    public sealed class ZonePart : HudPart
    {
        [SerializeField] private ThemedText _name;

        private ITripMap _map;
        private IFlyers _flyers;
        private IExpedition _expedition;
        private Shown<string> _zoneId;
        private float _left;

        protected override void OnBegin()
        {
            _map = Services.Get<ITripMap>();
            _flyers = Services.Get<IFlyers>();
            _expedition = Services.Get<IExpedition>();
            _zoneId.Forget();
            _left = 0f;
        }

        public override void Refresh(float deltaTime)
        {
            // Home ahead of the crew: the banner says so until the trip ends.
            if (_flyers.Local is { } local && _expedition.IsHome(local.Owner))
            {
                if (_zoneId.Changes("home"))
                {
                    _name.Set(Text.Get("expedition.home-waiting"));
                }
                _left = 0f;
                SetActive(_name, true);
                return;
            }
            var zone = Find(_map.Current, _flyers.Local);
            if (zone != null && _zoneId.Changes(zone.Id))
            {
                _name.Set(Text.Get("map.zone." + zone.Id));
                _left = Settings.ZoneNameSeconds;
            }
            _left -= deltaTime;
            SetActive(_name, _left > 0f);
        }

        private static MapZone Find(MapScene scene, IFlyer flyer)
        {
            if (scene == null || flyer == null)
            {
                return null;
            }
            for (var i = 0; i < scene.Zones.Count; i++)
            {
                if (Contains(scene.Zones[i].Outline, flyer.Position))
                {
                    return scene.Zones[i];
                }
            }
            return null;
        }

        /// <summary>Even-odd test; a point on the outline may count either way.</summary>
        public static bool Contains(IReadOnlyList<Vector2> outline, Vector2 point)
        {
            var isInside = false;
            for (int i = 0, j = outline.Count - 1; i < outline.Count; j = i++)
            {
                var a = outline[i];
                var b = outline[j];
                if (a.y > point.y != b.y > point.y
                    && point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x)
                {
                    isInside = !isInside;
                }
            }
            return isInside;
        }
    }
}

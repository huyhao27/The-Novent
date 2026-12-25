using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Looks;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// The named zones of the belt. The content holds no outlines of them, only their light: a place belongs
    /// to the zone whose anchor or lamp is nearest.
    /// </summary>
    public sealed class BeltZones
    {
        private const string Prefix = "VG";
        private const float Percent = 0.01f;

        private readonly List<Zone> _zones = new();
        private int _nearest;
        private float _second;

        /// <param name="tints">SpaceZoneTint.csv; its rows are in the order of the zone numbers.</param>
        public BeltZones(SceneLightTable lights, IReadOnlyList<ITableRow> tints)
        {
            foreach (var scene in lights.All)
            {
                if (!scene.Id.StartsWith(Prefix, StringComparison.Ordinal) || !scene.HasAnchor)
                {
                    continue;
                }

                var zone = new Zone { Light = scene, Sites = new Vector2[scene.Sources.Count + 1] };
                zone.Sites[0] = scene.Anchor;
                for (var i = 0; i < scene.Sources.Count; i++)
                {
                    zone.Sites[i + 1] = scene.Sources[i].Position;
                }

                if (_zones.Count < tints.Count)
                {
                    zone.Tint = HexColor.Parse(tints[_zones.Count].Text("TintColor"), Color.black);
                    zone.TintShare = tints[_zones.Count].Float("TintPercent") * Percent;
                }

                _zones.Add(zone);
            }
        }

        /// <summary>Null when there are no zones.</summary>
        public SceneLightDef LightAt(Vector2 position)
        {
            Measure(position);
            return _nearest < 0 ? null : _zones[_nearest].Light;
        }

        /// <summary>Blends the zone's colour in; across a border it changes over the given width.</summary>
        public void Tint(ref SpaceMood mood, Vector2 position, float borderWidth)
        {
            Measure(position);
            for (var i = 0; i < _zones.Count; i++)
            {
                // Half the difference of two distances is how far the border between them is.
                var rival = i == _nearest ? _second : _zones[_nearest].Distance;
                var inside = (rival - _zones[i].Distance) / 2f;
                var share = Mathf.Clamp01(0.5f + inside / borderWidth) * _zones[i].TintShare;
                mood.SkyTop = Color.Lerp(mood.SkyTop, _zones[i].Tint, share);
                mood.SkyBottom = Color.Lerp(mood.SkyBottom, _zones[i].Tint, share);
            }
        }

        private void Measure(Vector2 position)
        {
            _nearest = -1;
            var best = float.PositiveInfinity;
            _second = float.PositiveInfinity;
            for (var i = 0; i < _zones.Count; i++)
            {
                var distance = _zones[i].DistanceTo(position);
                _zones[i].Distance = distance;
                if (distance < best)
                {
                    _second = best;
                    best = distance;
                    _nearest = i;
                }
                else
                {
                    _second = Mathf.Min(_second, distance);
                }
            }
        }

        private sealed class Zone
        {
            public SceneLightDef Light;
            public Vector2[] Sites;
            public Color Tint;
            public float TintShare;
            public float Distance;

            public float DistanceTo(Vector2 position)
            {
                var best = float.PositiveInfinity;
                foreach (var site in Sites)
                {
                    best = Mathf.Min(best, (site - position).sqrMagnitude);
                }

                return Mathf.Sqrt(best);
            }
        }
    }
}

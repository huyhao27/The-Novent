using System.Collections.Generic;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>The mood of space around the camera this frame.</summary>
    public sealed class SpaceState
    {
        private readonly SpaceMoodTable _moods;
        private readonly BackdropSettings _settings;
        private SpaceMood _mood;

        public SpaceState(
            IReadOnlyList<ITableRow> moods, IReadOnlyList<ITableRow> tints, SceneLightTable lights, BackdropSettings settings)
        {
            _moods = new SpaceMoodTable(moods);
            Zones = new BeltZones(lights, tints);
            _settings = settings;
        }

        public BeltZones Zones { get; }

        /// <summary>Ember's airlock. Kept for the whole trip: coming out of Cinder starts elsewhere.</summary>
        public Vector2 Home { get; set; }

        public ref readonly SpaceMood Mood => ref _mood;

        public void Update(Vector2 focus, IViewComfort comfort)
        {
            _mood = _moods.At((focus - Home).magnitude);
            Zones.Tint(ref _mood, focus, _settings.ZoneBorder);
            _mood.DustBack *= comfort.DustShare;
            _mood.DustMid *= comfort.DustShare;
            _mood.DustFront = Mathf.Min(_settings.MaxFrontDust, _mood.DustFront * comfort.DustShare);
        }

        public bool IsMooring(Vector2 place)
        {
            return (place - Home).sqrMagnitude < _settings.MooringRadius * _settings.MooringRadius;
        }

        /// <summary>Darkness 0–1 over a thing standing here. It depends on the thing's place, so it never changes while passing by.</summary>
        public float SceneryDarkAt(Vector2 place)
        {
            return Mathf.Floor(_moods.At((place - Home).magnitude).SceneryDark * 10f + 0.5f) / 10f;
        }
    }
}

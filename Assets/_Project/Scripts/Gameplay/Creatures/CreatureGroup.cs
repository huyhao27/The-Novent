using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>Animals of one site: they swim in formation, keep apart and warn each other.</summary>
    public sealed class CreatureGroup
    {
        private readonly List<Creature> _members = new();

        public CreatureGroup(string id, CreatureSpecies species, Vector2 anchor)
        {
            Id = id;
            Species = species;
            Anchor = anchor;
        }

        public string Id { get; }

        public CreatureSpecies Species { get; }

        public Vector2 Anchor { get; }

        public IReadOnlyList<Creature> Members => _members;

        /// <summary>Set for animals that may not leave a room (called by the boss).</summary>
        public Rect? Confinement { get; set; }

        public void Add(Creature creature)
        {
            _members.Add(creature);
        }

        public void Remove(Creature creature)
        {
            _members.Remove(creature);
        }

        /// <summary>The first calm member leads; the others get a place behind it.</summary>
        public void UpdateFormation()
        {
            Creature leader = null;
            var rank = 0;
            for (var i = 0; i < _members.Count; i++)
            {
                var member = _members[i];
                var isSwimming = !member.IsCaptureLessonTarget && !member.IsAsleep
                    && member.Mode == CreatureMode.Calm && member.IsFree && !member.Attacks.Run.IsRunning;
                if (!isSwimming || leader == null)
                {
                    member.Follow(null, 0);
                    leader = isSwimming ? member : leader;
                    continue;
                }
                member.Follow(leader, ++rank);
            }
        }

        /// <summary>Pushes overlapping members apart, except stunned, attacking and sleeping ones.</summary>
        public void KeepApart(IMapGeometry geometry, IMapGeometry freeGeometry)
        {
            var spacing = Species.Definition.Population.SeparationDistance;
            for (var i = 0; i < _members.Count; i++)
            {
                for (var j = i + 1; j < _members.Count; j++)
                {
                    var a = _members[i];
                    var b = _members[j];
                    if (!a.CanBePushed || !b.CanBePushed)
                    {
                        continue;
                    }
                    var offset = b.Body.Position - a.Body.Position;
                    var distance = offset.magnitude;
                    var overlap = Mathf.Max(a.Body.Radius + b.Body.Radius, spacing) - distance;
                    if (overlap <= 0f)
                    {
                        continue;
                    }
                    var push = (distance > 1e-6f ? offset / distance : Vector2.right) * (overlap * 0.5f);
                    a.Body.Position = (a.Holder.HasValue ? geometry : freeGeometry).Slide(a.Body.Position, -push, a.Body.Radius);
                    b.Body.Position = (b.Holder.HasValue ? geometry : freeGeometry).Slide(b.Body.Position, push, b.Body.Radius);
                }
            }
        }
    }
}

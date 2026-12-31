using Novent.Gameplay.Shared.Creatures;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>The boss' body or one of its anchors, as a target like any other creature.</summary>
    public sealed class BossPart : ICreature
    {
        public BossPart(string id, string speciesId, string sceneId, CreatureBody body, float hitRadius, float hp)
        {
            Id = id;
            SpeciesId = speciesId;
            SceneId = sceneId;
            Body = body;
            HitRadius = hitRadius;
            Hp = hp;
            MaxHp = hp;
        }

        public string Id { get; }

        public string SpeciesId { get; }

        public string SceneId { get; }

        public CreatureBody Body { get; }

        public AttackRun Run { get; } = new();

        public Vector2 Position => Body.Position;

        public Vector2 PreviousPosition => Body.PreviousPosition;

        public Vector2 Facing => Body.Facing;

        public float HitRadius { get; set; }

        public Vector2? HitSegmentEnd { get; set; }

        public float Hp { get; private set; }

        public float MaxHp { get; private set; }

        public int WeightGrams => 0;

        /// <summary>What it does when it is not attacking.</summary>
        public CreatureMood BaseMood { get; set; }

        public CreatureMood Mood => Run.Phase switch
        {
            _ when Hp <= 0f => CreatureMood.Dead,
            AttackPhase.Telegraph => CreatureMood.Telegraphing,
            AttackPhase.Active => CreatureMood.Attacking,
            AttackPhase.Recovery => CreatureMood.Recovering,
            _ => BaseMood
        };

        public float StasisRemaining => 0f;

        public bool IsTargetable => Hp > 0f && !IsShielded;

        /// <summary>Stops shots without being hurt by them.</summary>
        public bool IsShielded { get; set; }

        public AttackView? Attack => Run.ToView(Body);

        /// <summary>More players, tougher boss; only before the first hit.</summary>
        public void ScaleHp(float factor)
        {
            MaxHp *= factor;
            Hp = MaxHp;
        }

        /// <summary>Returns the HP really lost.</summary>
        public float TakeDamage(float amount)
        {
            var before = Hp;
            Hp = Mathf.Max(0f, Hp - amount);
            return before - Hp;
        }
    }
}

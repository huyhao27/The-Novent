using Novent.Gameplay.Shared.Creatures;
using UnityEngine;

namespace Novent.Tests.Gameplay.Audio
{
    internal sealed class FakeCreature : ICreature
    {
        public string Id { get; set; } = "c1";

        public string SpeciesId { get; set; }

        public string SceneId => "belt";

        public Vector2 Position { get; set; }

        public Vector2 PreviousPosition => Position;

        public Vector2 Facing => Vector2.right;

        public float HitRadius => 0.5f;

        public float Hp { get; set; } = 10f;

        public float MaxHp => 10f;

        public int WeightGrams => 100;

        public CreatureMood Mood { get; set; }

        public float StasisRemaining => 0f;

        public bool IsTargetable => true;

        public AttackView? Attack { get; set; }
    }
}

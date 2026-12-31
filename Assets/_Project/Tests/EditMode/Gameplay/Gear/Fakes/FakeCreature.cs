using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Tests.Gameplay.Gear.Fakes
{
    public sealed class FakeCreature : ICreature
    {
        public FakeCreature(string id, string speciesId, Vector2 position, float hp, float maxHp)
        {
            Id = id;
            SpeciesId = speciesId;
            Position = position;
            Hp = hp;
            MaxHp = maxHp;
        }

        public string Id { get; }
        public string SpeciesId { get; }
        public string SceneId => SceneIds.Belt;
        public Vector2 Position { get; set; }
        public Vector2 PreviousPosition => Position;
        public Vector2 Facing => Vector2.right;
        public float HitRadius { get; set; } = 0.4f;
        public Vector2? HitSegmentEnd { get; set; }
        public float Hp { get; set; }
        public float MaxHp { get; }
        public int WeightGrams { get; set; } = 1250;
        public CreatureMood Mood { get; set; }
        public float StasisRemaining { get; set; }
        public bool IsTargetable { get; set; } = true;
        public AttackView? Attack => null;
    }
}

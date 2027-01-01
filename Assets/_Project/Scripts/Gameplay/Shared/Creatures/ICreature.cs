using UnityEngine;

namespace Novent.Gameplay.Shared.Creatures
{
    /// <summary>A living target: a Driftlife, or a part of the boss.</summary>
    public interface ICreature
    {
        string Id { get; }

        string SpeciesId { get; }

        string SceneId { get; }

        Vector2 Position { get; }

        Vector2 PreviousPosition { get; }

        Vector2 Facing { get; }

        float HitRadius { get; }

        /// <summary>Other endpoint of a tentacle hitbox. Null for a circular target.</summary>
        Vector2? HitSegmentEnd => null;

        float Hp { get; }

        float MaxHp { get; }

        int WeightGrams { get; }

        CreatureMood Mood { get; }

        /// <summary>In alert or pursuit, independently of the current pose.</summary>
        bool IsPursuing => Mood is CreatureMood.Alert or CreatureMood.Chasing;

        /// <summary>Seconds of stasis left; 0 = moving freely.</summary>
        float StasisRemaining { get; }

        /// <summary>False while a part is shielded or the animal is gone.</summary>
        bool IsTargetable { get; }

        /// <summary>The attack being wound up or done now, for its warning shape; null = none.</summary>
        AttackView? Attack { get; }
    }
}

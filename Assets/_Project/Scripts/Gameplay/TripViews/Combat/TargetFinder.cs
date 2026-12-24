using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Where the thing with an id is drawn: an animal, a boss part or a node.</summary>
    public sealed class TargetFinder
    {
        private const float NodeRadius = 0.5f;

        private readonly TripContracts _game;

        public TargetFinder(TripContracts game)
        {
            _game = game;
        }

        public bool TryFind(string id, out Vector2 position, out float radius)
        {
            position = default;
            radius = NodeRadius;
            if (string.IsNullOrEmpty(id))
            {
                return false;
            }
            if (_game.Creatures.TryGet(id, out var creature))
            {
                position = Vector2.LerpUnclamped(
                    creature.PreviousPosition, creature.Position, _game.Simulation.InterpolationAlpha);
                radius = creature.HitRadius;
                return true;
            }
            if (_game.Map.TryFindNode(id, out var node))
            {
                position = node.Position;
                return true;
            }
            return false;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>One animal's way to its goal: straight when nothing is in between, along a found path otherwise.</summary>
    public sealed class CreaturePath
    {
        private const int UsualLength = 48;

        // From the goal back, so passing a point removes the last one.
        private readonly List<Vector2> _points = new(UsualLength);
        private Vector2 _goal;

        public void Clear()
        {
            _points.Clear();
        }

        /// <summary>Looks whether the way is still the right one and finds another when it is not.</summary>
        /// <param name="isStuck">The way it follows does not work: try another.</param>
        public void Update(CreatureNavigation navigation, Vector2 position, Vector2 goal, float radius, bool isStuck)
        {
            if (navigation.Water.IsClear(position, goal, radius))
            {
                _points.Clear();
                return;
            }
            if (_points.Count == 0 || isStuck || Vector2.Distance(goal, _goal) > navigation.Settings.GoalShift)
            {
                navigation.Finder.Find(position, goal, radius, _points, isStuck);
                _goal = goal;
            }
            while (_points.Count > 1 && navigation.Water.IsClear(position, _points[_points.Count - 2], radius))
            {
                DropFirst();
            }
        }

        /// <summary>Where to swim now.</summary>
        public Vector2 Next(Vector2 position, Vector2 goal, float arrival)
        {
            while (_points.Count > 1 && Vector2.Distance(position, _points[_points.Count - 1]) < arrival)
            {
                DropFirst();
            }
            return _points.Count > 0 ? _points[_points.Count - 1] : goal;
        }

        private void DropFirst()
        {
            _points.RemoveAt(_points.Count - 1);
        }
    }
}

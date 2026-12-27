using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>
    /// A* over the 1 u cells of one space, shared by everyone living in it. All working memory is allocated once,
    /// so a search costs no garbage.
    /// </summary>
    public sealed class PathFinder
    {
        private const float DiagonalStep = 1.41421356f;

        // Just over half a cell's diagonal: the cell the goal is in, or the one beside it when the goal is on an edge.
        private const float GoalReach = 0.8f;

        // The first four go straight, the others across a corner.
        private static readonly int[] s_stepX = { 1, -1, 0, 0, 1, 1, -1, -1 };
        private static readonly int[] s_stepZ = { 0, 0, 1, -1, 1, -1, 1, -1 };

        private const int StraightSteps = 4;
        private const int StartCells = 9;

        private readonly IMapGeometry _geometry;
        private readonly OpenWater _water;
        private readonly NavigationSettings _settings;
        private readonly List<PathGrid> _grids = new();
        private readonly bool[] _blocking;

        // Per cell; an entry counts only when its stamp is the running search's, so nothing has to be cleared.
        private int[] _seenIn = Array.Empty<int>();
        private int[] _closedIn = Array.Empty<int>();
        private int[] _oldWayIn = Array.Empty<int>();
        private float[] _cost = Array.Empty<float>();
        private int[] _previous = Array.Empty<int>();
        private int _search;

        private Entry[] _heap = Array.Empty<Entry>();
        private int _heapCount;

        public PathFinder(IMapGeometry geometry, OpenWater water, NavigationSettings settings)
        {
            _geometry = geometry;
            _water = water;
            _settings = settings;
            _blocking = new bool[geometry.Solids.Count];
            RememberSolids();
        }

        /// <summary>Allocates what searches for a body of this size need, so the first one does not stall the game.</summary>
        public void Prepare(float radius)
        {
            GridFor(radius);
        }

        /// <summary>
        /// Replaces the path by one to the goal, or to the reachable cell nearest to it. The points are
        /// listed from the goal back, so the next one to swim to is the last in the list. Leaves it empty when the
        /// body is walled in.
        /// </summary>
        /// <param name="path">The way it was on; its cells are preferred, or avoided when it got stuck there.</param>
        public void Find(Vector2 from, Vector2 goal, float radius, List<Vector2> path, bool isStuck)
        {
            ForgetIfSolidsChanged();
            var grid = GridFor(radius);
            _search++;
            _heapCount = 0;
            RememberOldWay(grid, path);
            path.Clear();
            PushStart(grid, from, goal, radius);
            var nearest = Search(grid, goal, isStuck ? _settings.StuckWayCost : _settings.SameWayCost);
            for (var cell = nearest; cell >= 0; cell = _previous[cell])
            {
                path.Add(grid.CenterOf(cell));
            }
        }

        private int Search(PathGrid grid, Vector2 goal, float oldWayCost)
        {
            var nearest = -1;
            var nearestDistance = float.PositiveInfinity;
            var closed = 0;
            while (_heapCount > 0 && closed < _settings.SearchLimit)
            {
                var cell = Pop();
                if (_closedIn[cell] == _search)
                {
                    continue;
                }
                _closedIn[cell] = _search;
                closed++;
                var distance = Vector2.Distance(grid.CenterOf(cell), goal);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearest = cell;
                }
                if (distance < GoalReach)
                {
                    break;
                }
                Expand(grid, cell, goal, oldWayCost);
            }
            return nearest;
        }

        private void Expand(PathGrid grid, int cell, Vector2 goal, float oldWayCost)
        {
            var column = cell % grid.Columns;
            var row = cell / grid.Columns;
            for (var i = 0; i < s_stepX.Length; i++)
            {
                var nextColumn = column + s_stepX[i];
                var nextRow = row + s_stepZ[i];
                var isStraight = i < StraightSteps;
                // Both cells beside a diagonal step must be open too, so corners are not cut.
                if (!grid.IsOpen(nextColumn, nextRow)
                    || (!isStraight && !(grid.IsOpen(nextColumn, row) && grid.IsOpen(column, nextRow))))
                {
                    continue;
                }
                var next = nextRow * grid.Columns + nextColumn;
                if (_closedIn[next] == _search)
                {
                    continue;
                }
                var step = isStraight ? 1f : DiagonalStep;
                var cost = _cost[cell] + step * (_oldWayIn[next] == _search ? oldWayCost : 1f);
                Offer(grid, next, cell, cost, goal);
            }
        }

        private void PushStart(PathGrid grid, Vector2 from, Vector2 goal, float radius)
        {
            var column = grid.ColumnOf(from.x);
            var row = grid.RowOf(from.y);
            for (var j = row - 1; j <= row + 1; j++)
            {
                for (var i = column - 1; i <= column + 1; i++)
                {
                    if (!grid.IsOpen(i, j))
                    {
                        continue;
                    }
                    var cell = j * grid.Columns + i;
                    var center = grid.CenterOf(cell);
                    if (_water.IsClear(from, center, radius))
                    {
                        Offer(grid, cell, -1, Vector2.Distance(from, center), goal);
                    }
                }
            }
        }

        private void Offer(PathGrid grid, int cell, int previous, float cost, Vector2 goal)
        {
            if (_seenIn[cell] == _search && cost >= _cost[cell])
            {
                return;
            }
            _seenIn[cell] = _search;
            _cost[cell] = cost;
            _previous[cell] = previous;
            // Scaled by the cheapest step there is, so the estimate never exceeds the real way.
            Push(cost + Vector2.Distance(grid.CenterOf(cell), goal) * _settings.SameWayCost, cell);
        }

        private void RememberOldWay(PathGrid grid, List<Vector2> path)
        {
            for (var i = 0; i < path.Count; i++)
            {
                _oldWayIn[grid.RowOf(path[i].y) * grid.Columns + grid.ColumnOf(path[i].x)] = _search;
            }
        }

        private PathGrid GridFor(float radius)
        {
            var clearance = radius + _settings.PathClearance;
            for (var i = 0; i < _grids.Count; i++)
            {
                if (_grids[i].Clearance == clearance)
                {
                    return _grids[i];
                }
            }
            var grid = new PathGrid(_water, _geometry.Bounds, clearance);
            _grids.Add(grid);
            if (_heap.Length == 0)
            {
                _seenIn = new int[grid.Count];
                _closedIn = new int[grid.Count];
                _oldWayIn = new int[grid.Count];
                _cost = new float[grid.Count];
                _previous = new int[grid.Count];
                _heap = new Entry[_settings.SearchLimit * s_stepX.Length + StartCells];
            }
            return grid;
        }

        private void ForgetIfSolidsChanged()
        {
            if (!RememberSolids())
            {
                return;
            }
            for (var i = 0; i < _grids.Count; i++)
            {
                _grids[i].Forget();
            }
        }

        // Asked instead of listening to events: whatever opens, closes or breaks a solid is noticed.
        private bool RememberSolids()
        {
            var isChanged = false;
            var solids = _geometry.Solids;
            for (var i = 0; i < _blocking.Length; i++)
            {
                var isBlocking = solids[i].IsBlocking;
                isChanged |= isBlocking != _blocking[i];
                _blocking[i] = isBlocking;
            }
            return isChanged;
        }

        private void Push(float estimate, int cell)
        {
            var child = _heapCount++;
            while (child > 0)
            {
                var parent = (child - 1) / 2;
                if (_heap[parent].Estimate <= estimate)
                {
                    break;
                }
                _heap[child] = _heap[parent];
                child = parent;
            }
            _heap[child] = new Entry(estimate, cell);
        }

        private int Pop()
        {
            var top = _heap[0].Cell;
            var moved = _heap[--_heapCount];
            var parent = 0;
            while (true)
            {
                var child = 2 * parent + 1;
                if (child >= _heapCount)
                {
                    break;
                }
                if (child + 1 < _heapCount && _heap[child + 1].Estimate < _heap[child].Estimate)
                {
                    child++;
                }
                if (_heap[child].Estimate >= moved.Estimate)
                {
                    break;
                }
                _heap[parent] = _heap[child];
                parent = child;
            }
            _heap[parent] = moved;
            return top;
        }

        private readonly struct Entry
        {
            public Entry(float estimate, int cell)
            {
                Estimate = estimate;
                Cell = cell;
            }

            public float Estimate { get; }

            public int Cell { get; }
        }
    }
}

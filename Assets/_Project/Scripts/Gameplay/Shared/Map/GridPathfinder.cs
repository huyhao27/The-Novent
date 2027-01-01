using System;
using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>
    /// Shortest ways to one target across a space, for bots, measurements, the way shown on the
    /// station floor and the short way round a corner.
    /// Doors count as they are when it is built: build a new one after a door opens.
    /// </summary>
    public sealed class GridPathfinder
    {
        // Sixteen headings keep a path within 3 % of the straight distance.
        private static readonly int[] s_stepX = { 1, -1, 0, 0, 1, 1, -1, -1, 1, 2, -1, -2, 1, 2, -1, -2 };
        private static readonly int[] s_stepZ = { 0, 0, 1, -1, 1, -1, 1, -1, 2, 1, 2, 1, -2, -1, -2, -1 };

        private const int SearchRings = 4;

        private readonly WalkGrid _grid;
        private readonly float[] _distance;
        private readonly List<Entry> _heap = new();
        private Vector2 _end;

        public GridPathfinder(IMapGeometry geometry, float bodyRadius, float cellSize = 0.5f)
        {
            Rect bounds = geometry.Bounds;
            _grid = new WalkGrid(bounds.xMin, bounds.yMin, bounds.xMax, bounds.yMax, cellSize, bodyRadius);
            if (geometry is MapGeometry map && map.Boundary != null)
            {
                _grid.BlockOutside(map.Boundary);
            }

            foreach (MapSolid solid in geometry.Solids)
            {
                if (solid.IsBlocking)
                {
                    _grid.Block(SolidShape.Of(solid));
                }
            }

            _distance = new float[_grid.Count];
            Clear();
        }

        /// <summary>Measures the space from the target. False when the target is walled in.</summary>
        /// <param name="furthest">Ways longer than this are not looked for, u.</param>
        public bool SetTarget(Vector2 target, float furthest = float.PositiveInfinity)
        {
            Clear();
            if (!TryNearestOpen(target, out int start))
            {
                return false;
            }

            bool isOpen = _grid.IsOpen(_grid.ColumnOf(target.x), _grid.RowOf(target.y));
            _end = isOpen ? target : CenterOf(start);
            _distance[start] = 0f;
            Push(0f, start);
            while (_heap.Count > 0)
            {
                Entry entry = Pop();
                if (entry.Distance > furthest)
                {
                    break;
                }
                if (entry.Distance > _distance[entry.Cell])
                {
                    continue;
                }

                int column = entry.Cell % _grid.Columns;
                int row = entry.Cell / _grid.Columns;
                for (int k = 0; k < s_stepX.Length; k++)
                {
                    if (!CanStep(column, row, s_stepX[k], s_stepZ[k]))
                    {
                        continue;
                    }

                    int next = (row + s_stepZ[k]) * _grid.Columns + column + s_stepX[k];
                    float distance = entry.Distance + StepLength(k);
                    if (distance < _distance[next])
                    {
                        _distance[next] = distance;
                        Push(distance, next);
                    }
                }
            }

            return true;
        }

        /// <summary>Way left to the target in u; infinity when there is none.</summary>
        public float DistanceFrom(Vector2 position)
        {
            return TryNearestReached(position, out int cell) ? _distance[cell] : float.PositiveInfinity;
        }

        /// <summary>Unit direction to fly from a position; false at the target or without a way.</summary>
        public bool TryGetDirection(Vector2 position, out Vector2 direction)
        {
            direction = Vector2.zero;
            if (!TryNearestReached(position, out int cell))
            {
                return false;
            }

            bool isInCell = _grid.ColumnOf(position.x) == cell % _grid.Columns && _grid.RowOf(position.y) == cell / _grid.Columns;
            if (isInCell && !TryNext(cell, out cell))
            {
                return false;
            }

            direction = (CenterOf(cell) - position).normalized;
            return direction != Vector2.zero;
        }

        /// <summary>Fills the points from a position to the target, or to the nearest place a body fits; false when there is no way.</summary>
        public bool TryGetPath(Vector2 position, List<Vector2> path)
        {
            path.Clear();
            if (!TryNearestReached(position, out int cell))
            {
                return false;
            }

            do
            {
                path.Add(CenterOf(cell));
            }
            while (TryNext(cell, out cell));

            path[path.Count - 1] = _end;
            return true;
        }

        private bool TryNext(int cell, out int next)
        {
            int column = cell % _grid.Columns;
            int row = cell / _grid.Columns;
            next = cell;
            float best = float.PositiveInfinity;
            for (int k = 0; k < s_stepX.Length; k++)
            {
                if (!CanStep(column, row, s_stepX[k], s_stepZ[k]))
                {
                    continue;
                }

                int candidate = (row + s_stepZ[k]) * _grid.Columns + column + s_stepX[k];
                float total = _distance[candidate] + StepLength(k);
                if (_distance[candidate] < _distance[cell] && total < best)
                {
                    best = total;
                    next = candidate;
                }
            }

            return next != cell;
        }

        // Every cell a slanted step brushes must be open too, so corners are not cut.
        private bool CanStep(int column, int row, int stepX, int stepZ)
        {
            if (!_grid.IsOpen(column + stepX, row + stepZ))
            {
                return false;
            }

            if (stepX == 0 || stepZ == 0)
            {
                return true;
            }

            if (Math.Abs(stepX) == 2)
            {
                return _grid.IsOpen(column + stepX / 2, row) && _grid.IsOpen(column + stepX / 2, row + stepZ);
            }

            if (Math.Abs(stepZ) == 2)
            {
                return _grid.IsOpen(column, row + stepZ / 2) && _grid.IsOpen(column + stepX, row + stepZ / 2);
            }

            return _grid.IsOpen(column + stepX, row) && _grid.IsOpen(column, row + stepZ);
        }

        private float StepLength(int step)
        {
            return (float)(_grid.CellSize * Math.Sqrt(s_stepX[step] * s_stepX[step] + s_stepZ[step] * s_stepZ[step]));
        }

        private Vector2 CenterOf(int cell)
        {
            return new Vector2((float)_grid.CenterX(cell % _grid.Columns), (float)_grid.CenterZ(cell / _grid.Columns));
        }

        private bool TryNearestOpen(Vector2 position, out int cell)
        {
            return TryNearest(position, false, out cell);
        }

        private bool TryNearestReached(Vector2 position, out int cell)
        {
            return TryNearest(position, true, out cell);
        }

        // A body may rest closer to a wall than any cell centre allows, so look a few cells around it.
        private bool TryNearest(Vector2 position, bool isReached, out int cell)
        {
            cell = -1;
            int column = _grid.ColumnOf(position.x);
            int row = _grid.RowOf(position.y);
            float best = float.PositiveInfinity;
            for (int ring = 0; ring <= SearchRings && cell < 0; ring++)
            {
                for (int j = row - ring; j <= row + ring; j++)
                {
                    for (int i = column - ring; i <= column + ring; i++)
                    {
                        int candidate = j * _grid.Columns + i;
                        if (!_grid.IsOpen(i, j) || (isReached && float.IsPositiveInfinity(_distance[candidate])))
                        {
                            continue;
                        }

                        float distance = (CenterOf(candidate) - position).sqrMagnitude;
                        if (distance < best)
                        {
                            best = distance;
                            cell = candidate;
                        }
                    }
                }
            }

            return cell >= 0;
        }

        private void Clear()
        {
            _heap.Clear();
            for (int i = 0; i < _distance.Length; i++)
            {
                _distance[i] = float.PositiveInfinity;
            }
        }

        private void Push(float distance, int cell)
        {
            var entry = new Entry(distance, cell);
            int child = _heap.Count;
            _heap.Add(entry);
            while (child > 0)
            {
                int parent = (child - 1) / 2;
                if (_heap[parent].Distance <= distance)
                {
                    break;
                }

                _heap[child] = _heap[parent];
                child = parent;
            }

            _heap[child] = entry;
        }

        private Entry Pop()
        {
            Entry top = _heap[0];
            int last = _heap.Count - 1;
            Entry moved = _heap[last];
            _heap.RemoveAt(last);
            if (last == 0)
            {
                return top;
            }

            int parent = 0;
            while (true)
            {
                int child = 2 * parent + 1;
                if (child >= last)
                {
                    break;
                }

                if (child + 1 < last && _heap[child + 1].Distance < _heap[child].Distance)
                {
                    child++;
                }

                if (_heap[child].Distance >= moved.Distance)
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
            public Entry(float distance, int cell)
            {
                Distance = distance;
                Cell = cell;
            }

            public float Distance { get; }

            public int Cell { get; }
        }
    }
}

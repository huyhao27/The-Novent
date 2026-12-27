using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Decides when a school passes behind the belt and where one can see it through the holes of the floor.</summary>
    public sealed class DeepSchools
    {
        public const int MostAnimals = 24;

        private const float RetrySeconds = 1f;
        private const float CalmPace = 0.35f;
        // Pauses are drawn from half the range; schools come later near Ember.
        private const float PauseSpread = 0.5f;
        private static readonly float[] s_pauseStart = { 0.5f, 0.25f, 0f };
        // Rows a school may take, as shares of the picture's height, above the middle positive.
        private const int Rows = 12;
        private const float LowestRow = -0.23f;
        private const float HighestRow = 0.33f;
        private const float GoodRow = 0.85f;
        private const float RowStep = 0.5f;
        private const float EnoughHole = 2.5f;
        private const float FrontRowInset = 0.3f;
        // Shares of the picture hidden by its edges and by the panels of the HUD.
        private const float Edge = 0.03f;
        private const float TopEdge = 0.055f;
        private const float HudBottom = 0.72f;
        private static readonly Vector2 s_hudLeft = new Vector2(0.25f, 0.6f);
        private static readonly Vector2 s_hudRight = new Vector2(0.79f, 0.27f);

        private readonly DeepSwimmer[] _kinds;
        private readonly float[] _next;
        private readonly List<DeepSchool> _schools = new();
        private readonly Stack<DeepSchool> _idle = new();
        private readonly DrawnShares _random = new(132);
        private readonly float[] _scores = new float[Rows];
        private float _time;
        private bool _hadNear;

        public DeepSchools(DeepSwimmer[] kinds)
        {
            _kinds = kinds;
            _next = new float[kinds.Length];
            Clear();
        }

        public IReadOnlyList<DeepSchool> Schools => _schools;

        public void Clear()
        {
            for (var i = _schools.Count - 1; i >= 0; i--)
            {
                Remove(i);
            }

            _time = 0f;
            _hadNear = false;
            for (var i = 0; i < _kinds.Length; i++)
            {
                _next[i] = _kinds[i].FirstAfter;
            }
        }

        public void Step(in DeepScene scene, float deltaTime)
        {
            _time += deltaTime;
            for (var i = _schools.Count - 1; i >= 0; i--)
            {
                _schools[i].Step(deltaTime);
                if (_schools[i].IsOver(scene.Focus))
                {
                    Remove(i);
                }
            }

            for (var kind = 0; kind < _kinds.Length && !scene.IsBusy; kind++)
            {
                var swimmer = _kinds[kind];
                if (_time < _next[kind] || CountOf(kind) >= swimmer.MostSchools)
                {
                    continue;
                }

                var counts = swimmer.CountsIn(scene.Area);
                if (TrySend(kind, swimmer.SpeciesId, _random.Between(counts.x, counts.y), swimmer.Size, swimmer.Speed, scene))
                {
                    var start = swimmer.IsInFront ? 0f : s_pauseStart[Mathf.Clamp(scene.Area, 0, s_pauseStart.Length - 1)];
                    var spread = swimmer.IsInFront ? 1f : PauseSpread;
                    _next[kind] = _time + Mathf.Lerp(swimmer.Pause.x, swimmer.Pause.y, start + spread * _random.Next());
                }
                else
                {
                    _next[kind] = _time + RetrySeconds;
                }
            }
        }

        /// <returns>False when there is no room or no hole to see it through.</returns>
        public bool TrySend(int kind, string speciesId, int count, float size, float speed, in DeepScene scene)
        {
            var share = scene.IsCalm ? Mathf.Min(0.5f, scene.Share) : scene.Share;
            count = Mathf.Min(Mathf.FloorToInt(MostAnimals * share) - AnimalCount(), Mathf.Max(1, Mathf.RoundToInt(count * share)));
            var halfWay = scene.HalfView.x + size;
            float row;
            if (count <= 0)
            {
                return false;
            }

            if (_kinds[kind].IsInFront)
            {
                row = (_random.Next() < 0.5f ? 1f : -1f) * (scene.HalfView.y - FrontRowInset);
            }
            else if (!TryFindRow(scene, halfWay, _kinds[kind].MostSchools > 1 ? EnoughHole : EnoughHole / 2f, out row))
            {
                return false;
            }

            var school = _idle.Count > 0 ? _idle.Pop() : new DeepSchool();
            var isNear = kind == 0;
            school.Begin(kind, speciesId, count, size, scene.IsCalm ? speed * CalmPace : speed, halfWay, row, scene.Focus,
                isNear && !_hadNear, _random);
            _hadNear |= isNear;
            _schools.Add(school);
            return true;
        }

        /// <summary>Where the middle of a school's way shows now, u on screen.</summary>
        public Vector2 OriginOf(DeepSchool school, Vector2 focus)
        {
            return IsoView.ToScreen(school.BornAt - focus) * _kinds[school.Kind].Parallax;
        }

        /// <summary>Something loud happened: the near schools around it burst apart.</summary>
        /// <param name="screen">u from the middle of the picture.</param>
        public void Scatter(Vector2 screen, Vector2 focus, float radius)
        {
            foreach (var school in _schools)
            {
                var origin = OriginOf(school, focus);
                for (var i = 0; i < school.Count && school.Kind == 0; i++)
                {
                    if ((school.PlaceOf(i, origin) - screen).sqrMagnitude < radius * radius)
                    {
                        school.Scatter();
                        break;
                    }
                }
            }
        }

        private int CountOf(int kind)
        {
            var count = 0;
            foreach (var school in _schools)
            {
                count += school.Kind == kind && school.SpeciesId == _kinds[kind].SpeciesId ? 1 : 0;
            }

            return count;
        }

        private int AnimalCount()
        {
            var count = 0;
            foreach (var school in _schools)
            {
                count += school.Count;
            }

            return count;
        }

        // One of the rows that run over the most open space; space in the middle of the picture counts most.
        private bool TryFindRow(in DeepScene scene, float halfWay, float enough, out float row)
        {
            var best = 0f;
            for (var i = 0; i < Rows; i++)
            {
                _scores[i] = 0f;
                for (var along = -halfWay; along <= halfWay; along += RowStep)
                {
                    _scores[i] += RowStep * OpenShare(scene, new Vector2(along, RowAt(i, scene) + DeepSchool.WaveAt(along, 0f)));
                }

                best = Mathf.Max(best, _scores[i]);
            }

            row = 0f;
            if (best < enough)
            {
                return false;
            }

            var good = 0;
            for (var i = 0; i < Rows; i++)
            {
                good += _scores[i] >= best * GoodRow ? 1 : 0;
            }

            var pick = _random.Between(1, good);
            for (var i = 0; i < Rows; i++)
            {
                if (_scores[i] >= best * GoodRow && --pick == 0)
                {
                    row = RowAt(i, scene);
                }
            }

            return true;
        }

        private static float RowAt(int index, in DeepScene scene)
        {
            return Mathf.Lerp(HighestRow, LowestRow, index / (Rows - 1f)) * scene.HalfView.y * 2f;
        }

        private static float OpenShare(in DeepScene scene, Vector2 place)
        {
            // From the top left corner, 0–1.
            var x = 0.5f + place.x / (scene.HalfView.x * 2f);
            var y = 0.5f - place.y / (scene.HalfView.y * 2f);
            var isCovered = x < Edge || x > 1f - Edge || y < TopEdge || y > HudBottom ||
                (x < s_hudLeft.x && y > s_hudLeft.y) || (x > s_hudRight.x && y < s_hudRight.y);
            return isCovered || scene.Gaps.HasFloorAt(IsoView.ToScreen(scene.Focus) + place)
                ? 0f
                : Mathf.Max(0.2f, 1f - place.magnitude / scene.HalfView.x);
        }

        private void Remove(int index)
        {
            _idle.Push(_schools[index]);
            _schools.RemoveAt(index);
        }
    }
}

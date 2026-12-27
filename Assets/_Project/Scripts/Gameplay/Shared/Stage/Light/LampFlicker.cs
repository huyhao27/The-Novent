using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Looks;
using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>
    /// How bright every lamp of the picture is this frame. Only the nearest few of a kind move, flashes are asked
    /// first, and a refused change leaves the lamp at its idle level.
    /// </summary>
    public sealed class LampFlicker
    {
        // A lamp further out than this, plus its own reach, does not light the picture.
        private const float Reach = 11f;

        private static readonly int s_kinds = Enum.GetValues(typeof(LightFlickerKind)).Length;
        private static readonly Comparison<Lamp> s_order = Compare;

        private readonly List<Lamp> _lamps = new();
        private readonly Dictionary<LightSourceDef, float> _levels = new();
        private readonly Dictionary<LightSourceDef, int> _bursts = new();
        private readonly int[] _moving = new int[s_kinds];

        public FlickerLimit Limit { get; } = new();

        /// <summary>Lamps whose burst begins now.</summary>
        public List<LightSourceDef> Bursting { get; } = new();

        public void Begin()
        {
            _lamps.Clear();
        }

        /// <param name="position">Where it shows, which is not its place on the map for a lamp of a far layer.</param>
        public void Add(LightSourceDef lamp, Vector2 position, Vector2 focus)
        {
            _lamps.Add(new Lamp { Def = lamp, Distance = (position - focus).magnitude });
        }

        /// <param name="night">0 by day, 1 at full night.</param>
        public void Run(float time, float night, bool isCalm)
        {
            Array.Clear(_moving, 0, _moving.Length);
            _levels.Clear();
            Bursting.Clear();
            _lamps.Sort(s_order);
            foreach (var lamp in _lamps)
            {
                _levels[lamp.Def] = Moves(lamp, isCalm) ? LevelOf(lamp.Def, time, night) : FlickerMath.Steady(lamp.Def.Flicker);
            }
        }

        public float LevelOf(LightSourceDef lamp)
        {
            return _levels.TryGetValue(lamp, out var level) ? level : FlickerMath.Steady(lamp.Flicker);
        }

        public void Clear()
        {
            _lamps.Clear();
            _levels.Clear();
            _bursts.Clear();
            Bursting.Clear();
            Limit.Clear();
        }

        private static int Compare(Lamp one, Lamp other)
        {
            var isFlash = one.Def.Flicker.IsFlash;
            return isFlash != other.Def.Flicker.IsFlash ? (isFlash ? -1 : 1) : one.Distance.CompareTo(other.Distance);
        }

        private bool Moves(in Lamp lamp, bool isCalm)
        {
            var flicker = lamp.Def.Flicker;
            if (isCalm || lamp.Distance >= Reach + lamp.Def.Radius)
            {
                return false;
            }

            return ++_moving[(int)flicker.Kind] <= flicker.MaxOnScreen || flicker.MaxOnScreen <= 0;
        }

        private float LevelOf(LightSourceDef lamp, float time, float night)
        {
            var state = FlickerMath.At(lamp.Flicker, lamp.Seed, lamp.IsMain, lamp.Radius, night, time);
            if (state.IsChange && !Limit.Allows(lamp, LampChange.Flicker, state.Beat, state.Step, time))
            {
                return state.IdleLevel;
            }

            var burst = FlickerMath.BurstOf(lamp.Flicker, state);
            if (burst != FlickerMath.NoBurst && (!_bursts.TryGetValue(lamp, out var last) || last != burst))
            {
                _bursts[lamp] = burst;
                Bursting.Add(lamp);
            }

            return state.Level;
        }

        private struct Lamp
        {
            public LightSourceDef Def;
            public float Distance;
        }
    }
}

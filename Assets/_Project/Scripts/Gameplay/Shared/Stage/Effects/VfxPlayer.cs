using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>
    /// Plays the rows of VfxProfile.csv: a view says what happened and where, the table says how it looks.
    /// A fixed block of memory; when it is full the oldest bit makes room.
    /// </summary>
    public sealed class VfxPlayer
    {
        public const int Capacity = 300;
        public const int MaxLights = 8;

        private const float FadeShare = 0.3f;
        private const float BitHalo = 0.5f;
        private const float PathHalo = 0.32f;
        private const float LastingHalo = 0.8f;
        // A muzzle flash sticks to the tool this long, while the arm still swings up.
        private const float StickSeconds = 0.15f;
        private const float MaxStep = 0.1f;
        // Two hits in a row must not turn into slow motion.
        private const float HoldGap = 0.2f;

        private readonly VfxTable _table;
        private readonly ShapeBatch _under;
        private readonly ShapeBatch _over;
        private readonly ScreenPen _pen = new();
        private readonly VfxBitPainter _bits;
        private readonly VfxPathPainter _paths;
        private readonly Live[] _live = new Live[Capacity];
        private readonly VfxLight[] _lights = new VfxLight[MaxLights];
        private readonly Dictionary<VfxDef, float> _owed = new();
        private readonly List<string> _undrawable = new();
        private IViewComfort _comfort = ViewComfort.Default;
        private int _next;
        private int _emitted;
        private float _time;
        private float _holdLeft;
        private float _sinceHold = HoldGap;
        private float _shake;
        private float _shakeSeconds;

        public VfxPlayer(VfxTable table, ShapeBatch under, ShapeBatch over)
        {
            _table = table;
            _under = under;
            _over = over;
            _bits = new VfxBitPainter(_pen);
            _paths = new VfxPathPainter(_pen);
            foreach (var def in table.All)
            {
                if (!CanDraw(def))
                {
                    _undrawable.Add(def.Id);
                }
            }
        }

        /// <summary>Rows with a shape or blend the player does not know.</summary>
        public IReadOnlyList<string> Undrawable => _undrawable;

        /// <summary>Tip of the local player's tool, for effects that move with it.</summary>
        public Vector3 Muzzle { get; set; }

        /// <summary>The local player's chest, for effects that move with it.</summary>
        public Vector3 Chest { get; set; }

        /// <summary>True for the few frames in which effects and struck animals stand still.</summary>
        public bool IsHolding => _holdLeft > 0f;

        public int LightCount { get; private set; }

        public int AliveCount
        {
            get
            {
                var alive = 0;
                for (var i = 0; i < Capacity; i++)
                {
                    alive += _live[i].Def != null ? 1 : 0;
                }

                return alive;
            }
        }

        public ref readonly VfxLight Light(int index)
        {
            return ref _lights[index];
        }

        public void Emit(string eventId, string source, string result, Vector3 at)
        {
            Emit(eventId, source, result, at, at, VfxArgs.Default);
        }

        /// <summary>Something happened once.</summary>
        /// <param name="from">Where it came from.</param>
        /// <param name="to">Where it arrived.</param>
        public void Emit(string eventId, string source, string result, Vector3 from, Vector3 to, in VfxArgs args)
        {
            var layers = _table.Of(eventId);
            for (var i = 0; i < layers.Count; i++)
            {
                var def = layers[i];
                if (!def.Matches(source, result) || !CanDraw(def))
                {
                    continue;
                }

                if (def.Shape == VfxShape.Hold || def.Shape == VfxShape.Shake)
                {
                    MoveScreen(def);
                    continue;
                }

                var count = VfxPathPainter.CanDraw(def.Shape) ? 1 : _comfort.IsMotionReduced ? (def.Count + 1) / 2 : def.Count;
                for (var n = 0; n < count; n++)
                {
                    // One bit carries the light of the whole layer, or a shower would add up to a white patch.
                    Add(def, from, to, 0f, n == 0, args);
                }
            }
        }

        /// <summary>Something goes on: call every frame while it does. Bits come out at Count per second.</summary>
        public void Sustain(string eventId, string source, string result, Vector3 from, Vector3 to, float deltaTime, in VfxArgs args)
        {
            var layers = _table.Of(eventId);
            for (var i = 0; i < layers.Count; i++)
            {
                var def = layers[i];
                if (!def.Matches(source, result) || !CanDraw(def))
                {
                    continue;
                }

                AddLight(def, to, args.Strength);
                if (VfxPathPainter.CanDraw(def.Shape))
                {
                    DrawPath(def, from, to, 0f, 1f, args);
                    continue;
                }

                DrawHalo(def, to, to, def.LightRadius * BitHalo, LastingHalo * args.Strength);
                _owed.TryGetValue(def, out var owed);
                owed += def.Count * Mathf.Min(deltaTime, MaxStep) * (_comfort.IsMotionReduced ? 0.5f : 1f);
                for (; owed >= 1f; owed--)
                {
                    Add(def, from, to, _comfort.IsMotionReduced ? 0f : def.Spin * _time, false, args);
                }

                _owed[def] = owed;
            }
        }

        /// <summary>First thing in a frame: ages everything and collects the light of what is alive.</summary>
        public void Step(float deltaTime, IViewComfort comfort)
        {
            _comfort = comfort;
            LightCount = 0;
            _sinceHold += deltaTime;
            if (_holdLeft > 0f)
            {
                _holdLeft -= deltaTime;
            }
            else
            {
                _time += deltaTime;
            }

            for (var i = 0; i < Capacity; i++)
            {
                ref var bit = ref _live[i];
                if (bit.Def == null || _time < bit.Start)
                {
                    continue;
                }

                var progress = (_time - bit.Start) / bit.Life;
                if (progress >= 1f)
                {
                    bit.Def = null;
                }
                else if (bit.HasLight)
                {
                    AddLight(bit.Def, bit.Def.Anchor == VfxAnchor.Muzzle ? bit.From : bit.To, (1f - progress) * bit.Args.Strength);
                }
            }
        }

        /// <summary>Last thing in a frame.</summary>
        public void Draw()
        {
            for (var i = 0; i < Capacity; i++)
            {
                ref var bit = ref _live[i];
                if (bit.Def == null || _time < bit.Start)
                {
                    continue;
                }

                var age = _time - bit.Start;
                var progress = Mathf.Min(1f, age / bit.Life);
                Follow(ref bit, age);
                var alpha = bit.Def.Shape == VfxShape.Orb || bit.Def.Shape == VfxShape.Item
                    ? 1f
                    : Mathf.Min(1f, (1f - progress) / FadeShare);
                if (VfxPathPainter.CanDraw(bit.Def.Shape))
                {
                    var args = bit.Args;
                    args.Age = age;
                    args.Slack = progress;
                    DrawPath(bit.Def, bit.From, bit.To, progress, alpha, args);
                }
                else
                {
                    DrawBit(bit, age, progress, alpha * bit.Args.Strength);
                }
            }
        }

        /// <summary>A shake asked for since the last call.</summary>
        public bool TryTakeShake(out float distance, out float seconds)
        {
            distance = _shake;
            seconds = _shakeSeconds;
            _shake = 0f;
            return distance > 0f;
        }

        public void Clear()
        {
            Array.Clear(_live, 0, Capacity);
            _owed.Clear();
            LightCount = 0;
            _holdLeft = 0f;
            _shake = 0f;
        }

        private static bool CanDraw(VfxDef def)
        {
            return (def.IsPlainBlend || def.IsAdded) && def.Shape != VfxShape.Unknown;
        }

        private void MoveScreen(VfxDef def)
        {
            if (_comfort.IsMotionReduced)
            {
                return;
            }

            if (def.Shape == VfxShape.Shake)
            {
                _shake = Mathf.Max(_shake, def.Size);
                _shakeSeconds = def.Life;
            }
            else if (_sinceHold >= HoldGap)
            {
                _holdLeft = def.Life;
                _sinceHold = 0f;
            }
        }

        private float Random(int salt)
        {
            return StableHash.Share(_emitted, 0, salt);
        }

        private void Add(VfxDef def, Vector3 from, Vector3 to, float turn, bool isFirst, in VfxArgs args)
        {
            _emitted++;
            var way = to - from;
            var angle = Mathf.Atan2(way.z, way.x) + def.Direction + turn + (Random(1) - 0.5f) * def.Spread;
            var isMany = def.Count > 1;
            var speed = def.Speed * (isMany ? 0.55f + 0.45f * Random(2) : 1f);
            _live[_next] = new Live
            {
                Def = def,
                Args = args,
                Start = _time + def.Delay + args.Delay,
                Life = def.Life * (isMany ? 0.7f + 0.3f * Random(3) : 1f),
                From = from,
                To = to,
                ChestOffset = to - Chest,
                Place = def.Anchor == VfxAnchor.Muzzle ? from : to,
                Facing = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)),
                Velocity = new Vector3(
                    Mathf.Cos(angle) * speed,
                    (Random(4) - 0.5f) * speed * Mathf.Min(1f, def.Spread / 2f) + args.Rise,
                    Mathf.Sin(angle) * speed),
                Share = Random(5),
                HasLight = isFirst && def.LightRadius > 0f
            };
            // The points belong to the caller and change.
            _live[_next].Args.Points = null;
            _live[_next].Args.PointCount = 0;
            _next = (_next + 1) % Capacity;
        }

        private void Follow(ref Live bit, float age)
        {
            if (bit.Args.FollowsMuzzle && (bit.Def.Anchor == VfxAnchor.Path || (bit.Def.Anchor == VfxAnchor.Muzzle && age < StickSeconds)))
            {
                bit.Place += bit.Def.Anchor == VfxAnchor.Muzzle ? Muzzle - bit.From : Vector3.zero;
                bit.From = Muzzle;
            }

            if (bit.Args.FollowsChest)
            {
                var to = Chest + bit.ChestOffset;
                bit.Place += bit.Def.Anchor == VfxAnchor.Target ? to - bit.To : Vector3.zero;
                bit.To = to;
            }
        }

        private void DrawBit(in Live bit, float age, float progress, float alpha)
        {
            var def = bit.Def;
            var way = def.Drag > 0f ? (1f - Mathf.Exp(-def.Drag * age)) / def.Drag : age;
            var place = bit.Place + bit.Velocity * way;
            var isMoving = new Vector2(bit.Velocity.x, bit.Velocity.z).sqrMagnitude > 1e-4f;
            var heading = ScreenPen.ToScreen(isMoving ? bit.Velocity : bit.Facing);
            var screen = ScreenPen.ToScreen(place);
            var size = Mathf.Lerp(def.Size, def.SizeEnd, progress);
            if (bit.HasLight)
            {
                DrawHalo(def, place, place, def.LightRadius * BitHalo, (1f - progress) * bit.Args.Strength);
            }

            _pen.Begin(BatchOf(def), place, alpha);
            _pen.HasInk = !def.IsAdded;
            _bits.Draw(def.Shape, new VfxBit
            {
                Place = screen,
                Heading = Mathf.Atan2(heading.y, heading.x),
                Progress = progress,
                Age = age,
                Size = def.Shape == VfxShape.Wave ? size * bit.Args.Scale : size,
                Travelled = (screen - ScreenPen.ToScreen(bit.Place)).magnitude,
                Color = ColorAt(def, progress),
                EndColor = def.Ramp[VfxDef.RampSteps - 1],
                Share = bit.Share
            });
        }

        private void DrawPath(VfxDef def, Vector3 from, Vector3 to, float progress, float alpha, in VfxArgs args)
        {
            var start = ScreenPen.ToScreen(from);
            var end = ScreenPen.ToScreen(to);
            var light = (1f - progress) * args.Strength;
            if (def.Anchor == VfxAnchor.Path)
            {
                var isShot = def.Shape == VfxShape.Bullet || def.Shape == VfxShape.Dart;
                var reached = isShot ? VfxPathPainter.Reached(def, args.Age, (end - start).magnitude) : 1f;
                DrawHalo(def, from, Vector3.Lerp(from, to, reached), def.LightRadius * PathHalo, light);
            }
            else
            {
                DrawHalo(def, to, to, def.LightRadius * BitHalo, light);
            }

            _pen.Begin(BatchOf(def), (from + to) / 2f, alpha);
            _pen.HasInk = !def.IsAdded;
            _paths.Draw(
                new VfxPath
                {
                    Def = def, From = start, To = end, Progress = progress, Time = _time, Color = ColorAt(def, progress),
                    IsCalm = _comfort.IsMotionReduced || (_comfort.IsFlickerReduced && IsBolt(def.Shape))
                },
                args);
        }

        private static bool IsBolt(VfxShape shape)
        {
            return shape == VfxShape.Arc || shape == VfxShape.Fork;
        }

        private void DrawHalo(VfxDef def, Vector3 from, Vector3 to, float radius, float strength)
        {
            if (_comfort.HasLights && radius > 0f)
            {
                _pen.Begin(BatchOf(def), from, 1f);
                _pen.Halo(ScreenPen.ToScreen(from), ScreenPen.ToScreen(to), radius, def.Ramp[2], strength);
            }
        }

        private ShapeBatch BatchOf(VfxDef def)
        {
            return def.IsUnder ? _under : _over;
        }

        private static Color ColorAt(VfxDef def, float progress)
        {
            return def.Ramp[Mathf.Min(VfxDef.RampSteps - 1, (int)(progress * VfxDef.RampSteps))];
        }

        // Full: the weakest makes room.
        private void AddLight(VfxDef def, Vector3 position, float strength)
        {
            if (def.LightRadius <= 0f || strength <= 0f)
            {
                return;
            }

            var slot = LightCount;
            if (LightCount == MaxLights)
            {
                slot = 0;
                for (var i = 1; i < MaxLights; i++)
                {
                    slot = _lights[i].Strength < _lights[slot].Strength ? i : slot;
                }

                if (_lights[slot].Strength >= strength)
                {
                    return;
                }
            }
            else
            {
                LightCount++;
            }

            _lights[slot] = new VfxLight { Position = position, Radius = def.LightRadius, Color = def.Ramp[0], Strength = strength };
        }

        private struct Live
        {
            public VfxDef Def;
            public VfxArgs Args;
            public float Start;
            public float Life;
            public Vector3 From;
            public Vector3 To;
            public Vector3 ChestOffset;
            public Vector3 Place;
            public Vector3 Facing;
            public Vector3 Velocity;
            public float Share;
            public bool HasLight;
        }
    }
}

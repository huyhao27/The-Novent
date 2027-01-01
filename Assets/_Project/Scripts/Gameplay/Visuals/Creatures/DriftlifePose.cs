using System;
using Novent.Gameplay.Shared.Creatures;
using UnityEngine;

namespace Novent.Gameplay.Visuals.Creatures
{
    /// <summary>Web 164 pose sampling and interruption-safe blending, without a renderer or clock.</summary>
    public sealed class DriftlifePose
    {
        private enum Shape { Drift, Alert, Panic, Hit, Stasis, Telegraph, Attack }

        internal const int RequiredPoses = (int)Shape.Telegraph;
        internal const int PoseCount = (int)Shape.Attack + 1;

        private readonly DriftlifeRig _rig;
        private readonly float[] _current;
        private readonly float[] _from;
        private Shape _shape;
        private bool _hasPose;
        private float _blendStart;
        private float _blendSeconds;
        private float _fromRest;

        public DriftlifePose(DriftlifeRig rig)
        {
            _rig = rig;
            _current = new float[rig.ChannelCount];
            _from = new float[rig.ChannelCount];
        }

        public float Rest { get; private set; }

        internal int PoseIndex => (int)_shape;

        public float Read(int part, int channel)
        {
            return _current[_rig.Offsets[part] + channel];
        }

        internal void Reset()
        {
            _hasPose = false;
            _blendSeconds = 0f;
        }

        public void Advance(CreatureMood mood, float time, float sinceHit, float phaseOffset, bool isReduced)
        {
            var next = Select(mood, sinceHit);
            if (_hasPose && _shape != next)
            {
                Array.Copy(_current, _from, _current.Length);
                _fromRest = Rest;
                _blendStart = time;
                _blendSeconds = next switch
                {
                    Shape.Hit => 0.04f,
                    Shape.Telegraph => 0.12f,
                    Shape.Attack => 0.05f,
                    _ => _shape == Shape.Attack ? 0.25f : 0.15f
                };
            }
            _shape = next;
            _hasPose = true;

            var pose = _rig.Definition.poses[(int)next];
            var phase = isReduced ? 0d : pose.once
                ? Math.Min(0.999d, Math.Max(0d, sinceHit / (double)pose.seconds))
                : time / (double)pose.seconds + phaseOffset;
            var frames = pose.frames;
            var cursor = (phase - Math.Floor(phase)) * frames.Length;
            var index = (int)cursor;
            var u = (float)(cursor - index);
            var previous = frames[(index + frames.Length - 1) % frames.Length].values;
            var start = frames[index].values;
            var end = frames[(index + 1) % frames.Length].values;
            var after = frames[(index + 2) % frames.Length].values;
            var eased = pose.once ? (1f - Mathf.Cos(Mathf.PI * u)) * 0.5f : 0f;
            var blend = _blendSeconds > 0f ? Mathf.Clamp01((time - _blendStart) / _blendSeconds) : 1f;
            if (blend >= 1f)
            {
                _blendSeconds = 0f;
            }
            blend *= blend * (3f - 2f * blend);

            for (var i = 0; i < _current.Length; i++)
            {
                var target = pose.once
                    ? Mathf.LerpUnclamped(start[i], end[i], eased)
                    : CatmullRom(previous[i], start[i], end[i], after[i], u);
                _current[i] = Mathf.LerpUnclamped(_from[i], target, blend);
            }
            Rest = Mathf.LerpUnclamped(_fromRest, pose.rest, blend);
        }

        private Shape Select(CreatureMood mood, float sinceHit)
        {
            if (mood == CreatureMood.Stasis)
            {
                return Shape.Stasis;
            }
            if (sinceHit >= 0f && sinceHit < 0.35f)
            {
                return Shape.Hit;
            }
            return mood switch
            {
                CreatureMood.Fleeing or CreatureMood.Struggling => Shape.Panic,
                CreatureMood.Telegraphing when Has(Shape.Telegraph) => Shape.Telegraph,
                CreatureMood.Attacking when Has(Shape.Attack) => Shape.Attack,
                CreatureMood.Alert or CreatureMood.Chasing or CreatureMood.Telegraphing
                    or CreatureMood.Attacking or CreatureMood.Recovering => Shape.Alert,
                _ => Shape.Drift
            };
        }

        private bool Has(Shape shape)
        {
            return _rig.Definition.poses[(int)shape].seconds > 0f;
        }

        private static float CatmullRom(float p, float q, float r, float s, float u)
        {
            // Periodic neighbors give both sides of a seam the same tangent (GD-162).
            return q + 0.5f * u * (r - p + u * (2f * p - 5f * q + 4f * r - s +
                u * (3f * (q - r) + s - p)));
        }
    }
}

using System.Collections.Generic;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Looks;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// Weightless bobbing: one slow wave runs through everything, so neighbours move together, and each
    /// kind has its own height and pace (FloatProfile.csv, FloatRule.csv). Only looks: aiming, picking up
    /// and collisions use the resting place.
    /// </summary>
    public sealed class FloatMotion
    {
        private const float FullTurn = Mathf.PI * 2f;

        // Tilting slower than bobbing keeps the two from looking like one mechanism.
        private const float SwayPeriodFactor = 1.4f;
        private const float RowWeight = 0.6f;

        private readonly Dictionary<string, Profile> _profiles = new();
        private readonly float _maxBob = 0.2f;
        private readonly float _waveLength = 14f;
        private readonly float _stasisBob = 1.5f;
        private readonly float _stasisSpin = 10f;
        private readonly float _calmShare = 0.3f;

        public FloatMotion(IReadOnlyList<ITableRow> profiles, IReadOnlyList<ITableRow> rules)
        {
            for (var i = 0; i < profiles.Count; i++)
            {
                var row = profiles[i];
                _profiles[row.Id] = new Profile
                {
                    Bob = row.Float("BobHeight"),
                    Period = Mathf.Max(0.1f, row.Float("Period", 1f)),
                    Sway = row.Float("SwayDeg"),
                    Spin = row.Float("SpinDegPerSec"),
                    Jitter = row.Float("PhaseJitter"),
                    Bank = row.Float("BankDeg"),
                    WingSquash = row.Float("WingSquash"),
                    HeadingTilt = row.Float("HeadingTilt"),
                    HitShift = row.Float("HitShift")
                };
            }
            for (var i = 0; i < rules.Count; i++)
            {
                var value = rules[i].Float("Value");
                switch (rules[i].Id)
                {
                    case "MaxBob": _maxBob = value; break;
                    case "WaveLength": _waveLength = value; break;
                    case "StasisBob": _stasisBob = value; break;
                    case "StasisPeriod": StasisPeriod = value; break;
                    case "StasisSpin": _stasisSpin = value; break;
                    case "ReducedMotion": _calmShare = value; break;
                    case "HitShiftTime": HitShiftSeconds = value; break;
                }
            }
        }

        /// <summary>A frozen animal's own time runs this many times slower.</summary>
        public float StasisPeriod { get; } = 2f;

        /// <summary>The player asked for less motion.</summary>
        public bool IsCalm { get; set; }

        public float HitShiftSeconds { get; } = 0.15f;

        /// <param name="id">Of the thing itself, so two of a kind do not move as one.</param>
        /// <param name="time">Seconds of the thing's own time.</param>
        public FloatPose Pose(string profileId, string id, Vector2 position, float time, bool isFrozen = false)
        {
            if (!_profiles.TryGetValue(profileId, out var profile))
            {
                return default;
            }
            var phase = (position.x + position.y * RowWeight) / _waveLength + StableHash.Share(id) * profile.Jitter;
            var bob = Mathf.Min(_maxBob, profile.Bob * (isFrozen ? _stasisBob : 1f));
            var spin = isFrozen ? _stasisSpin : profile.Spin;
            var share = IsCalm ? _calmShare : 1f;
            return new FloatPose(
                share * bob * Mathf.Sin(FullTurn * (time / profile.Period + phase)),
                share * profile.Sway * Mathf.Sin(FullTurn * (time / (profile.Period * SwayPeriodFactor) + phase)) + share * spin * time % 360f);
        }

        /// <summary>0–1: how much this kind leans towards where it swims.</summary>
        public float HeadingTilt(string profileId)
        {
            return _profiles.TryGetValue(profileId, out var profile) ? profile.HeadingTilt : 0f;
        }

        /// <summary>How far a hit knocks its picture along the shot, u.</summary>
        public float HitShift(string profileId)
        {
            return _profiles.TryGetValue(profileId, out var profile) ? profile.HitShift : 0f;
        }

        /// <summary>Degrees this kind leans into its sharpest turn.</summary>
        public float Bank(string profileId)
        {
            return _profiles.TryGetValue(profileId, out var profile) ? profile.Bank : 0f;
        }

        /// <summary>Share of its width a body loses at the end of each wing beat.</summary>
        public float WingSquash(string profileId)
        {
            return _profiles.TryGetValue(profileId, out var profile) ? profile.WingSquash : 0f;
        }

        private struct Profile
        {
            public float Bob;
            public float Period;
            public float Sway;
            public float Spin;
            public float Jitter;
            public float Bank;
            public float WingSquash;
            public float HeadingTilt;
            public float HitShift;
        }
    }
}

using System;
using System.Collections.Generic;

namespace Novent.Gameplay.Audio
{
    /// <summary>
    /// Phrases waiting for the next beat. Several things can happen at once (a repair ends the day), but only
    /// the most important one gets its phrase.
    /// </summary>
    public sealed class PhraseQueue
    {
        private const double MinGapSeconds = 1.0;
        private const int NoRank = -1;

        // Long enough to schedule a clip exactly on the beat.
        private const double LeadSeconds = 0.03;

        private readonly IMusicOutput _output;
        private readonly Func<float> _random;
        private readonly Dictionary<string, int> _lastVariant = new();
        private string _waiting;
        private double _playedAt = double.NegativeInfinity;

        public PhraseQueue(IMusicOutput output, Func<float> random)
        {
            _output = output;
            _random = random;
        }

        public void Add(string id)
        {
            if (_output.PhraseCount(id) > 0 && Rank(id) > Rank(_waiting))
            {
                _waiting = id;
            }
        }

        public void Clear()
        {
            _waiting = null;
        }

        /// <param name="origin">A time the running song's beats count from, or null without a song.</param>
        /// <param name="grid">Seconds between two beats.</param>
        public void Step(double now, double? origin, float grid)
        {
            if (_waiting == null || now - _playedAt < MinGapSeconds)
            {
                return;
            }
            var count = _output.PhraseCount(_waiting);
            var variant = Math.Min((int)(_random() * count), count - 1);
            if (_lastVariant.TryGetValue(_waiting, out var last) && variant == last)
            {
                variant = (variant + 1) % count;
            }
            _lastVariant[_waiting] = variant;
            var at = now + LeadSeconds;
            if (origin.HasValue)
            {
                at = origin.Value + Math.Ceiling((at - origin.Value) / grid) * grid;
            }
            _output.PlayPhrase(_waiting, variant, at);
            _playedAt = now;
            _waiting = null;
        }

        private static int Rank(string id)
        {
            return id switch
            {
                null => NoRank,
                MusicIds.PhraseThreeStars => 1,
                MusicIds.PhraseBlueprint => 2,
                _ => id.StartsWith(MusicIds.PhraseRepairPrefix, StringComparison.Ordinal) ? 3 : 0
            };
        }
    }
}

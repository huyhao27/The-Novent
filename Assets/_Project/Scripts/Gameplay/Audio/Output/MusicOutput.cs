using System;
using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.Audio
{
    /// <summary>
    /// Plays songs as stems that start on the same sample and loop together, so layers can come and go
    /// without ever drifting apart.
    /// </summary>
    internal sealed class MusicOutput : IMusicOutput
    {
        // Streamed clips need a moment to have their first samples ready.
        private const double StartLead = 0.25;
        private const float ToneSeconds = 0.2f;

        // The exponential fade is quiet but not silent when the time is up; it is cut there.
        private const float FadeLengths = 4f;

        private readonly SoundLibrary _library;
        private readonly MixLevels _levels;
        private readonly Transform _root;
        private readonly Func<double> _clock;
        private readonly float _openCutoff;
        private readonly List<MusicSource> _song = new();
        private readonly List<MusicSource> _ending = new();
        private readonly List<MusicSource> _phrases = new();
        private readonly Stack<MusicSource> _free = new();
        private Fader _level = new(1f);
        private Fader _cutoff;

        public MusicOutput(SoundLibrary library, MixLevels levels, Transform root, Func<double> clock, float openCutoff)
        {
            _library = library;
            _levels = levels;
            _root = root;
            _clock = clock;
            _openCutoff = openCutoff;
            _cutoff = new Fader(openCutoff);
        }

        public float LengthOf(string song)
        {
            return _library.Stems(song)?[0].Clip.length ?? 0f;
        }

        public double StartSong(string song, float offset)
        {
            StopSong(0f);
            var at = _clock() + StartLead;
            foreach (var stem in _library.Stems(song))
            {
                var source = Take();
                source.PlayStem(stem, at, offset);
                _song.Add(source);
            }
            return at - offset;
        }

        public void SetLayer(string layer, float level, float seconds)
        {
            for (var i = 0; i < _song.Count; i++)
            {
                if (_song[i].Layer == layer)
                {
                    _song[i].Level.To(level, seconds);
                }
            }
        }

        public void StopSong(float seconds)
        {
            for (var i = 0; i < _song.Count; i++)
            {
                _song[i].Level.To(0f, seconds / FadeLengths);
                _ending.Add(_song[i]);
            }
            _song.Clear();
        }

        public void SetTone(float level, float cutoff)
        {
            _level.To(level, ToneSeconds);
            _cutoff.To(cutoff, ToneSeconds);
        }

        public int PhraseCount(string id)
        {
            return _library.Phrase(id)?.Clips.Count ?? 0;
        }

        public void PlayPhrase(string id, int variant, double at)
        {
            var phrase = _library.Phrase(id);
            if (phrase == null || phrase.Clips[variant] == null)
            {
                return;
            }
            var source = Take();
            source.PlayPhrase(phrase.Clips[variant], phrase.Volume, at);
            _phrases.Add(source);
        }

        public void StopAll()
        {
            StopSong(0f);
            Release(_phrases);
        }

        public void Step(float deltaTime)
        {
            _level.Step(deltaTime);
            _cutoff.Step(deltaTime);
            Follow(_song, deltaTime);
            Follow(_ending, deltaTime);
            Follow(_phrases, deltaTime);
            var now = _clock();
            for (var i = _ending.Count - 1; i >= 0; i--)
            {
                if (_ending[i].Level.Value <= 0f)
                {
                    Release(_ending, i);
                }
            }
            for (var i = _phrases.Count - 1; i >= 0; i--)
            {
                if (now > _phrases[i].EndsAt)
                {
                    Release(_phrases, i);
                }
            }
        }

        private void Follow(List<MusicSource> sources, float deltaTime)
        {
            var gain = _levels.Of(SoundGroup.Music) * _level.Value;
            var isFiltered = _cutoff.Value < _openCutoff - 1f;
            for (var i = 0; i < sources.Count; i++)
            {
                sources[i].Level.Step(deltaTime);
                sources[i].Apply(gain, _cutoff.Value, isFiltered);
            }
        }

        private MusicSource Take()
        {
            return _free.Count > 0 ? _free.Pop() : new MusicSource(_root);
        }

        private void Release(List<MusicSource> sources)
        {
            for (var i = sources.Count - 1; i >= 0; i--)
            {
                Release(sources, i);
            }
        }

        private void Release(List<MusicSource> sources, int index)
        {
            sources[index].Stop();
            _free.Push(sources[index]);
            sources.RemoveAt(index);
        }
    }
}

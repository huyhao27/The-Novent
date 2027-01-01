using System;
using Novent.Gameplay.Shared.Audio;
using UnityEngine;

namespace Novent.Gameplay.Audio
{
    internal sealed class OpeningFilmAudio : IOpeningFilmAudio
    {
        private static readonly string[] s_effects =
        {
            "SFX_Phim_1", null, "SFX_Phim_3", "SFX_Phim_4", "SFX_Phim_5", "SFX_Phim_6", "SFX_Phim_7", "SFX_Phim_8"
        };
        // Web 164's authored score follows the normal voiced cut, even when a scene is skipped.
        private static readonly double[] s_starts = { 0, 5.5, 11.26, 18.04, 25.04, 30.54, 38.38, 42.38 };
        private static readonly (double Time, double Db)[] s_first = { (0, -4.5), (5.5, -11.1), (18.04, -10.3), (19.14, -4) };
        private static readonly (double Time, double Db)[] s_second =
        {
            (25.04, -9), (30.54, -8), (38.38, -6), (41.78, 2), (43.38, -12), (46.58, -12), (47.78, -3)
        };

        private readonly SoundLibrary _library;
        private readonly Track _music;
        private readonly Track _voice;
        private readonly Track[] _effects = new Track[7];
        private readonly AudioLowPassFilter _filter;
        private double _time;
        private double _db;
        private double _tailTime;
        private float _cutoff;
        private bool _hasTail;
        private bool _hasAudibleVoice;

        public OpeningFilmAudio(SoundLibrary library, Transform parent)
        {
            _library = library;
            _music = new Track(parent, "Opening music");
            _filter = _music.Source.gameObject.AddComponent<AudioLowPassFilter>();
            _voice = new Track(parent, "Opening narration");
            for (var i = 0; i < _effects.Length; i++)
            {
                _effects[i] = new Track(parent, "Opening effects");
            }
        }

        public bool IsPlaying { get; private set; }
        public bool IsSpeaking => _hasAudibleVoice && _voice.Source.isPlaying;

        public void Begin()
        {
            _music.Source.Stop();
            _voice.Source.Stop();
            foreach (var effect in _effects)
            {
                effect.Stop();
            }
            _hasTail = false;
            _time = 0;
            (_db, _cutoff) = Score(0);
            IsPlaying = true;
        }

        public void EnterScene(int scene)
        {
            _voice.Source.Stop();
            if (scene == 1 || scene == 5)
            {
                Play(_music, scene == 1 ? "MUS_Phim_1" : "MUS_Phim_5");
            }
            var effect = s_effects[scene - 1];
            if (effect != null)
            {
                Play(_effects[scene == 1 ? 0 : scene - 2], effect);
            }
        }

        public void Speak(string line)
        {
            Play(_voice, line);
        }

        public void Follow(int scene, double seconds)
        {
            var end = scene == s_starts.Length ? 47.78 : s_starts[scene];
            _time = Math.Min(s_starts[scene - 1] + seconds, end - 0.001);
        }

        public void SkipScene()
        {
            foreach (var effect in _effects)
            {
                effect.Fade(0.25f);
            }
        }

        public void End()
        {
            if (!IsPlaying)
            {
                return;
            }
            IsPlaying = false;
            _voice.Source.Stop();
            SkipScene();
            _hasTail = _music.Source.isPlaying;
            _tailTime = 0;
        }

        public void Step(float delta, IAudioLevels levels)
        {
            var master = MixLevels.Gain(levels?.MasterVolume ?? 100);
            var voice = master * MixLevels.Gain(levels?.VoiceVolume ?? 100);
            _hasAudibleVoice = voice > 0;
            _voice.Step(delta, voice);
            var effects = master * MixLevels.Gain(levels?.EffectsVolume ?? 100);
            foreach (var effect in _effects)
            {
                effect.Step(delta, effects);
            }

            var db = _db;
            if (IsPlaying)
            {
                var (target, cutoff) = Score(_time);
                var change = 16 * delta;
                _db = Math.Max(-50, _db) + Math.Clamp(Math.Max(-50, target) - Math.Max(-50, _db), -change, change);
                if (_db <= -50 && target < -50)
                {
                    _db = target;
                }
                _cutoff = Mathf.Lerp(_cutoff, cutoff, 1 - Mathf.Exp(-delta / 0.02f));
                db = _db;
            }
            else if (_hasTail)
            {
                _tailTime += delta;
                db -= 36 * Smooth((_tailTime - 2) / 3);
                if (_tailTime >= 5)
                {
                    _music.Source.Stop();
                    _hasTail = false;
                }
            }
            _filter.cutoffFrequency = _cutoff > 0 ? _cutoff : 18000;
            var music = master * MixLevels.Gain(levels?.MusicVolume ?? 100);
            var endFade = _hasTail ? Math.Clamp((5 - _tailTime) / 0.2, 0, 1) : 1;
            _music.Step(delta, music * (float)(db <= -79 ? 0 : Math.Pow(10, db / 20) * endFade));
        }

        private void Play(Track track, string id)
        {
            track.Stop();
            var def = _library.Sound(id) ?? _library.Phrase(id);
            if (def == null || def.Clips.Count == 0 || def.Clips[0] == null)
            {
                return;
            }
            track.Source.clip = def.Clips[0];
            track.Source.volume = 0f;
            track.Gain = def.Volume;
            track.Source.Play();
        }

        private static (double Db, float Cutoff) Score(double time)
        {
            const double blast = 19.14;
            const double restart = 25.04;
            if (time >= blast && time < restart)
            {
                var sink = Smooth((time - blast) / 1.2);
                var tail = Smooth((time - blast - 1.2) / 3);
                return (tail >= 1 ? -80 : -4 - 16 * sink - 25 * tail, (float)(18000 * Math.Pow(500.0 / 18000, sink)));
            }
            if (time >= restart)
            {
                return (Envelope(time, s_second) - 25 * (1 - Smooth((time - restart) / 4)), 18000);
            }
            var firstGap = 2.5 * Smooth((time - 4.34) / 0.5) * Smooth((5.5 - time) / 0.5);
            return (Envelope(time, s_first) + firstGap - 25 * (1 - Smooth(time / 3)), 18000);
        }

        private static double Envelope(double time, (double Time, double Db)[] points)
        {
            var db = points[0].Db;
            for (var i = 1; i < points.Length; i++)
            {
                var (previous, from) = points[i - 1];
                var (next, to) = points[i];
                db += (to - from) * Smooth((time - previous) / (next - previous));
            }
            return db;
        }

        private static double Smooth(double value)
        {
            var t = Math.Clamp(value, 0, 1);
            return t * t * (3 - 2 * t);
        }

        private sealed class Track
        {
            private float _fadeLeft;
            private float _fadeLength;

            public Track(Transform parent, string name)
            {
                var node = new GameObject(name);
                node.transform.SetParent(parent, false);
                Source = node.AddComponent<AudioSource>();
                Source.playOnAwake = false;
                Source.ignoreListenerPause = true;
            }

            public AudioSource Source { get; }
            public float Gain { get; set; } = 1;

            public void Stop()
            {
                _fadeLeft = 0;
                Source.Stop();
            }

            public void Fade(float length)
            {
                if (Source.isPlaying)
                {
                    _fadeLeft = _fadeLength = length;
                }
            }

            public void Step(float delta, float volume)
            {
                if (_fadeLeft > 0)
                {
                    _fadeLeft = Mathf.Max(0, _fadeLeft - delta);
                    volume *= _fadeLeft / _fadeLength;
                    if (_fadeLeft == 0)
                    {
                        Source.Stop();
                    }
                }
                Source.volume = Mathf.Clamp01(volume * Gain);
            }
        }
    }
}

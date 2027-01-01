using System;
using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.Audio
{
    /// <summary>
    /// Decides which sounds play and how loud: limited voices by priority, no machine-gun repeats, loops
    /// that follow a volume, and everything lowered while someone speaks. Local to this machine.
    /// </summary>
    public sealed class SoundMixer : ISounds, ISpeech
    {
        public const int AnyVariant = -1;

        // After six time constants a fade is at 0.2 %.
        private const float FadeLengths = 6f;
        private const float SpeechCutSeconds = 0.02f;
        private const float PitchSeconds = 0.05f;

        private readonly ISoundOutput _output;
        private readonly MixSettings _settings;
        private readonly Func<float> _random;
        private readonly List<SoundVoice> _playing = new();
        private readonly List<SoundVoice> _ending = new();
        private readonly Stack<SoundVoice> _free = new();
        private readonly Dictionary<string, SoundVoice> _loops = new();
        private readonly Dictionary<string, SoundHistory> _history = new();
        private SoundVoice _speech;
        private double _now;

        /// <param name="random">0 (included) to 1 (excluded). Only changes how things sound.</param>
        public SoundMixer(ISoundOutput output, MixLevels levels, MixSettings settings, Func<float> random)
        {
            _output = output ?? throw new ArgumentNullException(nameof(output));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            Levels = levels ?? throw new ArgumentNullException(nameof(levels));
        }

        public MixLevels Levels { get; }

        /// <summary>Sounds that hold a voice; the ones fading out no longer do.</summary>
        public int VoiceCount => _playing.Count;

        public bool IsSpeaking => _speech != null;

        public bool Play(string id, int variant = AnyVariant, float volume = 1f, float pitch = 1f, string replaces = null)
        {
            var sound = _output.Find(id);
            var variants = _output.VariantCount(id);
            if (sound == null || variants == 0 || variant >= variants)
            {
                return false;
            }
            var history = HistoryOf(id, variants);
            if (history.WasPlayedWithin(variant, _now, _settings.RepeatSeconds)
                || _now - history.ReplacedAt < _settings.ReplaceSeconds)
            {
                return false;
            }
            var picked = variant != AnyVariant ? variant : Pick(variants, history.LastRandom);
            var share = 1f;
            if (history.IsCrowded(_now))
            {
                if (_now - history.PlayedAt < _settings.CrowdGapSeconds)
                {
                    return false;
                }
                share = 0.5f;
            }
            if (!_output.HasClip(id, picked))
            {
                return false;
            }
            share *= MakeRoomAmongCopies(id);
            var spread = sound.HasSteadyPitch ? 0f : (_random() * 2f - 1f) * _settings.PitchSpread;
            if (Start(sound, picked, false, sound.Volume * volume * share, pitch * (1f + spread), 0f) == null)
            {
                return false;
            }
            history.MarkPlayed(variant, picked, _now);
            if (replaces != null)
            {
                Replace(replaces);
            }
            return true;
        }

        public void Loop(string id, float volume, float pitch = 1f, int variant = 0, float seconds = 0.12f)
        {
            LoopLayer(id, id, volume, pitch, seconds, variant);
        }

        public void LoopLayer(string id, string key, float volume, float pitch, float seconds)
        {
            LoopLayer(id, key, volume, pitch, seconds, 0);
        }

        private void LoopLayer(string id, string key, float volume, float pitch, float seconds, int variant)
        {
            _loops.TryGetValue(key, out var voice);
            if (voice != null && (volume <= 0f || voice.Variant != variant))
            {
                End(voice, volume <= 0f ? seconds : _settings.LoopSwapSeconds);
                _loops.Remove(key);
                voice = null;
            }
            if (volume <= 0f)
            {
                return;
            }
            var sound = _output.Find(id);
            if (sound == null || !_output.HasClip(id, variant))
            {
                return;
            }
            if (voice == null)
            {
                voice = Start(sound, variant, true, sound.Volume * volume, pitch, seconds);
                if (voice != null)
                {
                    voice.LoopKey = key;
                    _loops[key] = voice;
                }
                return;
            }
            voice.Volume.To(sound.Volume * volume, seconds);
            voice.Pitch.To(pitch, PitchSeconds);
        }

        public bool Speak(string lineId) => Speak(lineId, 1f, true);

        public bool SpeakGuest(string lineId) => Speak(lineId, 0.6f, false);

        private bool Speak(string lineId, float volume, bool ducks)
        {
            StopSpeaking();
            var line = _output.Find(lineId);
            if (line == null || Levels.IsVoiceOff || !_output.HasClip(lineId, 0))
            {
                return false;
            }
            _speech = Start(line, 0, false, line.Volume * volume, 1f, 0f);
            Levels.Duck(ducks && _speech != null);
            return _speech != null;
        }

        public void StopSpeaking()
        {
            if (_speech != null)
            {
                End(_speech, SpeechCutSeconds);
            }
        }

        public void Step(float deltaTime)
        {
            _now += deltaTime;
            Levels.Step(deltaTime);
            for (var i = _playing.Count - 1; i >= 0; i--)
            {
                var voice = _playing[i];
                if (_output.IsPlaying(voice.Channel))
                {
                    Follow(voice, deltaTime);
                    continue;
                }
                _playing.RemoveAt(i);
                Forget(voice);
                Release(voice);
            }
            for (var i = _ending.Count - 1; i >= 0; i--)
            {
                var voice = _ending[i];
                if (_now < voice.EndsAt && _output.IsPlaying(voice.Channel))
                {
                    Follow(voice, deltaTime);
                    continue;
                }
                _ending.RemoveAt(i);
                Release(voice);
            }
        }

        private void Follow(SoundVoice voice, float deltaTime)
        {
            voice.Volume.Step(deltaTime);
            voice.Pitch.Step(deltaTime);
            _output.Change(voice.Channel, voice.Volume.Value * Levels.Of(voice.Sound.Group), voice.Pitch.Value);
        }

        private SoundVoice Start(SoundDef sound, int variant, bool isLoop, float volume, float pitch, float fadeIn)
        {
            if (!MakeRoom(sound.Priority))
            {
                return null;
            }
            var voice = _free.Count > 0 ? _free.Pop() : new SoundVoice();
            voice.Sound = sound;
            voice.Variant = variant;
            voice.IsLoop = isLoop;
            voice.StartedAt = _now;
            voice.Volume = new Fader(fadeIn > 0f ? 0f : volume);
            voice.Volume.To(volume, fadeIn);
            voice.Pitch = new Fader(pitch);
            voice.Channel = _output.Start(sound, variant, isLoop, voice.Volume.Value * Levels.Of(sound.Group), pitch);
            _playing.Add(voice);
            return voice;
        }

        // The least important one goes, the oldest of them first. Loops belong to a state and stay.
        private bool MakeRoom(int priority)
        {
            if (_playing.Count < _settings.MaxVoices)
            {
                return true;
            }
            SoundVoice weakest = null;
            for (var i = 0; i < _playing.Count; i++)
            {
                var voice = _playing[i];
                if (voice.IsLoop)
                {
                    continue;
                }
                if (weakest == null || voice.Sound.Priority < weakest.Sound.Priority
                    || (voice.Sound.Priority == weakest.Sound.Priority && voice.StartedAt < weakest.StartedAt))
                {
                    weakest = voice;
                }
            }
            if (weakest == null || weakest.Sound.Priority > priority)
            {
                return false;
            }
            End(weakest, _settings.CutSeconds);
            return true;
        }

        /// <summary>Returns the volume share of one more copy: many at once must not add up.</summary>
        private float MakeRoomAmongCopies(string id)
        {
            var copies = 0;
            SoundVoice oldest = null;
            for (var i = 0; i < _playing.Count; i++)
            {
                if (_playing[i].Sound.Id != id)
                {
                    continue;
                }
                copies++;
                if (oldest == null || _playing[i].StartedAt < oldest.StartedAt)
                {
                    oldest = _playing[i];
                }
            }
            if (copies >= _settings.MaxCopies)
            {
                End(oldest, _settings.CutSeconds);
            }
            return copies >= 2 ? 1f / Mathf.Sqrt(copies) : 1f;
        }

        // Works in either order: the replaced sound may have started already or come a moment later.
        private void Replace(string id)
        {
            var variants = _output.VariantCount(id);
            if (variants > 0)
            {
                HistoryOf(id, variants).ReplacedAt = _now;
            }
            for (var i = _playing.Count - 1; i >= 0; i--)
            {
                if (_playing[i].Sound.Id == id && _now - _playing[i].StartedAt < _settings.ReplaceSeconds)
                {
                    End(_playing[i], _settings.CutSeconds);
                }
            }
        }

        private void End(SoundVoice voice, float seconds)
        {
            _playing.Remove(voice);
            Forget(voice);
            voice.Volume.To(0f, seconds);
            voice.EndsAt = _now + seconds * FadeLengths;
            _ending.Add(voice);
        }

        private void Forget(SoundVoice voice)
        {
            if (voice == _speech)
            {
                _speech = null;
                Levels.Duck(false);
            }
            if (voice.IsLoop && _loops.TryGetValue(voice.LoopKey, out var loop) && loop == voice)
            {
                _loops.Remove(voice.LoopKey);
            }
        }

        private void Release(SoundVoice voice)
        {
            _output.Stop(voice.Channel);
            voice.Sound = null;
            _free.Push(voice);
        }

        private int Pick(int variants, int last)
        {
            if (variants == 1)
            {
                return 0;
            }
            if (last == AnyVariant)
            {
                return RandomBelow(variants);
            }
            var picked = RandomBelow(variants - 1);
            return picked >= last ? picked + 1 : picked;
        }

        // A random number just under 1 can round up to it.
        private int RandomBelow(int count)
        {
            return Math.Min(count - 1, (int)(_random() * count));
        }

        private SoundHistory HistoryOf(string id, int variants)
        {
            if (!_history.TryGetValue(id, out var history))
            {
                history = new SoundHistory(variants, _settings.CrowdPerSecond);
                _history[id] = history;
            }
            return history;
        }
    }
}

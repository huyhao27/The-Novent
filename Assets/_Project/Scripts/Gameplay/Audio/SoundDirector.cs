using System;
using System.Collections.Generic;
using UnityEngine;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Audio;
using Novent.Gameplay.Shared.Events;

namespace Novent.Gameplay.Audio
{
    /// <summary>
    /// Everything that is heard on this machine: feeds the triggers, the voice and the music once a frame.
    /// Sound never changes the game and is not synced.
    /// </summary>
    public sealed class SoundDirector : IDisposable
    {
        private readonly SoundWorld _world;
        private readonly SoundMixer _mixer;
        private readonly VoiceDirector _voice;
        private readonly MusicDirector _music;
        private readonly MusicCues _musicCues;
        private readonly FlightSounds _flight;
        private readonly CreatureSounds _creatures;
        private readonly StationSounds _station;
        private readonly PortSounds _port;
        private readonly UiSounds _ui;
        private readonly Dictionary<string, (WorldSoundEvent Cue, string Key, double Expires)> _remoteLoops = new();
        private readonly List<string> _expiredLoops = new();
        private string _dialogueLine;
        private double _now;

        /// <param name="random">0 (included) to 1 (excluded). Only changes how things sound, never the game.</param>
        public SoundDirector(
            SoundWorld world, ISoundOutput output, IMusicOutput musicOutput,
            MixLevels levels, MixSettings mix, MusicSettings music, CueSettings cues, Func<float> random)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _mixer = new SoundMixer(output, levels, mix, random);
            _voice = new VoiceDirector(_mixer, cues, random);
            _music = new MusicDirector(musicOutput, music, random);
            _musicCues = new MusicCues(world, _music, music);
            _flight = new FlightSounds(world, _mixer, _voice, cues, random);
            _creatures = new CreatureSounds(world, _mixer, cues);
            _station = new StationSounds(world, _mixer, cues);
            _port = new PortSounds(world, _mixer, _voice, cues);
            _ui = new UiSounds(_mixer, cues);
            EventBus<DialogueLineShownEvent>.Subscribe(HandleLine);
            EventBus<WorldSoundEvent>.Subscribe(HandleWorldSound);
        }

        public MixLevels Levels => _mixer.Levels;

        public int VoiceCount => _mixer.VoiceCount;

        public void Dispose()
        {
            EventBus<DialogueLineShownEvent>.Unsubscribe(HandleLine);
            EventBus<WorldSoundEvent>.Unsubscribe(HandleWorldSound);
            _ui.Dispose();
            _port.Dispose();
            _station.Dispose();
            _creatures.Dispose();
            _flight.Dispose();
            _musicCues.Dispose();
        }

        /// <param name="audioTime">The clock the output schedules by, seconds.</param>
        /// <param name="levels">Null = full volume.</param>
        public void Step(float deltaTime, double audioTime, IAudioLevels levels, bool isShowingFilm = false)
        {
            _now += deltaTime;
            FollowRemoteLoops();
            _mixer.Levels.Follow(levels);
            _voice.Step(deltaTime);
            _voice.Show(isShowingFilm ? null : _dialogueLine ?? (_port.IsTikkoThanking ? PortSounds.ThanksLine : null));
            _port.Step(deltaTime);
            _flight.Step(deltaTime);
            _creatures.Step(deltaTime);
            _station.Step(deltaTime, isShowingFilm);
            _ui.Step(deltaTime, levels);
            _music.Step(audioTime, _musicCues.Look(isShowingFilm || _mixer.Levels.IsMusicOff, _voice.SceneLine != null));
            _mixer.Step(deltaTime);
        }

        private bool IsNear(WorldSoundEvent cue)
        {
            var place = _world.Flyer != null ? _world.Map?.Current?.Id : _world.Place;
            var listener = _world.Flyer?.Position ?? _world.Interactions?.Actor?.Position;
            return place == cue.Place && listener.HasValue
                && Vector2.Distance(listener.Value, cue.Position) <= SoundWorld.HearingRange;
        }

        private void HandleWorldSound(WorldSoundEvent cue)
        {
            if (_world.Session?.IsHost != false)
            {
                return;
            }
            if (cue.FadeSeconds > 0f)
            {
                var key = _remoteLoops.TryGetValue(cue.Id, out var previous) ? previous.Key : "world:" + cue.Id;
                _remoteLoops[cue.Id] = (cue, key, _now + 0.35);
            }
            else if (IsNear(cue))
            {
                _mixer.Play(cue.Id, cue.Variant, volume: cue.Volume, pitch: cue.Pitch);
            }
        }

        private void FollowRemoteLoops()
        {
            foreach (var pair in _remoteLoops)
            {
                var (cue, key, expires) = pair.Value;
                var isExpired = _now >= expires || _world.Session?.IsHost != false;
                _mixer.LoopLayer(cue.Id, key, !isExpired && IsNear(cue) ? cue.Volume : 0f,
                    cue.Pitch, cue.FadeSeconds);
                if (isExpired)
                {
                    _expiredLoops.Add(pair.Key);
                }
            }
            foreach (var id in _expiredLoops)
            {
                _remoteLoops.Remove(id);
            }
            _expiredLoops.Clear();
        }

        private void HandleLine(DialogueLineShownEvent e)
        {
            _dialogueLine = e.LineId;
        }
    }
}

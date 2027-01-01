using System;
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
        private string _dialogueLine;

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
            _flight = new FlightSounds(world, _mixer, _voice, cues);
            _creatures = new CreatureSounds(world, _mixer, cues);
            _station = new StationSounds(world, _mixer, cues);
            _port = new PortSounds(world, _mixer, _voice, cues);
            _ui = new UiSounds(_mixer, cues);
            EventBus<DialogueLineShownEvent>.Subscribe(HandleLine);
        }

        public MixLevels Levels => _mixer.Levels;

        public int VoiceCount => _mixer.VoiceCount;

        public void Dispose()
        {
            EventBus<DialogueLineShownEvent>.Unsubscribe(HandleLine);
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
            _mixer.Levels.Follow(levels);
            _voice.Step(deltaTime);
            _port.Step();
            _voice.Show(isShowingFilm ? null : _dialogueLine ?? (_port.IsTikkoThanking ? PortSounds.ThanksLine : null));
            _flight.Step(deltaTime);
            _creatures.Step(deltaTime);
            if (!isShowingFilm)
            {
                _station.Step(deltaTime);
            }
            _music.Step(audioTime, _musicCues.Look(isShowingFilm || _mixer.Levels.IsMusicOff, _voice.SceneLine != null));
            _mixer.Step(deltaTime);
        }

        private void HandleLine(DialogueLineShownEvent e)
        {
            _dialogueLine = e.LineId;
        }
    }
}

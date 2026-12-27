using System;
using Novent.Gameplay.Shared.Common;
using UnityEngine;

namespace Novent.Gameplay.Audio
{
    /// <summary>
    /// Chooses song, layers and tone from where the player is. In the station every repaired room adds its
    /// instrument; outside the arrangement follows depth, danger, Oxy and the way home.
    /// </summary>
    public sealed class MusicDirector
    {
        private const float StartSeconds = 0.3f;
        private const float RoomSeconds = 0.7f;
        private const float LeaveStationSeconds = 1.5f;
        private const float LeaveVoidSeconds = 2f;
        private const float RoundEndSeconds = 3f;
        private const float SwitchOffSeconds = 0.3f;

        private readonly IMusicOutput _output;
        private readonly MusicSettings _settings;
        private readonly Func<float> _random;
        private readonly PhraseQueue _phrases;
        private readonly VoidArrangement _void;

        private string _song;
        private string _lastSong;
        private bool _isPlaying;
        private bool _wasOn;
        private double _origin;
        private double _startAt;
        private double _roundEnd;
        private double _leftStationAt = double.NegativeInfinity;

        public MusicDirector(IMusicOutput output, MusicSettings settings, Func<float> random)
        {
            _output = output ?? throw new ArgumentNullException(nameof(output));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _phrases = new PhraseQueue(output, random);
            _void = new VoidArrangement(output, settings, random);
        }

        /// <summary>The song chosen, playing or about to.</summary>
        public string Song => _song;

        public bool IsPlaying => _isPlaying;

        public VoidPhase VoidPhase => _void.Phase;

        /// <summary>Answers an event with a phrase on the next beat.</summary>
        public void Answer(string phraseId)
        {
            _phrases.Add(phraseId);
        }

        public void Step(double now, in MusicScene scene)
        {
            if (!scene.IsOn)
            {
                SwitchOff();
                return;
            }
            _wasOn = true;
            if (scene.Song != _song)
            {
                ChangeSong(now, scene.Song);
            }
            SetTone(now, scene);
            _phrases.Step(now, _isPlaying ? _origin : null, _song == MusicIds.Station ? _settings.StationGrid : _settings.VoidGrid);
            _void.Watch(now, scene.IsInDanger);
            if (_song == null || now < _startAt || !(_isPlaying || TryStart(now, scene)))
            {
                return;
            }
            if (_song == MusicIds.Station)
            {
                StepStation(now, scene);
            }
            else
            {
                _void.Step(now, _output.LengthOf(_song), scene);
            }
        }

        private void SwitchOff()
        {
            if (!_wasOn)
            {
                return;
            }
            _wasOn = false;
            _output.StopSong(SwitchOffSeconds);
            _output.StopAll();
            _phrases.Clear();
            _isPlaying = false;
            _song = null;
            _lastSong = null;
        }

        private void ChangeSong(double now, string song)
        {
            var isLeavingStation = _song == MusicIds.Station;
            if (isLeavingStation)
            {
                _leftStationAt = now;
            }
            if (_isPlaying)
            {
                _output.StopSong(isLeavingStation ? LeaveStationSeconds : LeaveVoidSeconds);
                _isPlaying = false;
            }
            _song = song;
            _startAt = now + (song == MusicIds.Void && _lastSong == MusicIds.Station ? Between(_settings.LeaveRest) : 0f);
            _lastSong = song ?? _lastSong;
            _void.Reset();
        }

        private void SetTone(double now, in MusicScene scene)
        {
            var isGoingOut = _song != MusicIds.Station && now < _leftStationAt + LeaveStationSeconds;
            var isMuffled = _song == MusicIds.Void && scene.Oxygen <= _settings.MuffleOxygen;
            var cutoff = isGoingOut || scene.IsPaused ? _settings.PauseCutoff
                : isMuffled ? _settings.MuffleCutoff
                : _settings.OpenCutoff;
            var level = scene.IsPaused ? _settings.PauseLevel : scene.IsInDialogue ? _settings.DialogueLevel : 1f;
            _output.SetTone(level, cutoff);
        }

        private bool TryStart(double now, in MusicScene scene)
        {
            var length = _output.LengthOf(_song);
            if (length <= 0f)
            {
                return false;
            }
            var offset = _song == MusicIds.Void ? length - _settings.VoidPickup : 0f;
            _origin = _output.StartSong(_song, offset);
            _isPlaying = true;
            _roundEnd = now + length;
            if (_song == MusicIds.Station)
            {
                SetStationLayers(scene, StartSeconds);
            }
            return true;
        }

        private void StepStation(double now, in MusicScene scene)
        {
            if (now < _roundEnd)
            {
                SetStationLayers(scene, RoomSeconds);
                return;
            }
            _output.StopSong(RoundEndSeconds);
            _isPlaying = false;
            _startAt = now + Between(_settings.StationRest);
        }

        private void SetStationLayers(in MusicScene scene, float seconds)
        {
            var level = _settings.StationLevel;
            var workshop = scene.RoomId == GameIds.RoomWorkshop ? _settings.WorkshopEmphasis : 1f;
            var comms = scene.RoomId == GameIds.RoomComms ? _settings.CommsEmphasis : 1f;
            _output.SetLayer(MusicIds.Keys, level, seconds);
            _output.SetLayer(MusicIds.Bass, scene.HasMooring ? level : 0f, seconds);
            _output.SetLayer(MusicIds.Mallet, scene.HasWorkshop ? level * workshop : 0f, seconds);
            _output.SetLayer(MusicIds.Flute, scene.HasComms ? level * comms : 0f, seconds);
            _output.SetLayer(MusicIds.Percussion, scene.HasPort ? level : 0f, seconds);
            _output.SetLayer(MusicIds.KeysFull, scene.HasEngine ? level : 0f, seconds);
        }

        private float Between(Vector2 range)
        {
            return Mathf.Lerp(range.x, range.y, _random());
        }
    }
}

using System;
using Novent.Gameplay.Audio;
using Novent.Gameplay.Shared.Common;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Audio
{
    public class MusicDirectorTests
    {
        private FakeMusicOutput _output;
        private MusicSettings _settings;
        private MusicDirector _music;
        private MusicScene _scene;
        private double _now;

        [SetUp]
        public void SetUp()
        {
            _now = 100.0;
            _output = new FakeMusicOutput();
            _settings = new MusicSettings();
            _music = new MusicDirector(_output, _settings, () => 0f);
            _scene = new MusicScene { IsOn = true, Song = MusicIds.Station, Oxygen = 1f, HomeDistance = 200f };
        }

        [Test]
        public void Station_EveryWorkingRoom_AddsItsInstrument()
        {
            _scene.HasMooring = true;
            Wait(1f);
            Assert.That(_output.Song, Is.EqualTo(MusicIds.Station));
            Assert.That(_output.Layers[MusicIds.Keys], Is.EqualTo(_settings.StationLevel));
            Assert.That(_output.Layers[MusicIds.Bass], Is.EqualTo(_settings.StationLevel));
            Assert.That(_output.Layers[MusicIds.Mallet], Is.Zero);

            _scene.HasWorkshop = true;
            _scene.RoomId = GameIds.RoomWorkshop;
            Wait(0.1f);

            Assert.That(_output.Layers[MusicIds.Mallet],
                Is.EqualTo(_settings.StationLevel * _settings.WorkshopEmphasis).Within(0.001f));
        }

        [Test]
        public void Station_RoundOver_RestsAndPlaysAgain()
        {
            Wait(FakeMusicOutput.Length + 1f);
            Assert.That(_music.IsPlaying, Is.False);

            Wait(_settings.StationRest.x + 1f);

            Assert.That(_music.IsPlaying, Is.True);
        }

        [Test]
        public void GoingOut_MusicRestsThenStartsJustBeforeItsLoop()
        {
            Wait(1f);
            _scene.Song = MusicIds.Void;
            Wait(1f);
            Assert.That(_output.Song, Is.Null);
            Assert.That(_output.Cutoff, Is.EqualTo(_settings.PauseCutoff));

            Wait(_settings.LeaveRest.x + 1f);

            Assert.That(_output.Song, Is.EqualTo(MusicIds.Void));
            Assert.That(_output.Offset, Is.EqualTo(FakeMusicOutput.Length - _settings.VoidPickup).Within(0.001f));
            Assert.That(_output.Cutoff, Is.EqualTo(_settings.OpenCutoff));
        }

        [Test]
        public void NoSong_FadesTheRunningOneOut()
        {
            Wait(1f);
            _scene.Song = null;
            Wait(1f);

            Assert.That(_output.Song, Is.Null);
            Assert.That(_music.IsPlaying, Is.False);
        }

        [Test]
        public void Tone_PauseAndDialogue_LowerTheMusic()
        {
            _scene.IsInDialogue = true;
            Wait(0.1f);
            Assert.That(_output.Level, Is.EqualTo(_settings.DialogueLevel));

            _scene.IsPaused = true;
            Wait(0.1f);

            Assert.That(_output.Level, Is.EqualTo(_settings.PauseLevel));
            Assert.That(_output.Cutoff, Is.EqualTo(_settings.PauseCutoff));
        }

        [Test]
        public void Void_LowOxygen_DropsTheThemeThenMuffles()
        {
            GoOut();
            Assert.That(_output.Layers[MusicIds.Theme], Is.GreaterThan(0f));

            _scene.Oxygen = 0.4f;
            Wait(0.1f);
            Assert.That(_output.Layers[MusicIds.Theme], Is.Zero);
            Assert.That(_output.Cutoff, Is.EqualTo(_settings.OpenCutoff));

            _scene.Oxygen = 0.2f;
            Wait(0.1f);
            Assert.That(_output.Cutoff, Is.EqualTo(_settings.MuffleCutoff));
        }

        [Test]
        public void Void_Danger_StaysAWhileAfterwards()
        {
            GoOut();
            _scene.IsInDanger = true;
            Wait(0.1f);
            _scene.IsInDanger = false;
            Wait(_settings.DangerHold - 1f);
            Assert.That(_output.Layers[MusicIds.Danger], Is.GreaterThan(0f));

            Wait(2f);

            Assert.That(_output.Layers[MusicIds.Danger], Is.Zero);
        }

        [Test]
        public void Void_ComingCloser_BringsTheHomeLayer()
        {
            GoOut();
            Assert.That(_output.Layers[MusicIds.Home], Is.Zero);

            _scene.HomeDistance = _settings.HomeFullDistance;
            Wait(0.1f);

            Assert.That(_output.Layers[MusicIds.Home], Is.EqualTo(_settings.VoidLevel).Within(0.001f));
        }

        [Test]
        public void Void_AfterARound_ThemeRestsAndASecondRoundEndsInSilence()
        {
            GoOut();
            Wait(FakeMusicOutput.Length);
            Assert.That(_music.VoidPhase, Is.EqualTo(VoidPhase.Rest));
            Assert.That(_output.Layers[MusicIds.Pad], Is.GreaterThan(0f));

            Wait(_settings.ThemeRest.x);
            Assert.That(_music.VoidPhase, Is.EqualTo(VoidPhase.Theme));
            Wait(FakeMusicOutput.Length);

            Assert.That(_music.VoidPhase, Is.EqualTo(VoidPhase.Silence));
            Assert.That(_output.Layers[MusicIds.Pad], Is.Zero);
        }

        [Test]
        public void Void_AnotherArea_BringsTheThemeBackAndItsLayers()
        {
            _scene.AreaId = MusicIds.Mid;
            GoOut();
            Wait(FakeMusicOutput.Length);
            Assert.That(_music.VoidPhase, Is.EqualTo(VoidPhase.Rest));

            _scene.AreaId = MusicIds.Far;
            Wait(_settings.AreaDelay + 0.5f);

            Assert.That(_music.VoidPhase, Is.EqualTo(VoidPhase.Theme));
            Assert.That(_output.Layers[MusicIds.Far], Is.GreaterThan(0f));
        }

        [Test]
        public void Answer_SeveralAtOnce_TheMostImportantPlaysOnTheBeat()
        {
            _output.Origin = 100.0;
            Wait(1f);
            _music.Answer(MusicIds.PhraseNewDay);
            _music.Answer(MusicIds.PhraseRepairPrefix + GameIds.RoomWorkshop);
            _music.Answer(MusicIds.PhraseBlueprint);
            Wait(5f);

            Assert.That(_output.Phrases, Is.EqualTo(new[] { MusicIds.PhraseRepairPrefix + GameIds.RoomWorkshop }));
            var beats = (_output.PhraseAt - 100.0) / _settings.StationGrid;
            Assert.That(beats, Is.EqualTo(Math.Round(beats)).Within(0.0001));
        }

        [Test]
        public void Off_StopsAndComesBackFromTheStart()
        {
            Wait(1f);
            _scene.IsOn = false;
            Wait(1f);
            Assert.That(_output.Song, Is.Null);

            _scene.IsOn = true;
            Wait(0.1f);

            Assert.That(_output.Song, Is.EqualTo(MusicIds.Station));
        }

        [Test]
        public void MissingFiles_AreSilentUntilTheyAreThere()
        {
            _output.HasFiles = false;
            Assert.DoesNotThrow(() => Wait(5f));

            Assert.That(_music.IsPlaying, Is.False);
        }

        private void GoOut()
        {
            _scene.Song = MusicIds.Void;
            Wait(0.5f);
            Assert.That(_output.Song, Is.EqualTo(MusicIds.Void));
        }

        private void Wait(float seconds)
        {
            for (var left = seconds; left > 0.001f; left -= 0.05f)
            {
                _now += 0.05;
                _music.Step(_now, _scene);
            }
        }
    }
}

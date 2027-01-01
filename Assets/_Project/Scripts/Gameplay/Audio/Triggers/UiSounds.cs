using System;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Audio;
using Novent.Gameplay.Shared.Events;

namespace Novent.Gameplay.Audio
{
    /// <summary>Buttons, panels and hints.</summary>
    public sealed class UiSounds : IDisposable
    {
        private const int HoverVariant = 3;
        private const int ConfirmVariant = 4;
        private const int BackVariant = 5;
        private const int PressVariants = 3;

        private readonly ISounds _sounds;
        private readonly CueSettings _settings;
        private int _press;
        private (int Master, int Effects, int Warnings)? _levels;
        private string _preview;
        private double _now;
        private double _previewAt;
        private double? _lanternAt;
        private bool _isClosingForGood;

        public UiSounds(ISounds sounds, CueSettings settings)
        {
            _sounds = sounds;
            _settings = settings;
            EventBus<UiCueEvent>.Subscribe(HandleCue);
            EventBus<TripStartedEvent>.Subscribe(HandleTripStarted);
            EventBus<DayStartedEvent>.Subscribe(HandleDayStarted);
            EventBus<TradeStartedEvent>.Subscribe(HandleTradeStarted);
        }

        public void Dispose()
        {
            EventBus<UiCueEvent>.Unsubscribe(HandleCue);
            EventBus<TripStartedEvent>.Unsubscribe(HandleTripStarted);
            EventBus<DayStartedEvent>.Unsubscribe(HandleDayStarted);
            EventBus<TradeStartedEvent>.Unsubscribe(HandleTradeStarted);
        }

        public void Step(float deltaTime, IAudioLevels levels)
        {
            _now += deltaTime;
            if (_lanternAt.HasValue && _now >= _lanternAt.Value)
            {
                _sounds.Play(SoundIds.LanternSignal);
                _lanternAt = null;
            }
            if (levels == null)
            {
                _levels = null;
                _preview = null;
                return;
            }
            var next = (levels.MasterVolume, levels.EffectsVolume, levels.WarningsVolume);
            if (_levels is { } previous && previous != next)
            {
                if (previous.Warnings != next.WarningsVolume)
                {
                    _preview = SoundIds.OxyBeep;
                    _previewAt = _now + 0.25;
                }
                else if (previous.Master != next.MasterVolume || previous.Effects != next.EffectsVolume)
                {
                    _preview = SoundIds.UiVolumeTest;
                    _previewAt = _now + 0.25;
                }
            }
            _levels = next;
            if (_preview != null && _now >= _previewAt)
            {
                _sounds.Play(_preview);
                _preview = null;
            }
        }

        private void HandleCue(UiCueEvent e)
        {
            switch (e.Cue)
            {
                case UiCue.Press:
                    // The first three clips are takes of the same click; the rest mean something else.
                    _press = (_press + 1) % PressVariants;
                    _sounds.Play(SoundIds.UiClick, _press);
                    break;
                case UiCue.Confirm:
                    _sounds.Play(SoundIds.UiClick, ConfirmVariant);
                    break;
                case UiCue.Back:
                    _sounds.Play(SoundIds.UiClick, BackVariant);
                    break;
                case UiCue.Hover:
                    _sounds.Play(SoundIds.UiClick, HoverVariant, _settings.HoverVolume);
                    break;
                case UiCue.PanelOpened:
                    _isClosingForGood = false;
                    _sounds.Play(SoundIds.UiPanelOpen, replaces: SoundIds.UiClick);
                    break;
                case UiCue.PanelClosed:
                    if (!_isClosingForGood)
                    {
                        _sounds.Play(SoundIds.UiPanelClose, replaces: SoundIds.UiClick);
                    }
                    _isClosingForGood = false;
                    break;
                case UiCue.DialogueAdvanced:
                    _sounds.Play(SoundIds.UiDialogAdvance, replaces: SoundIds.UiClick);
                    break;
                case UiCue.HintShown:
                    _sounds.Play(SoundIds.UiTutorialPop);
                    break;
                case UiCue.ConfirmBoxOpened:
                    _sounds.Play(SoundIds.UiConfirmBoxOpen, replaces: SoundIds.UiClick);
                    break;
                case UiCue.TradeReportOpened:
                    _sounds.Play(SoundIds.TradeSummary, replaces: SoundIds.UiClick);
                    break;
                case UiCue.ChapterEndOpened:
                    _lanternAt = _now + 1;
                    break;
                case UiCue.NotEnoughTally:
                    _sounds.Play(SoundIds.UiNotEnoughTally);
                    break;
            }
        }

        // Leaving, sleeping and opening the port close their panel too, but have a sound of their own.
        private void HandleTripStarted(TripStartedEvent e)
        {
            _isClosingForGood = true;
        }

        private void HandleDayStarted(DayStartedEvent e)
        {
            _isClosingForGood = true;
        }

        private void HandleTradeStarted(TradeStartedEvent e)
        {
            _isClosingForGood = true;
        }
    }
}

using System;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Expedition;

namespace Novent.Gameplay.Audio
{
    /// <summary>On foot in the station and the port, and what the crew does there: steps, repairs, crafting, the day.</summary>
    public sealed class StationSounds : IDisposable
    {
        private readonly SoundWorld _world;
        private readonly ISounds _sounds;
        private readonly CueSettings _settings;

        private float _nightLeft;

        public StationSounds(SoundWorld world, ISounds sounds, CueSettings settings)
        {
            _world = world;
            _sounds = sounds;
            _settings = settings;
            EventBus<FootstepEvent>.Subscribe(HandleFootstep);
            EventBus<RoomRepairedEvent>.Subscribe(HandleRepaired);
            EventBus<ItemCraftedEvent>.Subscribe(HandleCrafted);
            EventBus<ItemBoughtEvent>.Subscribe(HandleBought);
            EventBus<TripStartedEvent>.Subscribe(HandleTripStarted);
            EventBus<TripEndedEvent>.Subscribe(HandleTripEnded);
            EventBus<DayStartedEvent>.Subscribe(HandleDayStarted);
        }

        public void Dispose()
        {
            EventBus<FootstepEvent>.Unsubscribe(HandleFootstep);
            EventBus<RoomRepairedEvent>.Unsubscribe(HandleRepaired);
            EventBus<ItemCraftedEvent>.Unsubscribe(HandleCrafted);
            EventBus<ItemBoughtEvent>.Unsubscribe(HandleBought);
            EventBus<TripStartedEvent>.Unsubscribe(HandleTripStarted);
            EventBus<TripEndedEvent>.Unsubscribe(HandleTripEnded);
            EventBus<DayStartedEvent>.Unsubscribe(HandleDayStarted);
        }

        public void Step(float deltaTime)
        {
            var isInside = _world.IsInGame && !_world.IsOut;
            if (_nightLeft > 0f)
            {
                _nightLeft -= deltaTime;
                if (_nightLeft <= 0f && isInside)
                {
                    _sounds.Play(SoundIds.AirlockBreath, volume: _settings.MorningVolume);
                }
            }
            _sounds.Loop(SoundIds.AmbienceStationHum,
                !isInside ? 0f : _nightLeft > 0f ? _settings.NightHum : 1f, seconds: 0.6f);
        }

        // Published by the walking body when a foot comes down, so sound and picture match.
        private void HandleFootstep(FootstepEvent e)
        {
            _sounds.Play(SoundIds.Step, volume: e.IsRunning ? _settings.RunStepVolume : 1f);
        }

        private void HandleRepaired(RoomRepairedEvent e)
        {
            _sounds.Play(SoundIds.RepairConfirm);
            _sounds.Play(SoundIds.RoomOnline);
        }

        private void HandleCrafted(ItemCraftedEvent e)
        {
            _sounds.Play(SoundIds.CraftDone, replaces: SoundIds.UiClick);
        }

        private void HandleBought(ItemBoughtEvent e)
        {
            _sounds.Play(SoundIds.UiPurchaseDone, replaces: SoundIds.UiClick);
        }

        private void HandleTripStarted(TripStartedEvent e)
        {
            _sounds.Play(SoundIds.AirlockCycle);
        }

        private void HandleTripEnded(TripEndedEvent e)
        {
            _sounds.Play(e.Result.Outcome switch
            {
                TripOutcome.Returned => SoundIds.ReturnStation,
                TripOutcome.Abandoned => SoundIds.AirlockBreath,
                _ => SoundIds.ExpeditionFail
            });
        }

        private void HandleDayStarted(DayStartedEvent e)
        {
            _nightLeft = _settings.NightSeconds;
            _sounds.Play(SoundIds.DayEnd);
        }
    }
}

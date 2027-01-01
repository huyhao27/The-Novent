using System;
using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Flow;
using UnityEngine;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Station;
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

        private static readonly (string Room, string Sound, string Layer)[] s_rooms =
        {
            (StationRooms.CryoPods, SoundIds.AmbienceRoomSleep, "sleep.2"),
            (StationRooms.Airlock, SoundIds.AmbienceRoomAirlock, "airlock.2"),
            (StationRooms.Storage, SoundIds.AmbienceRoomStorage, "storage.2"),
            (GameIds.RoomMooring, SoundIds.AmbienceRoomAnchor, "anchor.2"),
            (GameIds.RoomWorkshop, SoundIds.AmbienceRoomWorkshop, "workshop.2"),
            (GameIds.RoomComms, SoundIds.AmbienceRoomComms, "comms.2"),
            (GameIds.RoomPort, SoundIds.AmbienceRoomPort, "port.2"),
            (GameIds.RoomEngine, SoundIds.AmbienceRoomEngine, "engine.2")
        };

        private string _room;
        private bool _knowsRoom;
        private bool _isSleeping;
        private double _now;
        private double _doorAt = double.NegativeInfinity;
        private int? _blueprints;
        private readonly Dictionary<PlayerId, (string Room, double SoundAt)> _otherRooms = new();

        public StationSounds(SoundWorld world, ISounds sounds, CueSettings settings)
        {
            _world = world;
            _sounds = sounds;
            _settings = settings;
            EventBus<FootstepEvent>.Subscribe(HandleFootstep);
            EventBus<RoomRepairedEvent>.Subscribe(HandleRepaired);
            EventBus<ItemCraftedEvent>.Subscribe(HandleCrafted);
            EventBus<EquipmentUpgradedEvent>.Subscribe(HandleEquipmentUpgraded);
            EventBus<ItemBoughtEvent>.Subscribe(HandleBought);
            EventBus<TripStartedEvent>.Subscribe(HandleTripStarted);
            EventBus<TripEndedEvent>.Subscribe(HandleTripEnded);
            EventBus<StationRoomEnteredEvent>.Subscribe(HandleStationRoomEntered);
            EventBus<WorldOpenedEvent>.Subscribe(HandleWorldOpened);
            EventBus<DialogueLineShownEvent>.Subscribe(HandleDialogueLineShown);
            EventBus<SleepStartedEvent>.Subscribe(HandleSleepStarted);
            EventBus<SleepEndedEvent>.Subscribe(HandleSleepEnded);
        }

        public void Dispose()
        {
            EventBus<FootstepEvent>.Unsubscribe(HandleFootstep);
            EventBus<RoomRepairedEvent>.Unsubscribe(HandleRepaired);
            EventBus<ItemCraftedEvent>.Unsubscribe(HandleCrafted);
            EventBus<EquipmentUpgradedEvent>.Unsubscribe(HandleEquipmentUpgraded);
            EventBus<ItemBoughtEvent>.Unsubscribe(HandleBought);
            EventBus<TripStartedEvent>.Unsubscribe(HandleTripStarted);
            EventBus<TripEndedEvent>.Unsubscribe(HandleTripEnded);
            EventBus<StationRoomEnteredEvent>.Unsubscribe(HandleStationRoomEntered);
            EventBus<WorldOpenedEvent>.Unsubscribe(HandleWorldOpened);
            EventBus<DialogueLineShownEvent>.Unsubscribe(HandleDialogueLineShown);
            EventBus<SleepStartedEvent>.Unsubscribe(HandleSleepStarted);
            EventBus<SleepEndedEvent>.Unsubscribe(HandleSleepEnded);
        }

        public void Step(float deltaTime, bool isShowingFilm = false)
        {
            _now += deltaTime;
            if (_world.IsInGame && _world.Storage != null)
            {
                var blueprints = 0;
                foreach (var item in _world.Storage.Items)
                {
                    if (item.Key.StartsWith(GameIds.BlueprintPrefix, StringComparison.Ordinal))
                    {
                        blueprints += item.Value;
                    }
                }
                if (blueprints > _blueprints)
                {
                    _sounds.Play(SoundIds.BlueprintUnlock);
                }
                _blueprints = blueprints;
            }
            var isInside = _world.IsInGame && !_world.IsOut && !isShowingFilm;
            if (isInside)
            {
                ListenToRemoteDoors();
            }
            else
            {
                _otherRooms.Clear();
            }
            var room = _world.Port != null || _world.Place == nameof(GameScene.Port) ? GameIds.RoomPort : _room;
            var level = !isInside ? 0f : _isSleeping ? _settings.NightHum : 1f;
            _sounds.Loop(SoundIds.AmbienceStationHum, level, seconds: 0.6f);
            foreach (var entry in s_rooms)
            {
                var volume = entry.Room == room ? level : 0f;
                _sounds.Loop(entry.Sound, volume, seconds: 0.6f);
                _sounds.LoopLayer(entry.Sound, entry.Layer, volume, 0.83f, 0.6f);
            }
        }

        private void ListenToRemoteDoors()
        {
            if (_world.Place != nameof(GameScene.Station) || _world.RemoteWalkers == null
                || _world.Interactions?.Actor is not { } listener)
            {
                _otherRooms.Clear();
                return;
            }
            foreach (var other in _world.RemoteWalkers.All)
            {
                if (other.Place != nameof(GameScene.Station))
                {
                    _otherRooms.Remove(other.Owner);
                    continue;
                }
                var at = double.NegativeInfinity;
                if (_otherRooms.TryGetValue(other.Owner, out var previous))
                {
                    at = previous.SoundAt;
                    if (previous.Room != other.StationRoom && _now - at >= 1.5
                        && Vector2.Distance(listener.Position, other.Position) <= SoundWorld.HearingRange)
                    {
                        PlayDoor(other.StationRoom);
                        at = _now;
                    }
                }
                _otherRooms[other.Owner] = (other.StationRoom, at);
            }
        }

        private void PlayDoor(string room)
        {
            _sounds.Play(room != null ? SoundIds.RoomDoorOpen : SoundIds.RoomDoorClose, volume: 0.5f);
        }

        private void HandleStationRoomEntered(StationRoomEnteredEvent e)
        {
            if (_knowsRoom && _room != e.RoomId && _world.IsInGame && !_world.IsOut && _world.Port == null
                && _now - _doorAt >= 1.5)
            {
                PlayDoor(e.RoomId);
                _doorAt = _now;
            }
            _room = e.RoomId;
            _knowsRoom = true;
        }

        private void HandleWorldOpened(WorldOpenedEvent e)
        {
            _room = null;
            _knowsRoom = false;
            _isSleeping = false;
            _blueprints = null;
            _otherRooms.Clear();
            _doorAt = double.NegativeInfinity;
        }

        private void HandleDialogueLineShown(DialogueLineShownEvent e)
        {
            if (e.SceneId == "UI-05" && e.LineId == "VO_EMB_08")
            {
                _sounds.Play(SoundIds.WakeAlarm);
            }
        }

        private void HandleSleepStarted(SleepStartedEvent e)
        {
            _isSleeping = true;
            _sounds.Play(SoundIds.DayEnd);
        }

        private void HandleSleepEnded(SleepEndedEvent e)
        {
            _isSleeping = false;
            _sounds.Play(SoundIds.AirlockBreath, volume: _settings.MorningVolume);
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
            var isLocal = !e.Crafter.HasValue || e.Crafter.Value == _world.LocalPlayer;
            if (isLocal)
            {
                _sounds.Play(SoundIds.CraftDone, replaces: SoundIds.UiClick);
            }
            var position = isLocal ? _world.Interactions?.Actor?.Position : null;
            if (!isLocal && _world.RemoteWalkers != null)
            {
                foreach (var walker in _world.RemoteWalkers.All)
                {
                    if (walker.Owner == e.Crafter.Value && walker.Place == nameof(GameScene.Station))
                    {
                        position = walker.Position;
                        break;
                    }
                }
            }
            if (position.HasValue)
            {
                EventBus<WorldSoundEvent>.Publish(new WorldSoundEvent(SoundIds.CraftMachine,
                    nameof(GameScene.Station), position.Value));
            }
            if (isLocal || (position.HasValue && _world.Interactions?.Actor is { } listener
                && Vector2.Distance(listener.Position, position.Value) <= SoundWorld.HearingRange))
            {
                _sounds.Play(SoundIds.CraftMachine);
            }
        }

        private void HandleEquipmentUpgraded(EquipmentUpgradedEvent e)
        {
            _sounds.Play(SoundIds.UpgradeDone, replaces: SoundIds.UiClick);
        }

        private void HandleBought(ItemBoughtEvent e)
        {
            _sounds.Play(SoundIds.UiPurchaseDone, replaces: SoundIds.UiClick);
        }

        private void HandleTripStarted(TripStartedEvent e)
        {
            _knowsRoom = false;
            _room = null;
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
    }
}

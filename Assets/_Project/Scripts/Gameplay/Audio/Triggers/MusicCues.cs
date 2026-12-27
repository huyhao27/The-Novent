using System;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.Audio
{
    /// <summary>Tells the music where the player is and which moments deserve a phrase.</summary>
    public sealed class MusicCues : IDisposable
    {
        /// <summary>Waking up is silent: the music starts after it.</summary>
        private const string WakeUpScene = "UI-05";

        private const int BestStars = 3;

        private readonly SoundWorld _world;
        private readonly MusicDirector _music;
        private readonly MusicSettings _settings;

        private string _sceneId;
        private string _roomId;

        public MusicCues(SoundWorld world, MusicDirector music, MusicSettings settings)
        {
            _world = world;
            _music = music;
            _settings = settings;
            EventBus<DialogueLineShownEvent>.Subscribe(HandleLine);
            EventBus<StationRoomEnteredEvent>.Subscribe(HandleRoom);
            EventBus<RoomRepairedEvent>.Subscribe(HandleRepaired);
            EventBus<DayStartedEvent>.Subscribe(HandleDayStarted);
            EventBus<LootCollectedEvent>.Subscribe(HandleLoot);
            EventBus<CreatureCapturedEvent>.Subscribe(HandleCaptured);
        }

        public void Dispose()
        {
            EventBus<DialogueLineShownEvent>.Unsubscribe(HandleLine);
            EventBus<StationRoomEnteredEvent>.Unsubscribe(HandleRoom);
            EventBus<RoomRepairedEvent>.Unsubscribe(HandleRepaired);
            EventBus<DayStartedEvent>.Unsubscribe(HandleDayStarted);
            EventBus<LootCollectedEvent>.Unsubscribe(HandleLoot);
            EventBus<CreatureCapturedEvent>.Unsubscribe(HandleCaptured);
        }

        public MusicScene Look(bool isMusicOff, bool isInDialogue)
        {
            var scene = new MusicScene
            {
                IsOn = !isMusicOff,
                Song = ChooseSong(),
                IsPaused = _world.IsPaused,
                IsInDialogue = isInDialogue,
                HomeDistance = -1f,
                Oxygen = 1f,
                RoomId = _roomId
            };
            var station = _world.IsInGame ? _world.Station : null;
            if (station != null)
            {
                scene.HasMooring = station.IsWorking(GameIds.RoomMooring);
                scene.HasWorkshop = station.IsWorking(GameIds.RoomWorkshop);
                scene.HasComms = station.IsWorking(GameIds.RoomComms);
                scene.HasPort = station.IsWorking(GameIds.RoomPort);
                scene.HasEngine = station.IsWorking(GameIds.RoomEngine);
            }
            if (scene.Song == MusicIds.Void)
            {
                LookAround(ref scene);
            }
            return scene;
        }

        /// <summary>Silent in Cinder, whose sounds tell enough, and in the fight with Scrapmaw.</summary>
        private string ChooseSong()
        {
            if (!_world.IsInGame || _sceneId == WakeUpScene)
            {
                return null;
            }
            if (!_world.IsOut)
            {
                return MusicIds.Station;
            }
            var isFighting = _world.Creatures?.Boss is { IsFighting: true };
            return _world.IsFlying && _world.Map.Current.Id == SceneIds.Belt && !isFighting ? MusicIds.Void : null;
        }

        private void LookAround(ref MusicScene scene)
        {
            var flyer = _world.Flyer;
            var map = _world.Map.Current;
            scene.AreaId = ZoneFinder.Find(map, flyer.Position);
            scene.HomeDistance = Vector2.Distance(flyer.Position, map.Spawn);
            scene.Oxygen = flyer.MaxOxygen > 0f ? flyer.Oxygen / flyer.MaxOxygen : 1f;
            scene.IsInDanger = IsHunted(flyer.Position);
        }

        private bool IsHunted(Vector2 position)
        {
            if (_world.Creatures == null)
            {
                return false;
            }
            var creatures = _world.Creatures.Active;
            for (var i = 0; i < creatures.Count; i++)
            {
                if (CreatureSounds.IsHunting(creatures[i].Mood)
                    && Vector2.Distance(creatures[i].Position, position) < _settings.DangerDistance)
                {
                    return true;
                }
            }
            return false;
        }

        private void HandleLine(DialogueLineShownEvent e)
        {
            _sceneId = e.SceneId;
        }

        private void HandleRoom(StationRoomEnteredEvent e)
        {
            _roomId = e.RoomId;
        }

        private void HandleRepaired(RoomRepairedEvent e)
        {
            _music.Answer(MusicIds.PhraseRepairPrefix + e.RoomId);
        }

        private void HandleDayStarted(DayStartedEvent e)
        {
            _music.Answer(MusicIds.PhraseNewDay);
        }

        private void HandleLoot(LootCollectedEvent e)
        {
            if (e.Player == _world.LocalPlayer && _world.IsOut
                && e.ItemId.StartsWith(GameIds.BlueprintPrefix, StringComparison.Ordinal))
            {
                _music.Answer(MusicIds.PhraseBlueprint);
            }
        }

        private void HandleCaptured(CreatureCapturedEvent e)
        {
            if (e.Player == _world.LocalPlayer && e.Specimen.Stars >= BestStars)
            {
                _music.Answer(MusicIds.PhraseThreeStars);
            }
        }
    }
}

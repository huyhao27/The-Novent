using System;
using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Hazards;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Story;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Gameplay.Audio
{
    /// <summary>The local player outside: thrusters, breath, Oxy warnings, tools, tether, loot and areas.</summary>
    public sealed class FlightSounds : IDisposable
    {
        private const string CargoFullKey = "gear.cargo-full";
        private const string NotWeakKey = "gear.not-weak";
        private const string HeldByOtherKey = "gear.held-by-other";
        private const string BreakableKind = "Node";
        private const int OxygenHalf = 1;

        private readonly SoundWorld _world;
        private readonly ISounds _sounds;
        private readonly VoiceDirector _voice;
        private readonly CueSettings _settings;
        private readonly Func<float> _random;

        private readonly Dictionary<string, double> _hazardAt = new();
        private readonly HashSet<string> _heardToolNotices = new();
        private double _hazardLast = double.NegativeInfinity;
        private double? _thumpAt;
        private bool? _wasInCorridor;
        private bool? _wasDoorOpen;
        private float _lastOxygen;
        private bool _knowsOxygen;
        private string _drillNode;
        private bool _heardRemoteDrill;
        private double _now;
        private double _beepAt;
        private double _bagFullAt;
        private double _zoneAt;
        private double? _slipSince;
        private string _zoneId;
        private bool _wasBraking;
        private float _lastSpeed;
        private bool _hasPicked;
        private bool _hasCaptured;

        public FlightSounds(SoundWorld world, ISounds sounds, VoiceDirector voice, CueSettings settings, Func<float> random = null)
        {
            _world = world;
            _sounds = sounds;
            _voice = voice;
            _settings = settings;
            _random = random ?? (() => 0.5f);
            Forget();
            EventBus<TripStartedEvent>.Subscribe(HandleTripStarted);
            EventBus<PlayerDashedEvent>.Subscribe(HandleDashed);
            EventBus<PlayerHitEvent>.Subscribe(HandleHit);
            EventBus<ToolFiredEvent>.Subscribe(HandleFired);
            EventBus<NodeDamagedEvent>.Subscribe(HandleNodeDamaged);
            EventBus<NodeTakenEvent>.Subscribe(HandleNodeTaken);
            EventBus<DoorOpenedEvent>.Subscribe(HandleDoorOpened);
            EventBus<CreatureResistedEvent>.Subscribe(HandleResisted);
            EventBus<CreatureEscapedEvent>.Subscribe(HandleEscaped);
            EventBus<CreatureCapturedEvent>.Subscribe(HandleCaptured);
            EventBus<PodDeliveredEvent>.Subscribe(HandlePodDelivered);
            EventBus<NoticePostedEvent>.Subscribe(HandleNotice);
            EventBus<LootCollectedEvent>.Subscribe(HandleLoot);
            EventBus<OxygenWarningEvent>.Subscribe(HandleOxygenWarning);
            EventBus<RecallCancelledEvent>.Subscribe(HandleRecallCancelled);
            EventBus<RecallCompletedEvent>.Subscribe(HandleRecallCompleted);
            EventBus<BeaconFoundEvent>.Subscribe(HandleBeaconFound);
            EventBus<CacheUsedEvent>.Subscribe(HandleCacheUsed);
            EventBus<TripEndedEvent>.Subscribe(HandleTripEnded);
            EventBus<TripSceneChangedEvent>.Subscribe(HandleTripSceneChanged);
            EventBus<PlayerDashDeniedEvent>.Subscribe(HandlePlayerDashDenied);
            EventBus<CargoDroppedEvent>.Subscribe(HandleCargoDropped);
        }

        public void Dispose()
        {
            EventBus<TripStartedEvent>.Unsubscribe(HandleTripStarted);
            EventBus<PlayerDashedEvent>.Unsubscribe(HandleDashed);
            EventBus<PlayerHitEvent>.Unsubscribe(HandleHit);
            EventBus<ToolFiredEvent>.Unsubscribe(HandleFired);
            EventBus<NodeDamagedEvent>.Unsubscribe(HandleNodeDamaged);
            EventBus<NodeTakenEvent>.Unsubscribe(HandleNodeTaken);
            EventBus<DoorOpenedEvent>.Unsubscribe(HandleDoorOpened);
            EventBus<CreatureResistedEvent>.Unsubscribe(HandleResisted);
            EventBus<CreatureEscapedEvent>.Unsubscribe(HandleEscaped);
            EventBus<CreatureCapturedEvent>.Unsubscribe(HandleCaptured);
            EventBus<PodDeliveredEvent>.Unsubscribe(HandlePodDelivered);
            EventBus<NoticePostedEvent>.Unsubscribe(HandleNotice);
            EventBus<LootCollectedEvent>.Unsubscribe(HandleLoot);
            EventBus<OxygenWarningEvent>.Unsubscribe(HandleOxygenWarning);
            EventBus<RecallCancelledEvent>.Unsubscribe(HandleRecallCancelled);
            EventBus<RecallCompletedEvent>.Unsubscribe(HandleRecallCompleted);
            EventBus<BeaconFoundEvent>.Unsubscribe(HandleBeaconFound);
            EventBus<CacheUsedEvent>.Unsubscribe(HandleCacheUsed);
            EventBus<TripEndedEvent>.Unsubscribe(HandleTripEnded);
            EventBus<TripSceneChangedEvent>.Unsubscribe(HandleTripSceneChanged);
            EventBus<PlayerDashDeniedEvent>.Unsubscribe(HandlePlayerDashDenied);
            EventBus<CargoDroppedEvent>.Unsubscribe(HandleCargoDropped);
        }

        public void Step(float deltaTime)
        {
            var flyer = _world.IsFlying && !_world.IsPaused ? _world.Flyer : null;
            LoopThrust(flyer);
            LoopTether(flyer, deltaTime);
            LoopAmbience(flyer);
            if (_world.Commands?.Current.FireHeld != true)
            {
                _heardToolNotices.Clear();
            }
            ListenOutside(flyer);
            ListenToDrill(flyer);
            ListenToRecall(flyer);
            if (flyer == null)
            {
                return;
            }
            _now += deltaTime;
            if (_knowsOxygen && flyer.Oxygen > _lastOxygen)
            {
                _sounds.Play(SoundIds.OxyRefill);
            }
            _knowsOxygen = true;
            _lastOxygen = flyer.Oxygen;
            Beep(OxygenShare(flyer));
            Brake(flyer);
            CrossZones(flyer);
            // A capture lands in the bag too and has its own sound.
            if (_hasPicked && !_hasCaptured)
            {
                _sounds.Play(SoundIds.Pickup);
            }
            _hasPicked = false;
            _hasCaptured = false;
        }

        private static float OxygenShare(IFlyer flyer)
        {
            return flyer.MaxOxygen > 0f ? flyer.Oxygen / flyer.MaxOxygen : 1f;
        }

        private void LoopThrust(IFlyer flyer)
        {
            var speed = flyer?.OwnVelocity.magnitude ?? 0f;
            var share = speed / _settings.FullThrustSpeed;
            var volume = speed > _settings.MinThrustSpeed ? 0.25f + 0.75f * Mathf.Min(1f, share) : 0f;
            _sounds.Loop(SoundIds.ThrustLoop, volume, 0.92f + 0.12f * Mathf.Min(1.5f, share));
        }

        private void LoopTether(IFlyer flyer, float deltaTime)
        {
            // Mining tools have a beam as well.
            var belt = flyer != null ? _world.Gear?.Belt : null;
            var isHolding = belt != null && belt.IsBeamActive && belt.ActiveToolId == GameIds.PlasmaTether;
            _slipSince = isHolding && belt.IsBeamSlipping ? _slipSince ?? _now + deltaTime : null;
            var isSlipping = _slipSince.HasValue && _now + deltaTime - _slipSince.Value >= _settings.SlipDelay;
            var pitch = 1f + _settings.TetherPitchRise * (isHolding ? belt.CaptureProgress : 0f);
            _sounds.Loop(SoundIds.TetherHoldLoop, isHolding && !isSlipping ? 1f : 0f, pitch, seconds: 0.05f);
            _sounds.Loop(SoundIds.TetherSlip, isSlipping ? 1f : 0f, seconds: 0.05f);
        }

        private void LoopAmbience(IFlyer flyer)
        {
            var breath = 0;
            if (flyer != null)
            {
                var oxygen = OxygenShare(flyer);
                breath = oxygen <= _settings.EmergencyOxygen ? 3
                    : oxygen <= _settings.CriticalOxygen ? 2
                    : oxygen <= _settings.LowOxygen ? 1
                    : 0;
            }
            _sounds.Loop(SoundIds.AmbienceHelmetBreath, flyer != null ? 1f : 0f, variant: breath, seconds: 0.4f);
            var isInBelt = flyer != null && _world.Map.Current.Id == SceneIds.Belt;
            _sounds.Loop(SoundIds.AmbienceVoidOuter, isInBelt ? 1f : 0f, seconds: 0.8f);
        }

        private void ListenOutside(IFlyer flyer)
        {
            var scene = flyer != null ? _world.Map.Current : null;
            var inBelt = scene?.Id == SceneIds.Belt;
            var inCinder = scene?.Id == SceneIds.Cinder;
            var inCorridor = inBelt && scene.ReturnArea is { } corridor && corridor.Contains(flyer.Position);
            _sounds.Loop(SoundIds.AmbienceVoidNight, inBelt && _world.Expedition?.Current?.IsNight == true ? 1f : 0f, seconds: 0.8f);
            _sounds.Loop(SoundIds.AmbienceCinderInterior, inCinder ? 1f : 0f, seconds: 1f);
            _sounds.Loop(SoundIds.AmbienceCoreHum, inCinder && ZoneFinder.Find(scene, flyer.Position) == "C6" ? 1f : 0f, seconds: 1f);
            _sounds.Loop(SoundIds.AmbienceCorridorRadio, inCorridor ? 1f : 0f, seconds: 1f);
            if (inCorridor && _wasInCorridor == false)
            {
                _sounds.Play(SoundIds.CorridorEnter);
            }
            _wasInCorridor = scene != null ? inCorridor : null;

            var doorOpen = inBelt ? _world.RoundDoor?.WantsOpen : null;
            if (doorOpen.HasValue && _wasDoorOpen.HasValue && doorOpen != _wasDoorOpen)
            {
                _sounds.Play(doorOpen.Value ? SoundIds.RoomDoorOpen : SoundIds.RoomDoorClose);
            }
            _wasDoorOpen = doorOpen;

            var isTowing = false;
            var distance = float.PositiveInfinity;
            if (flyer != null)
            {
                ListenToHazards(flyer);
                ListenToEngineDoor(inCinder ? scene : null, flyer.Position);
                var crew = _world.Flyers?.All;
                for (var i = 0; crew != null && i < crew.Count; i++)
                {
                    var other = crew[i];
                    isTowing |= other.TowedPodId != null && Vector2.Distance(flyer.Position, other.Position) <= 8f;
                }
                isTowing |= flyer.TowedPodId != null;
                var pods = _world.Pods?.All;
                for (var i = 0; pods != null && i < pods.Count; i++)
                {
                    var pod = pods[i];
                    if (pod.SceneId == scene.Id && !pod.IsTowed)
                    {
                        distance = Mathf.Min(distance, Vector2.Distance(flyer.Position, pod.Position));
                    }
                }
            }
            else
            {
                _thumpAt = null;
            }
            _sounds.Loop(SoundIds.CryoPodPull, isTowing ? 1f : 0f, seconds: 0.2f);
            _sounds.Loop(SoundIds.PodPulse, distance <= 8f ? 1f - distance / 10f : 0f, seconds: 0.3f);
        }

        private void ListenToEngineDoor(MapScene scene, Vector2 listener)
        {
            var distance = float.PositiveInfinity;
            if (scene != null && _world.Creatures?.Boss?.IsFighting != true
                && _world.Story?.HasFlag(StoryFlags.BossDefeated) != true)
            {
                foreach (var door in scene.Doors)
                {
                    if (door.Id == "D2")
                    {
                        distance = Vector2.Distance(door.Center, listener);
                        break;
                    }
                }
            }
            if (distance > 14f)
            {
                _thumpAt = null;
                return;
            }
            _thumpAt ??= _now + 1;
            if (_now >= _thumpAt)
            {
                _sounds.Play(SoundIds.DoorThumping, volume: Mathf.Max(0.25f, 1f - distance / 16f));
                _thumpAt = _now + 6 + _random() * 8;
            }
        }

        private void ListenToHazards(IFlyer flyer)
        {
            if (_world.Hazards == null || _now - _hazardLast < 1.2)
            {
                return;
            }
            foreach (var hazard in _world.Hazards.Active)
            {
                var sound = hazard.ProfileId switch
                {
                    "H01" => SoundIds.HazardWarnDebris,
                    "H02" => SoundIds.HazardWarnCable,
                    "H03" => SoundIds.HazardWarnPipe,
                    _ => null
                };
                if (sound == null || !hazard.IsPowered || !IsHazardNear(hazard, flyer.Position)
                    || (_hazardAt.TryGetValue(hazard.Id, out var at) && _now - at < 4))
                {
                    continue;
                }
                _hazardAt[hazard.Id] = _hazardLast = _now;
                _sounds.Play(sound);
                break;
            }
        }

        private static bool IsHazardNear(IHazard hazard, Vector2 listener)
        {
            if (hazard.ProfileId != "H01")
            {
                return hazard.Phase == HazardPhase.Warning && hazard.DistanceTo(listener) <= 2f;
            }
            var velocity = hazard.DriftVelocity;
            if (velocity.sqrMagnitude == 0f || hazard.Phase != HazardPhase.Active)
            {
                return false;
            }
            var offset = listener - hazard.Position;
            var seconds = Vector2.Dot(offset, velocity) / velocity.sqrMagnitude;
            return seconds > 0f && seconds <= hazard.WarningSeconds
                && (offset - seconds * velocity).magnitude <= hazard.HalfWidth + 2f;
        }

        private void ListenToDrill(IFlyer flyer)
        {
            var belt = flyer != null ? _world.Gear?.Belt : null;
            var target = belt?.ActiveToolId == GameIds.MiningDrill && belt.IsBeamActive ? belt.BeamTargetId : null;
            if (target != _drillNode)
            {
                if (target != null)
                {
                    _sounds.Play(SoundIds.MineDrillStart);
                }
                else if (flyer != null)
                {
                    _sounds.Play(SoundIds.MineDrillStop);
                }
                _drillNode = target;
            }
            var hearsRemote = false;
            var remoteHasBitten = false;
            var crew = flyer != null ? _world.Flyers?.All : null;
            for (var i = 0; crew != null && i < crew.Count; i++)
            {
                var other = crew[i];
                if (other.Owner != _world.LocalPlayer && other.IsDrilling && IsNearPlayer(other.Owner))
                {
                    hearsRemote = true;
                    remoteHasBitten |= other.HasDrillBitten;
                }
            }
            if (flyer != null && hearsRemote != _heardRemoteDrill)
            {
                _sounds.Play(hearsRemote ? SoundIds.MineDrillStart : SoundIds.MineDrillStop);
            }
            _heardRemoteDrill = hearsRemote;
            _sounds.Loop(SoundIds.MineDrill, (target != null && belt.HasDrillBitten) || remoteHasBitten ? 1f : 0f, seconds: 0.02f);
        }

        private void ListenToRecall(IFlyer flyer)
        {
            var hold = flyer != null ? _world.Interactions?.Hold : null;
            var isRecalling = hold?.Option.Kind == InteractionKinds.Recall;
            var progress = isRecalling ? hold?.Progress : null;
            var crew = flyer != null ? _world.Flyers?.All : null;
            for (var i = 0; crew != null && i < crew.Count; i++)
            {
                var other = crew[i];
                if (other.Owner != _world.LocalPlayer && other.RecallProgress is { } remote && IsNearPlayer(other.Owner))
                {
                    progress = Mathf.Max(progress ?? 0f, remote);
                }
            }
            _sounds.Loop(SoundIds.RecallCharge, progress.HasValue ? 1f : 0f, 1f + 0.5f * (progress ?? 0f), seconds: 0.05f);
        }

        private void HandleBeaconFound(BeaconFoundEvent e)
        {
            if (!_world.IsFlying)
            {
                return;
            }
            foreach (var beacon in _world.Map.Current.Beacons)
            {
                if (beacon.Id == e.BeaconId && Vector2.Distance(_world.Flyer.Position, beacon.Position) <= SoundWorld.HearingRange)
                {
                    _sounds.Play(SoundIds.BeaconFound);
                    break;
                }
            }
        }

        private void HandleCacheUsed(CacheUsedEvent e)
        {
            if (e.Amount > 0f && _world.IsFlying && IsNearPlayer(e.Player))
            {
                _sounds.Play(SoundIds.OxyRefill);
                if (e.Player == _world.LocalPlayer)
                {
                    _knowsOxygen = false;
                }
            }
        }

        private void HandleRecallCancelled(RecallCancelledEvent e)
        {
            if (_world.Flyer is { } listener && Vector2.Distance(listener.Position, e.Position) <= SoundWorld.HearingRange)
            {
                _sounds.Play(SoundIds.RecallCancel);
            }
        }

        private void HandleRecallCompleted(RecallCompletedEvent e)
        {
            PlayWorldCue(SoundIds.RecallComplete, e.Position);
        }

        private void HandleTripEnded(TripEndedEvent e)
        {
            _knowsOxygen = false;
        }

        private void HandleTripSceneChanged(TripSceneChangedEvent e)
        {
            _hazardAt.Clear();
            _wasInCorridor = null;
            _wasDoorOpen = null;
            _thumpAt = null;
            _knowsOxygen = false;
        }

        private void HandlePlayerDashDenied(PlayerDashDeniedEvent e)
        {
            if (e.Player == _world.LocalPlayer)
            {
                _sounds.Play(SoundIds.DashNoOxy);
            }
        }

        private void HandleCargoDropped(CargoDroppedEvent e)
        {
            PlayWorldCue(SoundIds.ItemDrop, e.Position);
        }

        private void PlayWorldCue(string id, Vector2 position)
        {
            if (_world.Map?.Current is { } scene)
            {
                EventBus<WorldSoundEvent>.Publish(new WorldSoundEvent(id, scene.Id, position));
            }
            if (_world.Flyer is { } listener && Vector2.Distance(listener.Position, position) <= SoundWorld.HearingRange)
            {
                _sounds.Play(id);
            }
        }

        private bool IsNearPlayer(PlayerId player)
        {
            return player == _world.LocalPlayer || (_world.Flyer is { } listener && _world.Flyers != null
                && _world.Flyers.TryGet(player, out var source) && Vector2.Distance(listener.Position, source.Position) <= SoundWorld.HearingRange);
        }

        private void Beep(float oxygen)
        {
            var interval = oxygen <= _settings.EmergencyOxygen ? _settings.EmergencyBeepSeconds
                : oxygen <= _settings.CriticalOxygen ? _settings.CriticalBeepSeconds
                : 0f;
            if (interval > 0f && _now - _beepAt >= interval)
            {
                _beepAt = _now;
                _sounds.Play(SoundIds.OxyBeep);
            }
        }

        private void Brake(IFlyer flyer)
        {
            if (flyer.IsBraking && !_wasBraking && _lastSpeed > _settings.MinBrakeSpeed)
            {
                _sounds.Play(SoundIds.Brake, volume: Mathf.Min(1f, 0.5f + _lastSpeed / _settings.FullThrustSpeed / 2f));
            }
            _wasBraking = flyer.IsBraking;
            _lastSpeed = flyer.OwnVelocity.magnitude;
        }

        private void CrossZones(IFlyer flyer)
        {
            var scene = _world.Map.Current;
            var zoneId = scene.Id == SceneIds.Belt ? ZoneFinder.Find(scene, flyer.Position) : null;
            if (zoneId == null || zoneId == _zoneId)
            {
                return;
            }
            if (_zoneId == null)
            {
                _zoneId = zoneId;
                return;
            }
            if (_now - _zoneAt < _settings.ZoneGapSeconds)
            {
                return;
            }
            _zoneId = zoneId;
            _zoneAt = _now;
            _sounds.Play(SoundIds.ZoneCross);
        }

        private void Forget()
        {
            _beepAt = _bagFullAt = _zoneAt = double.NegativeInfinity;
            _slipSince = null;
            _zoneId = null;
            _wasBraking = false;
            _lastSpeed = 0f;
            _hasPicked = false;
            _hasCaptured = false;
        }

        private void HandleTripStarted(TripStartedEvent e)
        {
            Forget();
        }

        private void HandleDashed(PlayerDashedEvent e)
        {
            if (IsNearPlayer(e.Player))
            {
                _sounds.Play(SoundIds.Dash);
            }
        }

        private void HandleHit(PlayerHitEvent e)
        {
            if (e.Player == _world.LocalPlayer && e.Hit.OxygenDamage > 0f)
            {
                _sounds.Play(SoundIds.PlayerHit,
                    volume: e.Hit.OxygenDamage >= _settings.HeavyHitOxygen ? 1f : _settings.LightHitVolume);
            }
        }

        private void HandleFired(ToolFiredEvent e)
        {
            var id = ToolSounds.ShotOf(e.ToolId);
            if (!IsNearPlayer(e.Player) || id == null)
            {
                return;
            }
            _sounds.Play(id);
            var boss = _world.Creatures?.Boss;
            if (boss != null && e.HitId == boss.Id && !boss.IsCoreOpen)
            {
                _sounds.Play(SoundIds.BossArmorClank);
            }
        }

        private void HandleNodeDamaged(NodeDamagedEvent e)
        {
            if (e.ToolId == GameIds.MiningDrill && e.Player == _world.LocalPlayer)
            {
                return;
            }
            var id = ToolSounds.BiteOf(e.ToolId);
            if (IsNearPlayer(e.Player) && id != null)
            {
                _sounds.Play(id);
            }
        }

        private void HandleNodeTaken(NodeTakenEvent e)
        {
            if (_world.IsFlying && Vector2.Distance(_world.Flyer.Position, e.Node.Position) <= SoundWorld.HearingRange)
            {
                if (e.Node.Definition.Kind == BreakableKind)
                {
                    _sounds.Play(SoundIds.MineBreak);
                }
                else if (e.Node.Definition.Kind == "Container")
                {
                    _sounds.Play(SoundIds.ContainerOpen);
                }
            }
        }

        private void HandleDoorOpened(DoorOpenedEvent e)
        {
            var sockets = _world.Map?.Current?.Sockets;
            if (sockets == null)
            {
                return;
            }
            for (var i = 0; i < sockets.Count; i++)
            {
                if (sockets[i].DoorId == e.DoorId)
                {
                    _sounds.Play(SoundIds.DoorUnlock);
                    return;
                }
            }
        }

        private void HandleResisted(CreatureResistedEvent e)
        {
            if (e.Player == _world.LocalPlayer && e.ToolId == GameIds.PlasmaTether)
            {
                _sounds.Play(SoundIds.TetherWeakHit);
            }
        }

        private void HandleEscaped(CreatureEscapedEvent e)
        {
            if (e.Player == _world.LocalPlayer)
            {
                _sounds.Play(SoundIds.TetherBreak);
            }
        }

        private void HandleCaptured(CreatureCapturedEvent e)
        {
            if (e.Player == _world.LocalPlayer)
            {
                _hasCaptured = true;
                _sounds.Play(SoundIds.CaptureSuccess, Mathf.Max(1, e.Specimen.Stars) - 1);
            }
        }

        private void HandlePodDelivered(PodDeliveredEvent e)
        {
            _sounds.Play(SoundIds.PodLock);
        }

        private void HandleNotice(NoticePostedEvent e)
        {
            if (!_world.IsFlying)
            {
                return;
            }
            if (e.Text.Key == CargoFullKey)
            {
                if (_now - _bagFullAt >= _settings.BagFullGapSeconds)
                {
                    _bagFullAt = _now;
                    _sounds.Play(SoundIds.BagFull);
                }
            }
            else if (e.Text.Key == "gear.stasis-immune")
            {
                _sounds.Play(SoundIds.StunImmune);
            }
            else if (e.Text.Key == "gear.no-ammo")
            {
                PlayToolNotice(SoundIds.AmmoEmpty);
            }
            else if (e.Text.Key is "gear.need-tool" or "gear.need-tool-tier" or "gear.not-capturable" or "gear.tether-level")
            {
                PlayToolNotice(SoundIds.ToolWrong);
            }
            else if (e.Text.Key == NotWeakKey || e.Text.Key == HeldByOtherKey)
            {
                _sounds.Play(SoundIds.TetherWeakHit);
            }
        }

        private void PlayToolNotice(string id)
        {
            if (_heardToolNotices.Add(id))
            {
                _sounds.Play(id);
            }
        }

        private void HandleLoot(LootCollectedEvent e)
        {
            if (e.Player != _world.LocalPlayer || !_world.IsFlying)
            {
                return;
            }
            _hasPicked = true;
            if (e.ItemId.StartsWith("STY-", StringComparison.Ordinal))
            {
                _sounds.Play(SoundIds.StoryClue);
            }
        }

        private void HandleOxygenWarning(OxygenWarningEvent e)
        {
            if (e.Player != _world.LocalPlayer)
            {
                return;
            }
            if (e.Level == OxygenHalf)
            {
                _sounds.Play(SoundIds.OxyBeep);
                _voice.Say(LineGroup.OxygenHalf);
            }
            else
            {
                _voice.Say(LineGroup.OxygenLow);
            }
        }
    }
}

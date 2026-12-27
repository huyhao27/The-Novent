using System;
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

        public FlightSounds(SoundWorld world, ISounds sounds, VoiceDirector voice, CueSettings settings)
        {
            _world = world;
            _sounds = sounds;
            _voice = voice;
            _settings = settings;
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
        }

        public void Step(float deltaTime)
        {
            var flyer = _world.IsFlying && !_world.IsPaused ? _world.Flyer : null;
            LoopThrust(flyer);
            LoopTether(flyer, deltaTime);
            LoopAmbience(flyer);
            if (flyer == null)
            {
                return;
            }
            _now += deltaTime;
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
            if (e.Player == _world.LocalPlayer)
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
            if (e.Player != _world.LocalPlayer || id == null)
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
            var id = ToolSounds.BiteOf(e.ToolId);
            if (e.Player == _world.LocalPlayer && id != null)
            {
                _sounds.Play(id);
            }
        }

        private void HandleNodeTaken(NodeTakenEvent e)
        {
            if (_world.IsFlying && e.Node.Definition.Kind == BreakableKind)
            {
                _sounds.Play(SoundIds.MineBreak);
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
            else if (e.Text.Key == NotWeakKey || e.Text.Key == HeldByOtherKey)
            {
                _sounds.Play(SoundIds.TetherWeakHit);
            }
        }

        private void HandleLoot(LootCollectedEvent e)
        {
            _hasPicked |= e.Player == _world.LocalPlayer && _world.IsFlying;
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

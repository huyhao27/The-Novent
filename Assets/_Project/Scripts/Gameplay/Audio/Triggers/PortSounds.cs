using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Audio;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Trade;
using UnityEngine;

namespace Novent.Gameplay.Audio
{
    /// <summary>A trade session: ships, the fabricator and what the crew says about them.</summary>
    public sealed class PortSounds : IDisposable
    {
        /// <summary>Said in Tikko's speech bubble at the dock, not in a dialogue.</summary>
        public const string ThanksLine = "VO_TIK_C18_0";

        private const string SmallShip = "TA01";

        private readonly SoundWorld _world;
        private readonly ISounds _sounds;
        private readonly VoiceDirector _voice;
        private readonly CueSettings _settings;
        private readonly Dictionary<int, ShipState> _ships = new();
        private readonly HashSet<int> _hurried = new();
        private readonly HashSet<int> _fastDocks = new();
        private readonly HashSet<int> _servedDocks = new();

        private ITradeSession _session;
        private string _job;
        private float _jobProgress;
        private bool _wasOverheated;
        private bool _wasWasteFull;
        private int _delivered;
        private int _streak;
        private int _tips;
        private readonly Dictionary<int, bool> _wasJammed = new();
        private readonly HashSet<int> _serviceRequests = new();
        private readonly HashSet<int> _waiting = new();
        private string _guestLine;
        private int? _rankBefore;
        private double _now;
        private double? _rankAt;
        private double _sendLoopsAt;
        private bool _sendsLoops;
        private bool _rankIncreased;
        private double _deliveryStart = double.NegativeInfinity;
        private int _deliveriesInBurst;
        private readonly Queue<(double At, string Id, Vector2? Position, float Pitch, string Replaces)> _deliverySounds = new();

        public PortSounds(SoundWorld world, ISounds sounds, VoiceDirector voice, CueSettings settings)
        {
            _world = world;
            _sounds = sounds;
            _voice = voice;
            _settings = settings;
            EventBus<TradeStartedEvent>.Subscribe(HandleStarted);
            EventBus<TradeShipServedEvent>.Subscribe(HandleServed);
            EventBus<TradeShipLeftEvent>.Subscribe(HandleLeft);
            EventBus<TradeServiceDoneEvent>.Subscribe(HandleServiceDone);
            EventBus<TradeEndedEvent>.Subscribe(HandleEnded);
            EventBus<TradeProductTakenEvent>.Subscribe(HandleTaken);
            EventBus<UiCueEvent>.Subscribe(HandleUiCue);
            EventBus<TradeDeliveryRejectedEvent>.Subscribe(HandleTradeDeliveryRejected);
            EventBus<TradeServiceMistakeEvent>.Subscribe(HandleMistake);
        }

        /// <summary>The tutorial's ship has its order and thanks the crew.</summary>
        public bool IsTikkoThanking { get; private set; }

        public void Dispose()
        {
            EventBus<TradeStartedEvent>.Unsubscribe(HandleStarted);
            EventBus<TradeShipServedEvent>.Unsubscribe(HandleServed);
            EventBus<TradeShipLeftEvent>.Unsubscribe(HandleLeft);
            EventBus<TradeServiceDoneEvent>.Unsubscribe(HandleServiceDone);
            EventBus<TradeEndedEvent>.Unsubscribe(HandleEnded);
            EventBus<TradeProductTakenEvent>.Unsubscribe(HandleTaken);
            EventBus<UiCueEvent>.Unsubscribe(HandleUiCue);
            EventBus<TradeDeliveryRejectedEvent>.Unsubscribe(HandleTradeDeliveryRejected);
            EventBus<TradeServiceMistakeEvent>.Unsubscribe(HandleMistake);
        }

        private bool IsHost => _world.Session?.IsHost != false;

        public void Step(float deltaTime = 0f)
        {
            _now += deltaTime;
            while (_deliverySounds.Count > 0 && _deliverySounds.Peek().At <= _now)
            {
                var cue = _deliverySounds.Dequeue();
                PlayAtPort(cue.Id, cue.Position, cue.Pitch, cue.Replaces);
            }
            if (_rankAt.HasValue && _now >= _rankAt.Value)
            {
                _rankAt = null;
                _sounds.Play(SoundIds.PortRankUp);
            }
            var port = _world.Port;
            if (IsHost)
            {
                _sendsLoops = port != null && _now >= _sendLoopsAt;
                if (_sendsLoops)
                {
                    _sendLoopsAt = _now + 0.1;
                }
                LoopMachine(_world.IsPaused ? null : port);
            }
            IsTikkoThanking = false;
            if (port == null)
            {
                _session = null;
                ListenToGuest();
                return;
            }
            var isNew = _session == null || (IsHost && port != _session);
            if (isNew)
            {
                _session = port;
                _ships.Clear();
                _hurried.Clear();
                _wasJammed.Clear();
                _serviceRequests.Clear();
                _waiting.Clear();
                _rankBefore = _world.Trade?.HighestRank;
                _tips = port.Stats.Tips;
            }
            ListenToMachine(port, isNew);
            if (IsHost)
            {
                ListenToCounter(port);
            }
            ListenToGuest();
            for (var i = 0; i < port.Docks.Count; i++)
            {
                var dock = port.Docks[i];
                if (IsHost && _wasJammed.TryGetValue(dock.Index, out var jammed) && jammed != dock.NeedsReset)
                {
                    PlayAtPort(dock.NeedsReset ? SoundIds.DockStuck : SoundIds.DockReset, _world.Trade?.Layout?.Dock(dock.Index));
                }
                _wasJammed[dock.Index] = dock.NeedsReset;
                if (dock.Ship != null)
                {
                    ListenToShip(port, dock.Index, dock.Ship);
                }
            }
        }

        private void ListenToGuest()
        {
            var guest = _world.Place == nameof(GameScene.Port) || _world.Port != null
                ? _world.VipTrade?.VisitLineId : null;
            if (guest == null || (guest != _guestLine && _voice.SayGuest(guest)))
            {
                _guestLine = guest;
            }
        }

        private void PlayAtPort(string id, Vector2? source = null, float pitch = 1f, string replaces = null)
        {
            if (!IsHost)
            {
                return;
            }
            var position = source ?? _world.Trade?.Layout?.Floor.center;
            if (CanHear(position))
            {
                _sounds.Play(id, pitch: pitch, replaces: replaces);
            }
            SendAtPort(id, position, pitch);
        }

        private void SendAtPort(string id, Vector2? position, float pitch = 1f, int variant = SoundMixer.AnyVariant)
        {
            if (position.HasValue)
            {
                EventBus<WorldSoundEvent>.Publish(new WorldSoundEvent(id, nameof(GameScene.Port), position.Value,
                    pitch: pitch, variant: variant));
            }
        }

        // Session cues follow the local transition, which can precede the port actor becoming available.
        private void PlaySessionCue(string id)
        {
            if (!IsHost || CanHear(_world.Trade?.Layout?.Floor.center))
            {
                _sounds.Play(id);
            }
        }

        private void LoopAtPort(string id, float volume, float pitch = 1f, float seconds = 0.12f, Vector2? source = null)
        {
            var position = source ?? _world.Trade?.Layout?.Floor.center;
            _sounds.Loop(id, CanHear(position) ? volume : 0f, pitch, seconds: seconds);
            if (_sendsLoops && volume > 0f && position.HasValue)
            {
                EventBus<WorldSoundEvent>.Publish(new WorldSoundEvent(id, nameof(GameScene.Port), position.Value,
                    volume, pitch, seconds));
            }
        }

        private bool CanHear(Vector2? position)
        {
            var listener = _world.Interactions?.Actor?.Position;
            return !position.HasValue || !listener.HasValue
                || Vector2.Distance(listener.Value, position.Value) <= SoundWorld.HearingRange;
        }

        private void PlayDelivery(string id, Vector2? source = null, float pitch = 1f, string replaces = null)
        {
            if (!IsHost)
            {
                return;
            }
            // Web 164 groups up to three delivery sounds in 0.3 s, staggered by 80 ms.
            if (_now - _deliveryStart > 0.3)
            {
                _deliveryStart = _now;
                _deliveriesInBurst = 0;
            }
            if (_deliveriesInBurst == 0)
            {
                PlayAtPort(id, source, pitch, replaces);
            }
            else if (_deliveriesInBurst < 3)
            {
                _deliverySounds.Enqueue((_now + 0.08 * _deliveriesInBurst, id, source, pitch, replaces));
            }
            _deliveriesInBurst++;
        }

        private void ListenToCounter(ITradeSession port)
        {
            if (port.Stats.Tips > _tips)
            {
                PlayDelivery(SoundIds.TipChime);
            }
            _tips = port.Stats.Tips;
            foreach (var ship in port.Queue)
            {
                if (_waiting.Add(ship.Id))
                {
                    PlayAtPort(SoundIds.ShipWaiting);
                }
            }
        }

        private static bool IsWasteFull(ITradeSession port)
        {
            return (port.Block & TradeBlock.WasteFull) != 0;
        }

        private void LoopMachine(ITradeSession port)
        {
            var isMaking = port != null && port.JobProductKey != null && !port.IsOverheated;
            var isCooling = port != null && (port.IsWorkingAt(TradeWork.Cooling)
                || _world.Interactions?.Hold?.Option.Kind == TradeInteractionKinds.Cool);
            var isHot = port != null && !port.IsOverheated && port.Heat > 0f && port.Heat >= port.HeatWarning;
            LoopAtPort(SoundIds.FabricatorLoop, isMaking ? 1f : 0f, source: _world.Trade?.Layout?.Fabricator);
            LoopAtPort(SoundIds.CoolingVent, isCooling ? 1f : 0f, seconds: 0.06f, source: _world.Trade?.Layout?.Cooling);
            LoopAtPort(SoundIds.HeatWarning, isHot ? 1f : 0f, source: _world.Trade?.Layout?.Fabricator);

            var action = port != null ? _world.Interactions?.Hold?.Option : null;
            ITradeService recharge = null;
            ITradeService hull = null;
            Vector2? rechargePosition = null;
            Vector2? hullPosition = null;
            var patience = 1f;
            if (port != null)
            {
                foreach (var dock in port.Docks)
                {
                    var isLocalService = action.HasValue && action.Value.Kind == TradeInteractionKinds.Service
                        && !string.IsNullOrEmpty(action.Value.TargetId) && action.Value.TargetId[0] - '0' == dock.Index;
                    if ((isLocalService || port.IsWorkingAt(TradeWork.Service, dock.Index)
                        || port.IsWorkingAt(TradeWork.HullSound, dock.Index)) && dock.Ship?.Service is { } service)
                    {
                        var position = isLocalService ? action?.Position : _world.Trade?.Layout?.Dock(dock.Index);
                        if (service.Kind == ServiceKind.Recharge)
                        {
                            recharge = service;
                            rechargePosition = position;
                        }
                        else if (service.Kind == ServiceKind.Hull)
                        {
                            hull = service;
                            hullPosition = position;
                        }
                    }
                    if (dock.Ship?.State == ShipState.Waiting && dock.Ship.Order is { } order && order.PatienceMax > 0f)
                    {
                        patience = Mathf.Min(patience, order.Patience / order.PatienceMax);
                    }
                }
            }
            var isPressing = action?.Kind == TradeInteractionKinds.Dispose || port?.IsWorkingAt(TradeWork.WasteSound) == true;
            var wastePosition = action?.Kind == TradeInteractionKinds.Dispose ? action?.Position : _world.Trade?.Layout?.Waste;
            LoopAtPort(SoundIds.WastePress, isPressing ? 1f : 0f, seconds: 0.06f, source: wastePosition);
            LoopAtPort(SoundIds.RechargeLoop, recharge != null ? 1f : 0f,
                0.8f + 0.5f * (recharge?.Progress ?? 0f), seconds: 0.06f, source: rechargePosition);
            LoopAtPort(SoundIds.HullWeld, hull != null ? 1f : 0f, seconds: 0.06f, source: hullPosition);
            LoopAtPort(SoundIds.DockTimer, patience <= _settings.LeavingShare ? 1f : 0f,
                1f + 0.5f * Mathf.Max(0f, 1f - patience / _settings.LeavingShare));
        }

        private void ListenToMachine(ITradeSession port, bool isNew)
        {
            var isWasteFull = IsWasteFull(port);
            var delivered = port.Stats.OrdersDelivered;
            if (!isNew)
            {
                // The same product can follow itself; then only the progress starts over.
                if (_job != null && (port.JobProductKey != _job || port.JobProgress < _jobProgress))
                {
                    PlayAtPort(SoundIds.ProductReady);
                    _voice.Say(LineGroup.ProductReady);
                }
                if ((port.IsOverheated && !_wasOverheated) || (isWasteFull && !_wasWasteFull))
                {
                    PlayAtPort(SoundIds.MachineStop);
                }
                if (delivered > _delivered)
                {
                    PlayDelivery(SoundIds.DeliveryAccepted);
                }
            }
            if (port.IsOverheated && (isNew || !_wasOverheated))
            {
                _voice.Say(LineGroup.Overheated);
            }
            _job = port.JobProductKey;
            _jobProgress = port.JobProgress;
            _wasOverheated = port.IsOverheated;
            _wasWasteFull = isWasteFull;
            _delivered = delivered;
        }

        private void ListenToShip(ITradeSession port, int dock, ITradeShip ship)
        {
            if (ship.Service?.State == ServiceState.Offered && _serviceRequests.Add(ship.Id))
            {
                PlayAtPort(SoundIds.ServiceRequest, _world.Trade?.Layout?.Dock(dock));
            }
            if (ship.Service?.State != ServiceState.Offered)
            {
                _serviceRequests.Remove(ship.Id);
            }
            var isKnown = _ships.TryGetValue(ship.Id, out var last);
            var isTikko = port.Stage == TradeStage.Tutorial && ship.TypeId == SmallShip;
            if (!isKnown || last != ship.State)
            {
                _ships[ship.Id] = ship.State;
                if (ship.State == ShipState.Docking)
                {
                    if (IsHost)
                    {
                        var variant = ship.TypeId == SmallShip ? 0 : 1;
                        _sounds.Play(SoundIds.ShipDock, variant);
                        SendAtPort(SoundIds.ShipDock, _world.Trade?.Layout?.Dock(dock), variant: variant);
                    }
                    _voice.Say(LineGroup.ShipArrived);
                    if (isTikko)
                    {
                        PlayAtPort(SoundIds.OruEngine, _world.Trade?.Layout?.Dock(dock));
                    }
                }
                else if (isKnown && last == ShipState.Waiting)
                {
                    CloseOrder(dock, ship.State, isTikko, ship.IsRepaired);
                }
            }
            if (isTikko && port.Stats.OrdersDelivered > 0 && ship.State is ShipState.Served or ShipState.Undocking)
            {
                IsTikkoThanking = true;
            }
            Hurry(ship, isTikko);
        }

        // A served ship may leave in the same step, so its state alone does not tell whether it got its order.
        private void CloseOrder(int dock, ShipState state, bool isTikko, bool isRepaired)
        {
            var isServed = _servedDocks.Remove(dock) || state == ShipState.Served || (!IsHost && isRepaired);
            if (isServed && isTikko)
            {
                _voice.Say(LineGroup.TikkoServed);
            }
            else if (!isServed)
            {
                PlayAtPort(SoundIds.ShipLeft);
            }
        }

        private void Hurry(ITradeShip ship, bool isTikko)
        {
            var order = ship.State == ShipState.Waiting ? ship.Order : null;
            if (order == null || order.PatienceMax <= 0f || _hurried.Contains(ship.Id)
                || order.Patience / order.PatienceMax > (isTikko ? _settings.TutorialWaitShare : _settings.LeavingShare))
            {
                return;
            }
            // Someone else may be speaking: asked again until it is said.
            if (_voice.Say(isTikko ? LineGroup.TikkoWaiting : LineGroup.ShipLeavingSoon))
            {
                _hurried.Add(ship.Id);
            }
        }

        private void HandleStarted(TradeStartedEvent e)
        {
            _streak = 0;
            _deliverySounds.Clear();
            _deliveryStart = double.NegativeInfinity;
            _rankIncreased = false;
            _rankAt = null;
            _fastDocks.Clear();
            _servedDocks.Clear();
            if (!IsHost)
            {
                _session = null;
            }
            PlaySessionCue(SoundIds.SessionStart);
        }

        private void HandleServed(TradeShipServedEvent e)
        {
            _servedDocks.Add(e.Dock);
            if (e.PatienceShare >= _settings.FastServiceShare)
            {
                _fastDocks.Add(e.Dock);
            }
            else
            {
                _streak = 0;
            }
        }

        private void HandleLeft(TradeShipLeftEvent e)
        {
            if (_fastDocks.Remove(e.Dock))
            {
                var pitch = 1f + _settings.StreakPitch * Mathf.Min(_streak, _settings.MaxStreak);
                _streak++;
                PlayDelivery(SoundIds.ShipServed, _world.Trade?.Layout?.Dock(e.Dock), pitch);
            }
        }

        private void HandleTaken(TradeProductTakenEvent e)
        {
            PlayAtPort(SoundIds.ProductTake, _world.Trade?.Layout?.Counter(e.Slot));
        }

        private void HandleTradeDeliveryRejected(TradeDeliveryRejectedEvent e)
        {
            PlayAtPort(SoundIds.DeliveryWrong, _world.Trade?.Layout?.Dock(e.Dock),
                replaces: e.Player == _world.LocalPlayer ? SoundIds.UiClick : null);
        }

        private void HandleEnded(TradeEndedEvent e)
        {
            var report = _world.Trade?.LastReport;
            if (report == null)
            {
                return;
            }
            PlaySessionCue(SoundIds.SessionEnd);
            _rankIncreased = report.HighestRank > _rankBefore;
        }

        private void HandleUiCue(UiCueEvent e)
        {
            if (e.Cue == UiCue.TradeReportOpened && _rankIncreased)
            {
                _rankAt = _now + 1.5;
                _rankIncreased = false;
            }
        }

        private void HandleMistake(TradeServiceMistakeEvent e)
        {
            if (e.Kind == ServiceKind.Recharge)
            {
                PlayAtPort(SoundIds.RechargeSlip, _world.Trade?.Layout?.Dock(e.Dock));
            }
            else if (e.Kind == ServiceKind.Diagnosis && IsHost)
            {
                _sounds.Play(SoundIds.DiagnosticWrong, replaces: SoundIds.UiClick);
                SendAtPort(SoundIds.DiagnosticWrong, _world.Trade?.Layout?.Dock(e.Dock));
            }
        }

        private void HandleServiceDone(TradeServiceDoneEvent e)
        {
            PlayDelivery(SoundIds.ServiceComplete, _world.Trade?.Layout?.Dock(e.Dock), replaces: SoundIds.UiClick);
        }
    }
}

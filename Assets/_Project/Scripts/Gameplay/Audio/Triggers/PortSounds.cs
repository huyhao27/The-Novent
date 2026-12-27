using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Events;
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
        }

        /// <summary>The tutorial's ship has its order and thanks the crew.</summary>
        public bool IsTikkoThanking { get; private set; }

        public void Dispose()
        {
            EventBus<TradeStartedEvent>.Unsubscribe(HandleStarted);
            EventBus<TradeShipServedEvent>.Unsubscribe(HandleServed);
            EventBus<TradeShipLeftEvent>.Unsubscribe(HandleLeft);
            EventBus<TradeServiceDoneEvent>.Unsubscribe(HandleServiceDone);
        }

        public void Step()
        {
            var port = _world.Port;
            LoopMachine(_world.IsPaused ? null : port);
            IsTikkoThanking = false;
            if (port == null)
            {
                _session = null;
                return;
            }
            var isNew = port != _session;
            if (isNew)
            {
                _session = port;
                _ships.Clear();
                _hurried.Clear();
            }
            ListenToMachine(port, isNew);
            for (var i = 0; i < port.Docks.Count; i++)
            {
                if (port.Docks[i].Ship != null)
                {
                    ListenToShip(port, port.Docks[i].Index, port.Docks[i].Ship);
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
            var isCooling = port != null && _world.Interactions?.Hold is { } hold
                && hold.Option.Kind == TradeInteractionKinds.Cool;
            var isHot = port != null && !port.IsOverheated && port.Heat > 0f && port.Heat >= port.HeatWarning;
            _sounds.Loop(SoundIds.FabricatorLoop, isMaking ? 1f : 0f);
            _sounds.Loop(SoundIds.CoolingVent, isCooling ? 1f : 0f, seconds: 0.06f);
            _sounds.Loop(SoundIds.HeatWarning, isHot ? 1f : 0f);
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
                    _sounds.Play(SoundIds.ProductReady);
                    _voice.Say(LineGroup.ProductReady);
                }
                if ((port.IsOverheated && !_wasOverheated) || (isWasteFull && !_wasWasteFull))
                {
                    _sounds.Play(SoundIds.MachineStop);
                }
                if (delivered > _delivered)
                {
                    _sounds.Play(SoundIds.DeliveryAccepted);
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
            var isKnown = _ships.TryGetValue(ship.Id, out var last);
            var isTikko = port.Stage == TradeStage.Tutorial && ship.TypeId == SmallShip;
            if (!isKnown || last != ship.State)
            {
                _ships[ship.Id] = ship.State;
                if (ship.State == ShipState.Docking)
                {
                    _sounds.Play(SoundIds.ShipDock, ship.TypeId == SmallShip ? 0 : 1);
                    _voice.Say(LineGroup.ShipArrived);
                }
                else if (isKnown && last == ShipState.Waiting)
                {
                    CloseOrder(dock, ship.State, isTikko);
                }
            }
            if (isTikko && port.Stats.OrdersDelivered > 0 && ship.State is ShipState.Served or ShipState.Undocking)
            {
                IsTikkoThanking = true;
            }
            Hurry(ship, isTikko);
        }

        // A served ship may leave in the same step, so its state alone does not tell whether it got its order.
        private void CloseOrder(int dock, ShipState state, bool isTikko)
        {
            var isServed = _servedDocks.Remove(dock) || state == ShipState.Served;
            if (isServed && isTikko)
            {
                _voice.Say(LineGroup.TikkoServed);
            }
            else if (!isServed)
            {
                _sounds.Play(SoundIds.ShipLeft);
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
            _fastDocks.Clear();
            _servedDocks.Clear();
            _sounds.Play(SoundIds.SessionStart);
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
                _sounds.Play(SoundIds.ShipServed, pitch: pitch);
            }
        }

        private void HandleServiceDone(TradeServiceDoneEvent e)
        {
            _sounds.Play(SoundIds.TallyCoin);
        }
    }
}

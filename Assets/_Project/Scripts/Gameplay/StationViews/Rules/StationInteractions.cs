using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Station;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>
    /// E at a room's spot opens that room, E at somebody talks to them. What a panel then allows is up to the
    /// room's own rules.
    /// </summary>
    public sealed class StationInteractions : IInteractionProvider, IProgressiveHold
    {
        // Below every trip interaction; with several rooms in reach the nearest spot wins.
        public const int Priority = 100;

        private readonly StationPlan _plan;
        private readonly IStation _station;
        private readonly IStationOxygen _oxygen;
        private readonly IRequestChannel _requests;
        private readonly Vector2 _pumpPosition;

        private const string PumpKind = "pump-oxygen";

        private static readonly TextRef s_talk = new("stationviews.talk");

        // One label per spot and state, so collecting never allocates.
        private readonly TextRef[] _useLabels;
        private readonly TextRef[] _repairLabels;

        public StationInteractions(StationPlan plan, IStation station, IStationOxygen oxygen = null,
            IRequestChannel requests = null, Vector2 pumpPosition = default)
        {
            _plan = plan ?? throw new ArgumentNullException(nameof(plan));
            _station = station ?? throw new ArgumentNullException(nameof(station));
            _oxygen = oxygen;
            _requests = requests;
            _pumpPosition = pumpPosition;
            _useLabels = new TextRef[plan.Spots.Count];
            _repairLabels = new TextRef[plan.Spots.Count];
            for (var i = 0; i < plan.Spots.Count; i++)
            {
                _useLabels[i] = new TextRef("stationviews.use." + plan.Spots[i].RoomId);
                _repairLabels[i] = new TextRef("stationviews.repair." + plan.Spots[i].RoomId);
            }
        }

        public void Collect(IInteractionActor actor, List<InteractionOption> options)
        {
            for (var i = 0; i < _plan.Spots.Count; i++)
            {
                var spot = _plan.Spots[i];
                if (!IsInReach(actor, spot.Position))
                {
                    continue;
                }
                var isWorking = _station.IsWorking(spot.RoomId);
                options.Add(new InteractionOption(InteractionKinds.Room, spot.RoomId, spot.Position, Priority,
                    interrupts: InteractionInterrupts.None, label: isWorking ? _useLabels[i] : _repairLabels[i]));
            }

            var room = _plan.RoomAt(actor.Position);
            if (_oxygen != null && room == StationRooms.Airlock && IsInReach(actor, _pumpPosition)
                && !_oxygen.OxygenOf(actor.Owner).IsFull)
            {
                options.Add(new InteractionOption(PumpKind, StationRooms.Airlock, _pumpPosition, Priority,
                    _oxygen.PumpFullSeconds, interrupts: InteractionInterrupts.None, availability: _oxygen.CheckPump(false)));
            }
            foreach (var resident in _plan.Residents)
            {
                if (resident.IsIn(room) && IsInReach(actor, resident.Position))
                {
                    options.Add(new InteractionOption(InteractionKinds.Talk, resident.Plan.Id, resident.Position, Priority,
                        interrupts: InteractionInterrupts.None, label: s_talk));
                }
            }
        }

        public bool CanContinue(IInteractionActor actor, in InteractionOption option)
        {
            return IsInReach(actor, option.Position) && (!OwnsProgress(option)
                || (_plan.RoomAt(actor.Position) == StationRooms.Airlock && _oxygen.CheckPump(false).IsOk));
        }

        public void Complete(IInteractionActor actor, in InteractionOption option)
        {
            if (option.Kind == InteractionKinds.Talk)
            {
                EventBus<ResidentTalkedEvent>.Publish(new ResidentTalkedEvent(option.TargetId));
                return;
            }

            EventBus<RoomOpenedEvent>.Publish(new RoomOpenedEvent(option.TargetId));
        }

        public bool OwnsProgress(in InteractionOption option) => option.Kind == PumpKind;

        public void BeginHold(IInteractionActor actor, in InteractionOption option)
        {
            _requests.Send(new PumpOxygenRequest { IsPumping = true });
        }

        public float ReadProgress(IInteractionActor actor, in InteractionOption option)
        {
            var state = _oxygen.OxygenOf(actor.Owner);
            return state.Amount / state.Capacity;
        }

        public void EndHold(IInteractionActor actor, in InteractionOption option)
        {
            _requests.Send(new PumpOxygenRequest());
        }

        private bool IsInReach(IInteractionActor actor, Vector2 position)
        {
            return (position - actor.Position).sqrMagnitude <= _plan.InteractRange * _plan.InteractRange;
        }
    }
}

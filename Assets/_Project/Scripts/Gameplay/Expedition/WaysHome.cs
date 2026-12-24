using System;
using System.Collections.Generic;
using Novent.Core.Requests;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.Expedition
{
    /// <summary>
    /// The two ways a trip ends well: press at the corridor by the station, or hold at a recall beacon
    /// the crew has found.
    /// </summary>
    public sealed class WaysHome : IInteractionProvider
    {
        private readonly Func<ITripMap> _map;
        private readonly IRequestChannel _requests;
        private readonly RecallNumbers _recall;
        private bool _hasLeftCorridor;

        public WaysHome(Func<ITripMap> map, IRequestChannel requests, RecallNumbers recall)
        {
            _map = map ?? throw new ArgumentNullException(nameof(map));
            _requests = requests ?? throw new ArgumentNullException(nameof(requests));
            _recall = recall ?? throw new ArgumentNullException(nameof(recall));
        }

        private MapScene Scene => _map()?.Current;

        public void BeginTrip()
        {
            _hasLeftCorridor = false;
        }

        /// <summary>The trip starts inside the corridor, so it only counts as a way home after leaving it once.</summary>
        public void Track(Vector2 position)
        {
            _hasLeftCorridor |= !IsInCorridor(position);
        }

        /// <summary>Whether someone standing here can be on their way home; the host checks a sender with it.</summary>
        public bool IsAtExit(Vector2 position)
        {
            if (IsInCorridor(position))
            {
                return true;
            }
            var scene = Scene;
            for (var i = 0; scene != null && i < scene.Beacons.Count; i++)
            {
                if (IsUsable(scene.Beacons[i], position, _recall.CancelRange))
                {
                    return true;
                }
            }
            return false;
        }

        public void Collect(IInteractionActor actor, List<InteractionOption> options)
        {
            var scene = Scene;
            if (scene == null)
            {
                return;
            }
            var position = actor.Position;
            if (_hasLeftCorridor && IsInCorridor(position))
            {
                options.Add(new InteractionOption(
                    InteractionKinds.Return, null, position, InteractionPriority.Return,
                    interrupts: InteractionInterrupts.None));
            }
            for (var i = 0; i < scene.Beacons.Count; i++)
            {
                var beacon = scene.Beacons[i];
                if (IsUsable(beacon, position, _recall.StartRange))
                {
                    options.Add(new InteractionOption(
                        InteractionKinds.Recall, beacon.Id, beacon.Position, InteractionPriority.Return,
                        _recall.HoldSeconds, InteractionButton.Recall, InteractionInterrupts.AnyHit));
                }
            }
        }

        public bool CanContinue(IInteractionActor actor, in InteractionOption option)
        {
            if (option.Kind == InteractionKinds.Return)
            {
                return IsInCorridor(actor.Position);
            }
            var scene = Scene;
            for (var i = 0; scene != null && i < scene.Beacons.Count; i++)
            {
                if (scene.Beacons[i].Id == option.TargetId)
                {
                    return IsUsable(scene.Beacons[i], actor.Position, _recall.CancelRange);
                }
            }
            return false;
        }

        public void Complete(IInteractionActor actor, in InteractionOption option)
        {
            _requests.Send(new EndTripRequest { Outcome = TripOutcome.Returned });
        }

        private bool IsInCorridor(Vector2 position)
        {
            return Scene?.ReturnArea is { } area && area.Contains(position);
        }

        private static bool IsUsable(BeaconPoint beacon, Vector2 position, float range)
        {
            return beacon.IsKnown && beacon.IsActive && (beacon.Position - position).sqrMagnitude <= range * range;
        }
    }
}

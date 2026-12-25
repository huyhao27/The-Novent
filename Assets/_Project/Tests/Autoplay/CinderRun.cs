using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Tests.Gameplay.Autoplay
{
    /// <summary>One visit to Cinder: boxes, a pod to tow home, or the fight with Scrapmaw.</summary>
    internal sealed class CinderRun
    {
        private const string HomeBeacon = "B1";
        private const float TowSpeed = 2.4f;
        private const float TowDrain = 1.25f;
        private const float CruiseSpeed = 3.6f;
        private const float RecallSeconds = 8f;
        private const float WorthLeaving = 130f;
        private const float FightSeconds = 110f;

        private readonly AutoplayGame _game;
        private readonly Pilot _pilot;
        private readonly Gatherer _gatherer;
        private readonly TripLog _log;

        public CinderRun(AutoplayGame game, Pilot pilot, Gatherer gatherer, TripLog log)
        {
            _game = game;
            _pilot = pilot;
            _gatherer = gatherer;
            _log = log;
        }

        /// <summary>Does what was planned and recalls home. Returns with the trip over, or in the belt again.</summary>
        public void Play(TripPlan plan)
        {
            _log.Note($"Cinder at Oxy {_game.Flyer.Oxygen:0}");
            if (plan.HasFlag(TripPlan.FightBoss))
            {
                if (_game.Flyer.Oxygen > FightSeconds)
                {
                    var fighter = new BossFighter(_game, _pilot, _log);
                    if (fighter.Fight())
                    {
                        _gatherer.PickDrops();
                        TakeCore();
                    }
                }
                Recall();
                return;
            }

            var pod = Pod(plan);
            if (pod != null && pod.Id == GameIds.PodLinh)
            {
                PowerDoors();
            }
            if (plan.HasFlag(TripPlan.LootCinder))
            {
                Loot(pod);
            }
            if (pod != null)
            {
                Tow(pod);
            }
            if (_pilot.IsOut && _game.Flyer.Oxygen > WorthLeaving)
            {
                Leave();
            }
            Recall();
        }

        private void PowerDoors()
        {
            foreach (var socket in _pilot.Scene.Sockets)
            {
                if (socket.IsPowered)
                {
                    continue;
                }
                var door = DoorOf(socket.DoorId);
                var isOpen = _pilot.FlyTo(socket.Position, 1.8f)
                    && _pilot.Use(InteractionKinds.PowerSocket, socket.DoorId, () => socket.Position, () => !door.IsBlocking, 8f);
                _log.Note((isOpen ? "powered " : "could not power ") + socket.DoorId);
                _pilot.ReadMap();
            }
        }

        private MapSolid DoorOf(string id)
        {
            foreach (var door in _pilot.Scene.Doors)
            {
                if (door.Id == id)
                {
                    return door;
                }
            }
            return null;
        }

        private IRescuePod Pod(TripPlan plan)
        {
            foreach (var pod in _game.Pods.All)
            {
                if ((pod.Id == GameIds.PodIngrid && plan.HasFlag(TripPlan.RescueIngrid))
                    || (pod.Id == GameIds.PodLinh && plan.HasFlag(TripPlan.RescueLinh)))
                {
                    return pod;
                }
            }
            return null;
        }

        private void Tow(IRescuePod pod)
        {
            var isAttached = _pilot.FlyTo(pod.Position, 1.2f)
                && _pilot.Use(InteractionKinds.AttachPod, pod.Id, () => pod.Position, () => pod.IsTowed, 6f);
            if (!isAttached)
            {
                _log.Note("could not reach " + pod.Id);
                return;
            }
            // The pod trails by the rope: only once it is inside the dock itself is it home, so fly on past the beacon.
            var beacon = Beacon(HomeBeacon).Position;
            _pilot.FlyTo(beacon, 0.4f, IsRopeEmpty);
            _pilot.FlyTo(beacon + new Vector2(-2f, 0f), 0.4f, IsRopeEmpty);
            _pilot.FlyTo(beacon + new Vector2(-2f, 2f), 0.4f, IsRopeEmpty);
            _log.Note((IsRopeEmpty() ? "delivered " : "lost ") + $"{pod.Id} at Oxy {_game.Flyer?.Oxygen:0}");
        }

        private bool IsRopeEmpty()
        {
            return _pilot.IsOut && _game.Flyer.TowedPodId == null;
        }

        /// <summary>Back to the belt with Oxy to spare; the hold has room left.</summary>
        private void Leave()
        {
            var portal = _pilot.Scene.Portals[0];
            var scene = _pilot.Scene;
            if (_pilot.FlyTo(portal.Area.center, 1f))
            {
                _pilot.Use(InteractionKinds.Portal, portal.Id, () => portal.Area.center, () => _pilot.Scene != scene, 10f);
            }
        }

        // Boxes only while the Oxy still covers the pod and the way back after them.
        private void Loot(IRescuePod pod)
        {
            var closed = new HashSet<string>();
            while (_pilot.IsOut && closed.Count < _pilot.Scene.Nodes.Count)
            {
                _pilot.Survey();
                MapNode best = null;
                var bestDistance = float.MaxValue;
                foreach (var node in _pilot.Scene.Nodes)
                {
                    var distance = _pilot.Ways.DistanceTo(node.Position);
                    if (!node.IsDone && !closed.Contains(node.Id) && distance < bestDistance
                        && !float.IsInfinity(_gatherer.WorkSeconds(node)))
                    {
                        best = node;
                        bestDistance = distance;
                    }
                }
                var rest = pod != null ? PodSeconds(pod) : 0f;
                if (best == null || _game.Flyer.Oxygen
                    < bestDistance * 2f / CruiseSpeed + _gatherer.WorkSeconds(best) + rest + RecallSeconds + BeltRun.Reserve)
                {
                    return;
                }
                closed.Add(best.Id);
                _gatherer.Gather(best);
            }
        }

        private float PodSeconds(IRescuePod pod)
        {
            var distance = _pilot.Ways.DistanceTo(pod.Position) + _pilot.Ways.DistanceTo(Beacon(HomeBeacon).Position);
            return distance / TowSpeed * TowDrain;
        }

        private void Recall()
        {
            for (var attempt = 0; attempt < 5 && _pilot.IsOut && _pilot.Scene.Id == SceneIds.Cinder; attempt++)
            {
                _pilot.Survey();
                var beacon = _game.Flyer.TowedPodId != null ? Beacon(HomeBeacon) : NearestBeacon();
                if (_pilot.FlyTo(beacon.Position, 1f))
                {
                    _pilot.Use(InteractionKinds.Recall, null, () => beacon.Position, () => !_pilot.IsOut, 15f, InteractionButton.Recall);
                }
            }
        }

        private void TakeCore()
        {
            if (!_game.Map.TryFindNode(GameIds.Boss + ":LOOT", out var loot))
            {
                _log.Note("no boss loot found");
                return;
            }
            _gatherer.Gather(loot);
        }

        private BeaconPoint NearestBeacon()
        {
            BeaconPoint best = null;
            var bestDistance = float.MaxValue;
            foreach (var beacon in _pilot.Scene.Beacons)
            {
                var distance = _pilot.Ways.DistanceTo(beacon.Position);
                if (beacon.IsKnown && beacon.IsActive && distance < bestDistance)
                {
                    best = beacon;
                    bestDistance = distance;
                }
            }
            return best;
        }

        private BeaconPoint Beacon(string id)
        {
            foreach (var beacon in _pilot.Scene.Beacons)
            {
                if (beacon.Id == id)
                {
                    return beacon;
                }
            }
            return null;
        }
    }
}

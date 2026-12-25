using System.Collections.Generic;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Tests.Gameplay.Autoplay
{
    /// <summary>
    /// A trip through the belt: takes the best thing in sight, looks around when there is none, and turns
    /// back while there is Oxy to spare.
    /// </summary>
    internal sealed class BeltRun
    {
        public const float Reserve = 45f;

        // Little is known farther out and the way back eats the Oxy.
        private const float MaxX = 160f;
        private const float CruiseSpeed = 4f;
        private const float RecallSeconds = 6.5f;
        private const int FullGrams = 1200;
        private const int DecisionLimit = 250;
        private const int GateSpacing = 32;

        private readonly AutoplayGame _game;
        private readonly Pilot _pilot;
        private readonly Gatherer _gatherer;
        private readonly Hunter _hunter;
        private readonly Shopping _shopping;
        private readonly TripLog _log;
        private readonly HashSet<string> _skipped = new();
        private readonly List<Vector2> _gates = new();
        private readonly List<Navigator> _gateWays = new();
        private Scout _scout;

        public BeltRun(AutoplayGame game, Pilot pilot, Gatherer gatherer, Hunter hunter, Shopping shopping, TripLog log)
        {
            _game = game;
            _pilot = pilot;
            _gatherer = gatherer;
            _hunter = hunter;
            _shopping = shopping;
            _log = log;
        }

        public void Arrive()
        {
            if (_scout == null)
            {
                _scout = new Scout(_pilot.Scene, MaxX);
                ReadGates(_pilot.Scene);
            }
            _pilot.Stepped += Look;
        }

        public void Gather(bool canHunt)
        {
            for (var i = 0; i < DecisionLimit && _pilot.IsOut && IsRoomLeft(); i++)
            {
                var seconds = _game.Seconds;
                if (!ActOnce(canHunt))
                {
                    return;
                }
                if (_game.Seconds == seconds)
                {
                    // Nothing came of it: time has to pass, or the bot would decide the same thing forever.
                    _pilot.Wait(0.2f);
                }
            }
        }

        /// <summary>Flies to the portal into Cinder and through it.</summary>
        public bool EnterCinder()
        {
            var portal = _pilot.Scene.Portals[0];
            var scene = _pilot.Scene;
            return _pilot.FlyTo(portal.Area.center, 1f)
                && _pilot.Use(InteractionKinds.Portal, portal.Id, () => portal.Area.center,
                    () => _pilot.Scene != scene, 10f);
        }

        /// <summary>The nearest of the station side and the beacons found so far.</summary>
        public void GoHome()
        {
            for (var attempt = 0; attempt < 8 && _pilot.IsOut; attempt++)
            {
                _pilot.Survey();
                var gate = NearestGate(_pilot.Position, out var gateDistance);
                var beacon = NearestBeacon(out var beaconDistance);
                if (beacon != null && beaconDistance / CruiseSpeed + RecallSeconds < gateDistance / CruiseSpeed)
                {
                    Recall(beacon);
                }
                else if (_pilot.FlyTo(gate, 1f, () => _pilot.Offers(InteractionKinds.Return, null)))
                {
                    _pilot.Use(InteractionKinds.Return, null, () => gate, () => !_pilot.IsOut, 5f);
                }
            }
        }

        public bool Recall(BeaconPoint beacon)
        {
            return _pilot.FlyTo(beacon.Position, 1f)
                && _pilot.Use(InteractionKinds.Recall, null, () => beacon.Position, () => !_pilot.IsOut, 15f, InteractionButton.Recall);
        }

        private bool ActOnce(bool canHunt)
        {
            _pilot.Survey();
            var oxygen = _game.Flyer.Oxygen;
            if (HomeSeconds(_pilot.Position) + Reserve >= oxygen)
            {
                return false;
            }
            if (canHunt)
            {
                var prey = _hunter.FindPrey();
                if (prey != null && _skipped.Add(prey.Id))
                {
                    _hunter.Hunt(prey);
                    return true;
                }
            }

            MapNode best = null;
            var bestScore = 0f;
            var bestTravel = 0f;
            foreach (var node in _scout.Nodes)
            {
                if (node.IsDone || _skipped.Contains(node.Id))
                {
                    continue;
                }
                var travel = _pilot.Ways.DistanceTo(node.Position) / CruiseSpeed;
                var work = _gatherer.WorkSeconds(node);
                if (travel + work + HomeSeconds(node.Position) + Reserve > oxygen)
                {
                    continue;
                }
                var score = _shopping.Expect(node.Definition, InCargo) / (travel + work + 1f);
                if (score > bestScore)
                {
                    best = node;
                    bestScore = score;
                    bestTravel = travel;
                }
            }

            var cache = NearestCache(out var cacheTravel);
            if (cache != null && _game.Flyer.MaxOxygen - oxygen > cache.Amount && (best == null || cacheTravel < bestTravel + 8f))
            {
                UseCache(cache);
                return true;
            }
            if (best != null)
            {
                if (!_gatherer.Gather(best))
                {
                    _skipped.Add(best.Id);
                }
                return true;
            }
            return Explore(oxygen);
        }

        private bool Explore(float oxygen)
        {
            var found = false;
            var target = Vector2.zero;
            var best = float.MaxValue;
            foreach (var cell in _scout.Unseen)
            {
                var distance = _pilot.Ways.DistanceTo(cell);
                var home = HomeSeconds(cell);
                // The near rim is picked clean by design: look inland first.
                var cost = distance + home * 0.5f + (cell.x < 16f ? 30f : 0f);
                if (cost < best && distance / CruiseSpeed + home + Reserve < oxygen)
                {
                    best = cost;
                    target = cell;
                    found = true;
                }
            }
            if (!found)
            {
                return false;
            }
            var known = _scout.Nodes.Count;
            var isThere = _pilot.FlyTo(target, 3f, () => _scout.Nodes.Count > known || !Contains(target));
            if (!isThere)
            {
                _scout.GiveUp(target);
            }
            return true;
        }

        private bool Contains(Vector2 cell)
        {
            foreach (var unseen in _scout.Unseen)
            {
                if (unseen == cell)
                {
                    return true;
                }
            }
            return false;
        }

        private void UseCache(OxygenCachePoint cache)
        {
            var isUsed = _pilot.FlyTo(cache.Position, 1f)
                && _pilot.Use(InteractionKinds.Cache, cache.Id, () => cache.Position, () => cache.IsUsed, cache.HoldSeconds + 6f);
            if (!isUsed)
            {
                _scout.Caches.Remove(cache);
            }
        }

        private OxygenCachePoint NearestCache(out float travel)
        {
            OxygenCachePoint best = null;
            travel = float.MaxValue;
            foreach (var cache in _scout.Caches)
            {
                var seconds = _pilot.Ways.DistanceTo(cache.Position) / CruiseSpeed;
                if (!cache.IsUsed && _log.Caches < 4 && seconds < travel)
                {
                    best = cache;
                    travel = seconds;
                }
            }
            return best;
        }

        private bool IsRoomLeft()
        {
            var cargo = _game.Gear.Cargo;
            return cargo.CapacityGrams - cargo.UsedGrams > FullGrams;
        }

        private int InCargo(string itemId)
        {
            foreach (var item in _game.Gear.Cargo.Items)
            {
                if (item.ItemId == itemId)
                {
                    return item.Quantity;
                }
            }
            return 0;
        }

        private float HomeSeconds(Vector2 from)
        {
            NearestGate(from, out var distance);
            var seconds = distance / CruiseSpeed;
            foreach (var beacon in _pilot.Scene.Beacons)
            {
                if (beacon.IsKnown && beacon.IsActive)
                {
                    seconds = Mathf.Min(seconds, Vector2.Distance(from, beacon.Position) * 1.3f / CruiseSpeed + RecallSeconds);
                }
            }
            return seconds;
        }

        private BeaconPoint NearestBeacon(out float distance)
        {
            BeaconPoint best = null;
            distance = float.MaxValue;
            foreach (var beacon in _pilot.Scene.Beacons)
            {
                var candidate = _pilot.Ways.DistanceTo(beacon.Position);
                if (beacon.IsKnown && beacon.IsActive && candidate < distance)
                {
                    best = beacon;
                    distance = candidate;
                }
            }
            return best;
        }

        private Vector2 NearestGate(Vector2 from, out float distance)
        {
            distance = float.MaxValue;
            var best = _gates[0];
            for (var i = 0; i < _gates.Count; i++)
            {
                var candidate = _gateWays[i].DistanceTo(from);
                if (candidate < distance)
                {
                    distance = candidate;
                    best = _gates[i];
                }
            }
            return best;
        }

        private void ReadGates(MapScene scene)
        {
            var area = scene.ReturnArea.Value;
            for (var z = area.yMin + GateSpacing / 2f; z < area.yMax; z += GateSpacing)
            {
                var ways = new Navigator(scene);
                var gate = new Vector2(area.xMax - 0.7f, z);
                if (ways.Survey(gate))
                {
                    _gates.Add(gate);
                    _gateWays.Add(ways);
                }
            }
        }

        private void Look()
        {
            if (_pilot.Scene.Id == SceneIds.Belt)
            {
                _scout.Look(_pilot.Position);
            }
        }
    }
}

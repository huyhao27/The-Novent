using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Story;
using Novent.Core;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Trade;
using Novent.UI.Map;
using Novent.UI.Station;
using Novent.UI.Trade;
using Novent.UI.Trips;
using UnityEngine;

namespace Novent.UI.Hints
{
    /// <summary>Fills HintFacts from the game and counts what the local player did this trip.</summary>
    public sealed class HintReader : IDisposable
    {
        private const string LooseKind = "Loose";
        private const string MinedKind = "Node";
        private const string ContainerKind = "Container";
        private const string OpenNookKind = "PocketOpen";

        private const float LooseRadius = 4f;
        private const float NodeRadius = 5f;
        private const float ContainerRadius = 3.2f;
        private const float CreatureRadius = 5f;
        private const float AttackRadius = 7f;
        private const float BeaconRadius = 7f;
        private const float NookRadius = 13f;
        private const float RepairCheckSeconds = 0.5f;

        private readonly HintFacts _facts;
        private readonly PlayerId _localPlayer;
        private readonly IExpedition _expedition;
        private readonly IStation _station;
        private readonly IGear _gear;
        private readonly IFlyers _flyers;
        private readonly ICreatures _creatures;
        private readonly ITripMap _map;
        private readonly ITrade _trade;
        private readonly IInteractions _interactions;
        private MapScene _ringScene;
        private bool _wasBeamActive;
        private bool _wasSlipping;
        private bool _canFixMooring;
        private float _nextRepairCheck;
        private IStory _story;
        private const float BuoyRadius = 6f;

        public HintReader(HintFacts facts)
        {
            _facts = facts;
            _localPlayer = Services.Get<INetSession>().LocalPlayer;
            _expedition = Services.Get<IExpedition>();
            _station = Services.Get<IStation>();
            _gear = Services.Get<IGear>();
            _flyers = Services.Get<IFlyers>();
            _creatures = Services.Get<ICreatures>();
            _map = Services.Get<ITripMap>();
            _trade = Services.Get<ITrade>();
            _interactions = Services.Get<IInteractions>();
            Services.TryGet(out _story);
            EventBus<TripStartedEvent>.Subscribe(HandleTripStarted);
            EventBus<TripEndedEvent>.Subscribe(HandleTripEnded);
            EventBus<NodeTakenEvent>.Subscribe(HandleNodeTaken);
            EventBus<CreatureCapturedEvent>.Subscribe(HandleCaptured);
            EventBus<CreatureDiedEvent>.Subscribe(HandleDied);
            EventBus<PlayerDashedEvent>.Subscribe(HandleDashed);
        }

        /// <summary>A new trip began: hints that come back every trip may do so.</summary>
        public event Action TripStarted;

        public void Dispose()
        {
            EventBus<TripStartedEvent>.Unsubscribe(HandleTripStarted);
            EventBus<TripEndedEvent>.Unsubscribe(HandleTripEnded);
            EventBus<NodeTakenEvent>.Unsubscribe(HandleNodeTaken);
            EventBus<CreatureCapturedEvent>.Unsubscribe(HandleCaptured);
            EventBus<CreatureDiedEvent>.Unsubscribe(HandleDied);
            EventBus<PlayerDashedEvent>.Unsubscribe(HandleDashed);
        }

        public void Read(Panel top)
        {
            var trip = _expedition.Current;
            var scene = _map.Current;
            var flyer = _flyers.Local;
            var isFlying = trip != null && scene != null && flyer != null;
            _facts.Place = PlaceOf(top, isFlying);
            _facts.TripIndex = trip?.TripIndex ?? _expedition.LastResult?.TripIndex ?? 0;
            _facts.IsMooringFixed = _station.IsWorking(GameIds.RoomMooring);
            _facts.CanFixMooring = !_facts.IsMooringFixed && CanFixMooringNow(trip != null);
            _facts.IsShipWaiting = IsShipWaiting();
            _facts.IsInBelt = isFlying && scene.Id == SceneIds.Belt;
            _facts.NearBuoy = _facts.IsInBelt && _story != null && PracticeBuoy.IsWanted(_story)
                && PracticeBuoy.Spot(scene) is { } buoy && Vector2.Distance(flyer.Position, buoy) < BuoyRadius
                    ? buoy
                    : null;
            if (isFlying)
            {
                ReadFlight(scene, flyer);
            }
        }

        private HintPlace PlaceOf(Panel top, bool isFlying)
        {
            switch (top)
            {
                case null:
                    return isFlying ? HintPlace.Flying
                        : _trade.Session != null ? HintPlace.Port
                        : _expedition.Current == null ? HintPlace.Station : HintPlace.Other;
                case AirlockPanel:
                    return HintPlace.Airlock;
                case RepairPanel:
                    return HintPlace.Repair;
                case TradeMenuPanel:
                    return HintPlace.TradeMenu;
                case TradeReportPanel:
                    return HintPlace.TradeReport;
                case CargoPanel:
                    return HintPlace.Cargo;
                case WorldMapPanel:
                    return HintPlace.WorldMap;
                default:
                    return HintPlace.Other;
            }
        }

        private void ReadFlight(MapScene scene, IFlyer flyer)
        {
            _facts.TripSeconds = _expedition.Elapsed;
            _facts.Position = flyer.Position;
            _facts.OxygenRatio = flyer.MaxOxygen > 0f ? flyer.Oxygen / flyer.MaxOxygen : 0f;
            _facts.IsPushedByRim = _map.RimInputFactor < 1f;
            _facts.IsRecalling = _interactions.Hold?.Option.Kind == InteractionKinds.Recall;
            ReadBelt();
            ReadRings(scene);
            ReadCreatures(flyer.Position);
            _facts.NearLoose = NearestNode(scene, flyer.Position, LooseKind, LooseRadius);
            _facts.NearNode = NearestNode(scene, flyer.Position, MinedKind, NodeRadius);
            _facts.NearContainer = NearestNode(scene, flyer.Position, ContainerKind, ContainerRadius);
            _facts.NearBeacon = null;
            foreach (var beacon in scene.Beacons)
            {
                if (beacon.IsActive)
                {
                    Consider(ref _facts.NearBeacon, flyer.Position, beacon.Position, BeaconRadius);
                }
            }
            _facts.NearNook = null;
            foreach (var mark in scene.Marks)
            {
                if (mark.Kind == OpenNookKind)
                {
                    Consider(ref _facts.NearNook, flyer.Position, mark.Position, NookRadius);
                }
            }
            _facts.Home = scene.ReturnArea.HasValue ? Clamp(scene.ReturnArea.Value, flyer.Position) : null;
        }

        private void ReadBelt()
        {
            var belt = _gear.Belt;
            var isActive = belt != null && belt.BeamTargetId != null;
            var isSlipping = isActive && belt.IsBeamSlipping;
            _facts.HasDrill = false;
            if (belt != null)
            {
                for (var i = 0; i < belt.Slots.Count; i++)
                {
                    if (belt.Slots[i] == GameIds.MiningDrill)
                    {
                        _facts.HasDrill = true;
                        _facts.DrillSlot = i + 1;
                    }
                }
            }
            _facts.IsHoldingDrill = belt != null && belt.ActiveToolId == GameIds.MiningDrill;
            _facts.Held += isActive && !_wasBeamActive ? 1 : 0;
            _facts.Saved += _wasSlipping && isActive && !isSlipping ? 1 : 0;
            _facts.Escaped += _wasSlipping && !isActive ? 1 : 0;
            _facts.IsBeamSlipping = isSlipping;
            _facts.IsBeamHolding = isActive && !isSlipping;
            _wasBeamActive = isActive;
            _wasSlipping = isSlipping;
        }

        private void ReadRings(MapScene scene)
        {
            if (scene == _ringScene)
            {
                return;
            }
            _ringScene = scene;
            _facts.FirstRing = null;
            if (scene.Id == SceneIds.Belt && HintRings.TryFind(scene, out var near, out _))
            {
                _facts.FirstRing = near;
            }
        }

        private void ReadCreatures(Vector2 from)
        {
            _facts.NearCreature = null;
            foreach (var creature in _creatures.Active)
            {
                // Boss parts are targets too, but nothing there can be caught.
                if (creature.IsTargetable && creature.Hp > 0f && creature.SpeciesId != GameIds.Boss)
                {
                    Consider(ref _facts.NearCreature, from, creature.Position, CreatureRadius);
                }
            }
            _facts.IsAttackComing = IsAttackComing(from);
        }

        private bool IsAttackComing(Vector2 from)
        {
            foreach (var creature in _creatures.Active)
            {
                if (creature.Attack is { IsActive: false }
                    && (creature.Position - from).sqrMagnitude < AttackRadius * AttackRadius)
                {
                    return true;
                }
            }
            return false;
        }

        // Planning a repair builds lists; a hint may come half a second late.
        private bool CanFixMooringNow(bool isOut)
        {
            if (Time.unscaledTime >= _nextRepairCheck)
            {
                _nextRepairCheck = Time.unscaledTime + RepairCheckSeconds;
                _canFixMooring = CanFixMooring(isOut);
            }
            return _canFixMooring;
        }

        private bool CanFixMooring(bool isOut)
        {
            var plan = _station.PlanRepair(GameIds.RoomMooring);
            if (plan == null)
            {
                return false;
            }
            foreach (var missing in plan.Missing)
            {
                // Back home the bag is already in storage and must not count twice.
                if (!isOut || CountInBag(missing.ItemId) < missing.Quantity)
                {
                    return false;
                }
            }
            return true;
        }

        private int CountInBag(string itemId)
        {
            var count = 0;
            if (_gear.Cargo != null)
            {
                foreach (var stack in _gear.Cargo.Items)
                {
                    count += stack.ItemId == itemId ? stack.Quantity : 0;
                }
            }
            return count;
        }

        private bool IsShipWaiting()
        {
            if (_trade.Session == null)
            {
                return false;
            }
            foreach (var dock in _trade.Session.Docks)
            {
                if (dock.Ship != null && dock.Ship.State == ShipState.Waiting)
                {
                    return true;
                }
            }
            return false;
        }

        private static Vector2? NearestNode(MapScene scene, Vector2 from, string kind, float radius)
        {
            Vector2? nearest = null;
            foreach (var node in scene.Nodes)
            {
                if (!node.IsDone && node.Definition.Kind == kind)
                {
                    Consider(ref nearest, from, node.Position, radius);
                }
            }
            return nearest;
        }

        private static void Consider(ref Vector2? nearest, Vector2 from, Vector2 point, float radius)
        {
            var distance = (point - from).sqrMagnitude;
            if (distance <= radius * radius && (!nearest.HasValue || distance < (nearest.Value - from).sqrMagnitude))
            {
                nearest = point;
            }
        }

        private static Vector2 Clamp(Rect area, Vector2 point)
        {
            const float inset = 2f;
            var middle = area.center;
            return new Vector2(middle.x, area.height > 2f * inset ? Mathf.Clamp(point.y, area.yMin + inset, area.yMax - inset) : middle.y);
        }

        private void HandleTripStarted(TripStartedEvent e)
        {
            _facts.ClearCounts();
            TripStarted?.Invoke();
        }

        private void HandleTripEnded(TripEndedEvent e)
        {
            _facts.Returned += e.Result.Outcome == TripOutcome.Returned ? 1 : 0;
        }

        private void HandleNodeTaken(NodeTakenEvent e)
        {
            if (e.Player != _localPlayer)
            {
                return;
            }
            var kind = e.Node.Definition.Kind;
            _facts.Picked += kind == LooseKind ? 1 : 0;
            _facts.Mined += kind == MinedKind ? 1 : 0;
            _facts.Opened += kind == ContainerKind ? 1 : 0;
        }

        private void HandleCaptured(CreatureCapturedEvent e)
        {
            _facts.Caught++;
        }

        private void HandleDied(CreatureDiedEvent e)
        {
            _facts.Killed++;
        }

        private void HandleDashed(PlayerDashedEvent e)
        {
            if (e.Player != _localPlayer)
            {
                return;
            }
            _facts.Dashed++;
            _facts.Dodged += _flyers.Local != null && IsAttackComing(_flyers.Local.Position) ? 1 : 0;
        }
    }
}

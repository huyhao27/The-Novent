using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.StationViews;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Autoplay
{
    /// <summary>
    /// The crew member inside the station. Enters and leaves like StationStage does in the scene, walks to
    /// a room and presses the key there before anything is asked from it.
    /// </summary>
    internal sealed class StationLife : IDisposable
    {
        private const float WalkLimitSeconds = 25f;

        private readonly AutoplayGame _game;
        private readonly StationPlan _plan = new(new StationLayoutSettings());
        private readonly StationPresence _presence;
        private readonly StationArrival _arrival = new();
        private readonly Navigator _ways;
        private readonly List<Vector2> _path = new();
        private string _opened;

        public StationLife(AutoplayGame game)
        {
            _game = game;
            _ways = new Navigator(_plan.Geometry);
            _presence = new StationPresence(_plan, game.Walker, game.Interactions, new StationInteractions(_plan, game.Station));
            EventBus<RoomOpenedEvent>.Subscribe(HandleRoomOpened);
            EventBus<TradeStartedEvent>.Subscribe(HandleTradeStarted);
            EventBus<TripStartedEvent>.Subscribe(HandleTripStarted);
            EventBus<DayStartedEvent>.Subscribe(HandleDayStarted);
        }

        /// <summary>The station scene opens.</summary>
        public void Enter()
        {
            _presence.Enter(_arrival.Next);
        }

        public void Dispose()
        {
            EventBus<RoomOpenedEvent>.Unsubscribe(HandleRoomOpened);
            EventBus<TradeStartedEvent>.Unsubscribe(HandleTradeStarted);
            EventBus<TripStartedEvent>.Unsubscribe(HandleTripStarted);
            EventBus<DayStartedEvent>.Unsubscribe(HandleDayStarted);
            _arrival.Dispose();
        }

        /// <summary>Walks to the room's spot and opens it. Fails the test when a player could not.</summary>
        public void Visit(string roomId)
        {
            var spot = SpotOf(roomId);
            _opened = null;
            _ways.Survey(_game.Walker.Position);
            Assert.That(_ways.TryGetPath(spot, _path), $"No way to {roomId} from {_game.Walker.Position}.");
            var end = _game.Seconds + WalkLimitSeconds;
            var index = 0;
            while (_opened != roomId)
            {
                Assert.That(_game.Seconds, Is.LessThan(end), $"Stuck on the way to {roomId} at {_game.Walker.Position}.");
                var isOffered = IsOffered(roomId);
                while (index + 1 < _path.Count && Vector2.Distance(_game.Walker.Position, _path[index]) < 0.2f)
                {
                    index++;
                }
                _game.Step(new PlayerCommand
                {
                    Move = isOffered ? Vector2.zero : Vector2.ClampMagnitude((_path[index] - _game.Walker.Position) * 4f, 1f),
                    InteractHeld = isOffered && _game.CanHold(InteractionButton.Interact)
                });
            }
            _game.Step(default);
        }

        private bool IsOffered(string roomId)
        {
            foreach (var prompt in _game.Interactions.Prompts)
            {
                if (prompt.Kind == InteractionKinds.Room && prompt.TargetId == roomId)
                {
                    return true;
                }
            }
            return false;
        }

        private Vector2 SpotOf(string roomId)
        {
            foreach (var spot in _plan.Spots)
            {
                if (spot.RoomId == roomId)
                {
                    return spot.Position;
                }
            }
            throw new AssertionException($"The station has no spot for {roomId}.");
        }

        private void HandleRoomOpened(RoomOpenedEvent e)
        {
            _opened = e.RoomId;
        }

        private void HandleTradeStarted(TradeStartedEvent e)
        {
            _presence.Leave();
        }

        private void HandleTripStarted(TripStartedEvent e)
        {
            _presence.Leave();
        }

        private void HandleDayStarted(DayStartedEvent e)
        {
            if (_presence.IsInside)
            {
                _presence.Enter(StationSpawn.Bed);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Content;
using Novent.Gameplay.Interaction;
using Novent.Gameplay.Player;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.StationViews;
using Novent.Tests.Gameplay.Content;
using Novent.Tests.Gameplay.Trade;
using UnityEngine;

namespace Novent.Tests.Gameplay.StationViews
{
    /// <summary>The default station with the real walker and prompts in it.</summary>
    internal sealed class StationRig : IDisposable
    {
        public const float StepSeconds = 0.02f;
        public const float CellSize = 0.25f;

        public static readonly ContentDatabase Content = new(ProjectContent.Read("Tables", "*.csv"));
        public static readonly GameText Texts = new(ProjectContent.Read("Text", "*.csv"));

        public readonly StationPlan Plan = new(new StationLayoutSettings());
        public readonly PlayerNumbers Numbers = new();
        public readonly FakeRooms Rooms = new();
        public readonly FakeCommands Commands = new();
        public readonly Interactions Interactions;
        public readonly Walker Walker;
        public readonly StationPresence Presence;
        public readonly List<string> Opened = new();

        public StationRig()
        {
            EventBusRegistry.ClearAll();
            var session = new OfflineSession(1);
            Interactions = new Interactions(Commands);
            Walker = new Walker(Numbers, Interactions, () => session, Commands);
            Presence = new StationPresence(Plan, Walker, Interactions, new StationInteractions(Plan, Rooms));
            EventBus<RoomOpenedEvent>.Subscribe(e => Opened.Add(e.RoomId));
        }

        public GridPathfinder WaysTo(Vector2 target)
        {
            var ways = new GridPathfinder(Plan.Geometry, Numbers.BodyRadius, CellSize);
            Assert(ways.SetTarget(target));
            return ways;
        }

        public void Step(Vector2 move, bool isInteracting = false)
        {
            var wasInteracting = Commands.Command.InteractHeld;
            Commands.Command = new PlayerCommand
            {
                Move = move,
                InteractHeld = isInteracting,
                InteractPressed = isInteracting && !wasInteracting
            };
            Walker.Step(StepSeconds);
            Interactions.Step(StepSeconds);
        }

        /// <summary>Walks until the room's prompt shows. Returns the seconds it took, or infinity.</summary>
        public float WalkTo(StationSpot spot, float limit = 20f)
        {
            var ways = WaysTo(spot.Position);
            for (var seconds = 0f; seconds < limit; seconds += StepSeconds)
            {
                if (Interactions.Prompts.Count > 0 && Interactions.Prompts[0].TargetId == spot.RoomId)
                {
                    return seconds;
                }
                // The last bit straight on: somebody beside the spot may be nearer until then.
                Step(ways.TryGetDirection(Walker.Position, out var direction) ? direction : (spot.Position - Walker.Position).normalized);
            }
            return float.PositiveInfinity;
        }

        public void Dispose()
        {
            EventBusRegistry.ClearAll();
        }

        private static void Assert(bool isReachable)
        {
            NUnit.Framework.Assert.That(isReachable, "The target is walled in.");
        }
    }
}

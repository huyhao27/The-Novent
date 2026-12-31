using System;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>Puts the local walker in the station and takes it out again.</summary>
    public sealed class StationPresence
    {
        private readonly StationPlan _plan;
        private readonly IWalker _walker;
        private readonly IInteractions _interactions;
        private readonly IInteractionProvider _provider;

        public StationPresence(StationPlan plan, IWalker walker, IInteractions interactions, IInteractionProvider provider)
        {
            _plan = plan ?? throw new ArgumentNullException(nameof(plan));
            _walker = walker ?? throw new ArgumentNullException(nameof(walker));
            _interactions = interactions ?? throw new ArgumentNullException(nameof(interactions));
            _provider = provider ?? throw new ArgumentNullException(nameof(provider));
        }

        public bool IsInside { get; private set; }

        public Vector2 Position => _walker.Position;

        public string CurrentRoom => IsInside ? _plan.RoomAt(Position) : null;

        /// <summary>Also moves a walker already inside, e.g. to the bed when a new day starts.</summary>
        public void Enter(StationSpawn spawn)
        {
            var pose = _plan.Spawn(spawn);
            _walker.Enter(_plan.Geometry, pose.Position, pose.Facing);
            // The key still held from the panel or the scene before must not count as a press here.
            _interactions.Cancel();
            _interactions.AddProvider(_provider);
            IsInside = true;
        }

        /// <summary>
        /// Does nothing when already out, so a scene unloading late cannot pull the walker out of the
        /// port or the trip it has moved on to.
        /// </summary>
        public void Leave()
        {
            if (!IsInside)
            {
                return;
            }
            IsInside = false;
            _interactions.RemoveProvider(_provider);
            _walker.Leave();
        }
    }
}

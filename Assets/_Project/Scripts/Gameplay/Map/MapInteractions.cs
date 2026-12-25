using System;
using System.Collections.Generic;
using Novent.Core.Requests;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Map;

namespace Novent.Gameplay.Map
{
    /// <summary>Oxy caches, door posts and the way in and out of Cinder. Nodes belong to Gear, which knows tools and Cargo.</summary>
    public sealed class MapInteractions : IInteractionProvider
    {
        // Collision leaves a flyer pressed against the wall just outside the area, by rounding.
        private const float AreaMargin = 1e-4f;

        private static readonly TextRef s_enterCinder = new("prompt.portal.cinder");
        private static readonly TextRef s_leaveCinder = new("prompt.portal.belt");

        private readonly TripMap _map;
        private readonly IRequestChannel _requests;

        public MapInteractions(TripMap map, IRequestChannel requests)
        {
            _map = map ?? throw new ArgumentNullException(nameof(map));
            _requests = requests ?? throw new ArgumentNullException(nameof(requests));
        }

        public void Collect(IInteractionActor actor, List<InteractionOption> options)
        {
            MapScene scene = _map.Current;
            if (scene == null)
            {
                return;
            }

            for (int i = 0; i < scene.Portals.Count; i++)
            {
                MapPortal portal = scene.Portals[i];
                if (MapRequests.Contains(portal.Area, actor.Position, AreaMargin))
                {
                    options.Add(new InteractionOption(
                        InteractionKinds.Portal,
                        portal.Id,
                        portal.Area.center,
                        InteractionPriority.Portal,
                        portal.HoldSeconds,
                        availability: _map.CheckPortal(portal.Id),
                        label: portal.ToSceneId == SceneIds.Cinder ? s_enterCinder : s_leaveCinder));
                }
            }

            for (int i = 0; i < scene.Sockets.Count; i++)
            {
                DoorSocket socket = scene.Sockets[i];
                if (CanUse(actor, socket))
                {
                    Verdict verdict = _map.CheckSocket(socket);
                    options.Add(new InteractionOption(
                        InteractionKinds.PowerSocket,
                        socket.DoorId,
                        socket.Position,
                        verdict.IsOk ? InteractionPriority.PowerSocket : InteractionPriority.Locked,
                        _map.Sockets.HoldSeconds,
                        interrupts: InteractionInterrupts.AnyHit,
                        availability: verdict));
                }
            }

            for (int i = 0; _map.HasCacheUsesLeft && i < scene.Caches.Count; i++)
            {
                OxygenCachePoint cache = scene.Caches[i];
                if (CanUse(actor, cache))
                {
                    options.Add(new InteractionOption(
                        InteractionKinds.Cache,
                        cache.Id,
                        cache.Position,
                        InteractionPriority.Cache,
                        cache.HoldSeconds,
                        interrupts: InteractionInterrupts.AnyHit));
                }
            }
        }

        public bool CanContinue(IInteractionActor actor, in InteractionOption option)
        {
            MapScene scene = _map.Current;
            if (scene == null)
            {
                return false;
            }

            for (int i = 0; i < scene.Portals.Count; i++)
            {
                if (option.Kind == InteractionKinds.Portal && scene.Portals[i].Id == option.TargetId)
                {
                    return MapRequests.Contains(scene.Portals[i].Area, actor.Position, AreaMargin);
                }
            }

            if (option.Kind == InteractionKinds.PowerSocket)
            {
                return _map.TryFindSocket(option.TargetId, out DoorSocket socket) && CanUse(actor, socket);
            }

            for (int i = 0; i < scene.Caches.Count; i++)
            {
                if (option.Kind == InteractionKinds.Cache && scene.Caches[i].Id == option.TargetId)
                {
                    return CanUse(actor, scene.Caches[i]);
                }
            }

            return false;
        }

        public void Complete(IInteractionActor actor, in InteractionOption option)
        {
            if (option.Kind == InteractionKinds.Portal)
            {
                _requests.Send(new EnterPortalRequest { PortalId = option.TargetId });
            }
            else if (option.Kind == InteractionKinds.PowerSocket)
            {
                _requests.Send(new OpenDoorRequest { DoorId = option.TargetId });
            }
            else
            {
                _requests.Send(new UseCacheRequest { CacheId = option.TargetId });
            }
        }

        private bool CanUse(IInteractionActor actor, DoorSocket socket)
        {
            float range = _map.Sockets.UseRange;
            return !socket.IsPowered && (socket.Position - actor.Position).sqrMagnitude <= range * range;
        }

        private bool CanUse(IInteractionActor actor, OxygenCachePoint cache)
        {
            return !cache.IsUsed && (cache.Position - actor.Position).sqrMagnitude <= _map.PickupRadius * _map.PickupRadius;
        }
    }
}

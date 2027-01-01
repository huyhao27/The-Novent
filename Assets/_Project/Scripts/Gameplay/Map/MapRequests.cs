using System;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Gameplay.Map
{
    /// <summary>The host's side of everything players do to the map: checks the request, then changes the map.</summary>
    public sealed class MapRequests : IDisposable
    {
        // A client's flyer moved on while its request travelled, u.
        private const float ReachLeeway = 2f;

        private readonly TripMap _map;
        private readonly IRequestChannel _requests;
        private readonly Func<IFlyers> _flyers;

        public MapRequests(TripMap map, IRequestChannel requests, Func<IFlyers> flyers)
        {
            _map = map ?? throw new ArgumentNullException(nameof(map));
            _requests = requests ?? throw new ArgumentNullException(nameof(requests));
            _flyers = flyers ?? throw new ArgumentNullException(nameof(flyers));
            _requests.Register<DamageNodeRequest>(HandleDamageNode);
            _requests.Register<TakeNodeRequest>(HandleTakeNode);
            _requests.Register<UseCacheRequest>(HandleUseCache);
            _requests.Register<OpenDoorRequest>(HandleOpenDoor);
            _requests.Register<EnterPortalRequest>(HandleEnterPortal);
        }

        public void Dispose()
        {
            _requests.Unregister<DamageNodeRequest>(HandleDamageNode);
            _requests.Unregister<TakeNodeRequest>(HandleTakeNode);
            _requests.Unregister<UseCacheRequest>(HandleUseCache);
            _requests.Unregister<OpenDoorRequest>(HandleOpenDoor);
            _requests.Unregister<EnterPortalRequest>(HandleEnterPortal);
        }

        // Tool and range are the mining tool's business; the map only knows what still stands.
        private void HandleDamageNode(PlayerId sender, DamageNodeRequest request)
        {
            // Written so that NaN is refused too.
            if (!CanAct(sender) || !(request.Amount > 0f) || !_map.TryFindHere(request.NodeId, out MapNode node) || node.Durability <= 0f)
            {
                return;
            }

            node.Durability = Mathf.Max(0f, node.Durability - request.Amount);
            if (node.Durability <= 0f)
            {
                _map.Take(sender, node);
            }
        }

        private void HandleTakeNode(PlayerId sender, TakeNodeRequest request)
        {
            // A node with durability has to be broken, not picked up.
            if (_map.TryFindHere(request.NodeId, out MapNode node)
                && node.Durability <= 0f
                && IsNear(sender, node.Position))
            {
                _map.Take(sender, node);
            }
        }

        private void HandleUseCache(PlayerId sender, UseCacheRequest request)
        {
            if (_map.Current == null || !_map.HasCacheUsesLeft)
            {
                return;
            }

            for (int i = 0; i < _map.Current.Caches.Count; i++)
            {
                OxygenCachePoint cache = _map.Current.Caches[i];
                if (cache.Id == request.CacheId && !cache.IsUsed && IsNear(sender, cache.Position))
                {
                    _map.UseCache(sender, cache);
                    return;
                }
            }
        }

        private void HandleOpenDoor(PlayerId sender, OpenDoorRequest request)
        {
            if (!CanAct(sender))
            {
                return;
            }
            if (!_map.TryFindSocket(request.DoorId, out DoorSocket socket))
            {
                _map.TryOpenDoor(request.DoorId);
            }
            else if (IsNear(sender, socket.Position, _map.Sockets.UseRange))
            {
                _map.Power(socket);
            }
        }

        private void HandleEnterPortal(PlayerId sender, EnterPortalRequest request)
        {
            if (_map.Current == null || !_map.CheckPortal(request.PortalId).IsOk
                || !TryGetPosition(sender, out Vector2 position))
            {
                return;
            }

            for (int i = 0; i < _map.Current.Portals.Count; i++)
            {
                MapPortal portal = _map.Current.Portals[i];
                if (portal.Id == request.PortalId && Contains(portal.Area, position, ReachLeeway))
                {
                    _map.MoveTo(portal.ToSceneId);
                    return;
                }
            }
        }

        internal static bool Contains(Rect area, Vector2 position, float margin)
        {
            return position.x >= area.xMin - margin && position.x <= area.xMax + margin
                && position.y >= area.yMin - margin && position.y <= area.yMax + margin;
        }

        private bool IsNear(PlayerId player, Vector2 target)
        {
            return IsNear(player, target, _map.PickupRadius);
        }

        private bool IsNear(PlayerId player, Vector2 target, float range)
        {
            float reach = range + ReachLeeway;
            return TryGetPosition(player, out Vector2 position) && (position - target).sqrMagnitude <= reach * reach;
        }

        private bool CanAct(PlayerId player)
        {
            var flyers = _flyers();
            return flyers?.Local?.UsesHostOxygen != true
                || (flyers.TryGet(player, out var flyer) && CrewCanAct(flyer));
        }

        private static bool CrewCanAct(IFlyer flyer) => flyer.IsOutside && !flyer.IsSuffocating && flyer.Oxygen > 0f;

        private bool TryGetPosition(PlayerId player, out Vector2 position)
        {
            position = default;
            IFlyers flyers = _flyers();
            if (flyers == null || !flyers.TryGet(player, out IFlyer flyer) || (flyer.UsesHostOxygen && !CrewCanAct(flyer)))
            {
                return false;
            }

            position = flyer.Position;
            return true;
        }
    }
}

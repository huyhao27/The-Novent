using System;
using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Gameplay.Expedition
{
    /// <summary>
    /// Who is out, where they are and what they carry. Map, Player and Gear join trips through
    /// IExpedition and so install after it, hence the lookups.
    /// </summary>
    public sealed class TripCrew
    {
        private readonly Func<INetSession> _session;
        private readonly Func<ITripMap> _map;
        private readonly Func<IFlyers> _flyers;
        private readonly Func<IGearAuthority> _gear;
        private readonly Func<IRescuePods> _pods;

        public TripCrew(Func<INetSession> session, Func<ITripMap> map, Func<IFlyers> flyers, Func<IGearAuthority> gear,
            Func<IRescuePods> pods = null)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _map = map ?? throw new ArgumentNullException(nameof(map));
            _flyers = flyers ?? throw new ArgumentNullException(nameof(flyers));
            _gear = gear ?? throw new ArgumentNullException(nameof(gear));
            _pods = pods;
        }

        public IReadOnlyList<PlayerId> Players => _session().Players;

        public bool IsHost => _session().IsHost;

        public INetSession Session => _session();

        public string ProfileOf(PlayerId player)
        {
            return (_session() as IPlayerProfiles)?.ProfileOf(player) ?? player.ToString();
        }

        public IReadOnlyList<IFlyer> Flyers => _flyers()?.All ?? Array.Empty<IFlyer>();

        public bool TryGetFlyer(PlayerId player, out IFlyer flyer)
        {
            flyer = null;
            return _flyers()?.TryGet(player, out flyer) == true;
        }

        public float? OxygenOf(PlayerId player)
        {
            var flyers = _flyers();
            return flyers != null && flyers.TryGet(player, out var flyer) ? flyer.Oxygen : null;
        }

        public int WorldSeed => _session().WorldSeed;

        public MapScene Scene => _map()?.Current;

        public void MoveTo(string sceneId) => (_map() as IMovableMap)?.MoveTo(sceneId);

        public void FollowMap(bool isFirstMap) => (_map() as IMovableMap)?.FollowHost(isFirstMap);

        public bool IsLocal(PlayerId player)
        {
            return player == _session().LocalPlayer;
        }

        public bool TryGetLocalPosition(out Vector2 position)
        {
            return TryGetPosition(_session().LocalPlayer, out position);
        }

        public bool TryGetPosition(PlayerId player, out Vector2 position)
        {
            position = default;
            var flyers = _flyers();
            if (flyers == null || !flyers.TryGet(player, out var flyer))
            {
                return false;
            }
            position = flyer.Position;
            return true;
        }

        /// <summary>Null when that player carries nothing at all.</summary>
        public void BoardLocal() => (_flyers()?.Local as ICrewFlyer)?.Board();

        public void ApplyLocalOxygen(in CrewOxygen oxygen) => (_flyers()?.Local as IRescueFlyer)?.ApplyCrewOxygen(oxygen);

        public void DeliverDockedPods() => _pods?.Invoke()?.DeliverDocked();

        public ICargo CargoOf(PlayerId player)
        {
            return _gear()?.CargoOf(player);
        }
    }
}

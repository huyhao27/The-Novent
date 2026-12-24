using System;
using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Player;

namespace Novent.Gameplay.Player
{
    /// <summary>The flyers of the trip: the local one, simulated here, and the remote ones the network layer adds.</summary>
    public sealed class FlyerRoster : IFlyers, IFlyerRegistry
    {
        private readonly List<IFlyer> _all = new();

        public IFlyer Local { get; private set; }

        public IReadOnlyList<IFlyer> All => _all;

        public bool TryGet(PlayerId player, out IFlyer flyer)
        {
            var index = IndexOf(player);
            flyer = index < 0 ? null : _all[index];
            return flyer != null;
        }

        public void AddRemote(IFlyer flyer)
        {
            if (flyer == null)
            {
                throw new ArgumentNullException(nameof(flyer));
            }
            if (Local != null && Local.Owner == flyer.Owner)
            {
                throw new ArgumentException($"{flyer.Owner} is the local player; its flyer is simulated here.", nameof(flyer));
            }
            RemoveRemote(flyer.Owner);
            _all.Add(flyer);
        }

        public void RemoveRemote(PlayerId owner)
        {
            var index = IndexOf(owner);
            if (index >= 0 && !ReferenceEquals(_all[index], Local))
            {
                _all.RemoveAt(index);
            }
        }

        public void SetLocal(IFlyer flyer)
        {
            RemoveRemote(flyer.Owner);
            Local = flyer;
            _all.Insert(0, flyer);
        }

        public void Clear()
        {
            Local = null;
            _all.Clear();
        }

        private int IndexOf(PlayerId player)
        {
            for (var i = 0; i < _all.Count; i++)
            {
                if (_all[i].Owner == player)
                {
                    return i;
                }
            }
            return -1;
        }
    }
}

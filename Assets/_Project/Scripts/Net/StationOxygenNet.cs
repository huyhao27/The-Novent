using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Expedition;
using Unity.Netcode;

namespace Novent.Net
{
    /// <summary>The station tanks on the persistent World State network prefab.</summary>
    public sealed class StationOxygenNet : NetworkBehaviour
    {
        private NetworkList<StationOxygenData> _tanks;
        private readonly List<StationOxygenState> _snapshot = new();
        private ISyncedStationOxygen _oxygen;
        private INetSession _session;

        private void Awake()
        {
            _tanks = new NetworkList<StationOxygenData>();
        }

        public override void OnNetworkSpawn()
        {
            Services.TryGet(out _oxygen);
            Services.TryGet(out _session);
            if (_oxygen == null)
            {
                return;
            }
            if (IsServer)
            {
                WriteSnapshot();
            }
            else
            {
                _tanks.OnListChanged += HandleChanged;
                ReadSnapshot();
            }
        }

        public override void OnNetworkDespawn()
        {
            _tanks.OnListChanged -= HandleChanged;
            if (!IsServer)
            {
                _snapshot.Clear();
                _oxygen?.ApplySnapshot(_snapshot);
            }
        }

        private void LateUpdate()
        {
            if (IsSpawned && IsServer && _oxygen != null)
            {
                WriteSnapshot();
            }
        }

        private void WriteSnapshot()
        {
            var players = _session.Players;
            while (_tanks.Count > players.Count)
            {
                _tanks.RemoveAt(_tanks.Count - 1);
            }
            for (var i = 0; i < players.Count; i++)
            {
                var tank = _oxygen.OxygenOf(players[i]);
                var data = new StationOxygenData
                {
                    Player = tank.Player.Value, Amount = tank.Amount, Capacity = tank.Capacity,
                    IsPumping = tank.IsPumping, IsReadyToDepart = tank.IsReadyToDepart
                };
                if (i == _tanks.Count)
                {
                    _tanks.Add(data);
                }
                else if (!_tanks[i].Equals(data))
                {
                    _tanks[i] = data;
                }
            }
        }

        private void HandleChanged(NetworkListEvent<StationOxygenData> change) => ReadSnapshot();

        private void ReadSnapshot()
        {
            _snapshot.Clear();
            foreach (var tank in _tanks)
            {
                _snapshot.Add(new StationOxygenState(new PlayerId(tank.Player), tank.Amount, tank.Capacity,
                    tank.IsPumping, tank.IsReadyToDepart));
            }
            _oxygen.ApplySnapshot(_snapshot);
        }
    }
}

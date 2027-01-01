using System;
using System.Collections.Generic;
using System.IO;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Trade
{
    /// <summary>Who is holding at the cooling valve or at a ship's charger. One worker per station.</summary>
    public sealed class WorkerHolds
    {
        private readonly List<Holder> _holders = new();

        private readonly struct Holder
        {
            public Holder(PlayerId player, TradeWork work, int dock)
            {
                Player = player;
                Work = work;
                Dock = dock;
            }

            public readonly PlayerId Player;
            public readonly TradeWork Work;
            public readonly int Dock;
        }

        /// <summary>Does nothing while somebody else holds there. Stop the player's other work first.</summary>
        public void Start(PlayerId player, TradeWork work, int dock)
        {
            foreach (var holder in _holders)
            {
                if (holder.Work == work && (work == TradeWork.Cooling || holder.Dock == dock))
                {
                    return;
                }
            }
            _holders.Add(new Holder(player, work, dock));
        }

        public bool IsHolding(PlayerId player, TradeWork work, int dock)
        {
            foreach (var holder in _holders)
            {
                if (holder.Player == player && holder.Work == work && holder.Dock == dock)
                {
                    return true;
                }
            }
            return false;
        }

        public bool HasWorkerAt(TradeWork work, int dock)
        {
            foreach (var holder in _holders)
            {
                if (holder.Work == work && (work == TradeWork.Cooling || holder.Dock == dock))
                {
                    return true;
                }
            }
            return false;
        }

        /// <returns>False when the player held nothing.</returns>
        public bool Stop(PlayerId player, out TradeWork work, out int dock)
        {
            for (var i = 0; i < _holders.Count; i++)
            {
                if (_holders[i].Player == player)
                {
                    work = _holders[i].Work;
                    dock = _holders[i].Dock;
                    _holders.RemoveAt(i);
                    return true;
                }
            }
            work = default;
            dock = 0;
            return false;
        }

        internal void WriteSync(BinaryWriter writer)
        {
            writer.Write(_holders.Count);
            foreach (var holder in _holders)
            {
                writer.Write(holder.Player.Value);
                writer.Write((int)holder.Work);
                writer.Write(holder.Dock);
            }
        }

        internal void ReadSync(BinaryReader reader)
        {
            for (int i = 0, count = reader.ReadInt32(); i < count; i++)
            {
                Start(new PlayerId(reader.ReadUInt64()), (TradeWork)reader.ReadInt32(), reader.ReadInt32());
            }
        }

        internal void AddPlayers(List<PlayerId> players)
        {
            foreach (var holder in _holders)
            {
                if (!players.Contains(holder.Player))
                {
                    players.Add(holder.Player);
                }
            }
        }

        internal void Check(Func<PlayerId, TradeWork, int, bool> canContinue, Action<PlayerId> stop)
        {
            for (var i = _holders.Count - 1; i >= 0; i--)
            {
                var holder = _holders[i];
                if (!canContinue(holder.Player, holder.Work, holder.Dock))
                {
                    stop(holder.Player);
                }
            }
        }

        public void Step(double deltaTime, SessionState state, FabricatorLine fabricator, ServiceDesk services)
        {
            foreach (var holder in _holders)
            {
                if (holder.Work == TradeWork.Cooling)
                {
                    fabricator.Cool(deltaTime);
                }
                else
                {
                    services.Charge(state.Docks[holder.Dock].Ship, deltaTime);
                }
            }
        }
    }
}

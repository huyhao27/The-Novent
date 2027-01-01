using System;
using System.Collections.Generic;
using System.IO;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Trade;
using UnityEngine;

namespace Novent.Gameplay.Trade
{
    public sealed partial class TradeSession
    {
        // The default trade relay sends 10 snapshots per second. Stop advancing if a packet is late.
        private const float DisplayHorizon = 0.1f;

        private bool _hasDisplay;
        private bool _isDisplayClockRunning;
        private float _displayAge;
        private float _jobRate;
        private float _heatRate;

        public float DisplayTime => _hasDisplay
            ? Mathf.Clamp(Time + (_isDisplayClockRunning ? _displayAge : 0f), 0f, Duration) : Time;

        public float DisplayJobProgress => _hasDisplay ? Mathf.Clamp01(JobProgress + _jobRate * _displayAge) : JobProgress;

        public float DisplayHeat => _hasDisplay ? Mathf.Clamp(Heat + _heatRate * _displayAge, 0f, MaxHeat) : Heat;

        internal void PrepareDisplay(TradeSession previous)
        {
            _hasDisplay = true;
            _isDisplayClockRunning = IsClockRunning;
            if (previous == null || previous.Stage != Stage)
            {
                return;
            }
            var interval = _state.Time - previous._state.Time;
            if (interval <= 0d)
            {
                return;
            }

            _heatRate = (float)((Heat - previous.Heat) / interval);
            if (!IsOverheated && JobProductKey != null && JobProductKey == previous.JobProductKey
                && JobSlot == previous.JobSlot && JobProgress >= previous.JobProgress)
            {
                _jobRate = (float)((JobProgress - previous.JobProgress) / interval);
            }
        }

        internal void AdvanceDisplay(float deltaTime)
        {
            _displayAge = Mathf.Clamp(_displayAge + deltaTime, 0f, DisplayHorizon);
            foreach (var dock in _state.Docks)
            {
                var ship = dock.Ship;
                if (ship == null)
                {
                    continue;
                }
                ship.DisplayAge = _displayAge;
                if (ship.State == ShipState.Waiting && ship.Order != null)
                {
                    ship.Order.DisplayAge = _displayAge;
                }
                if (ship.State == ShipState.Served && ship.Service != null)
                {
                    ship.Service.DisplayAge = _displayAge;
                }
            }
        }

        internal void WriteSync(BinaryWriter writer)
        {
            writer.Write(OpeningRank);
            writer.Write(PotentialArrivals);
            writer.Write(_state.Time);
            writer.Write(_state.Waste);
            writer.Write(_state.HasInterpreter);
            writer.Write(_state.History.servicesFinished);
            writer.Write(_state.Menu.Count);
            foreach (var item in _state.Menu)
            {
                writer.Write(item.ProductKey);
                writer.Write(item.Limit);
                writer.Write(item.Sold);
                writer.Write(item.Reserved);
            }
            foreach (var dock in _state.Docks)
            {
                writer.Write(dock.NeedsReset);
                WriteShip(writer, dock.Ship);
            }
            writer.Write(_state.Queue.Count);
            foreach (var ship in _state.Queue)
            {
                WriteShip(writer, ship);
            }
            // Dock entries own the orders. Their ids recover the original order of arrival.
            foreach (var key in _state.Counter)
            {
                writer.Write(key ?? string.Empty);
            }
            WriteBag(writer, _state.Stash);
            WriteBag(writer, _state.Loaded);
            writer.Write(_state.Hands.Count);
            foreach (var held in _state.Hands)
            {
                writer.Write(held.Key.Value);
                writer.Write(held.Value);
            }
            writer.Write(JobProductKey ?? string.Empty);
            writer.Write(JobProgress);
            writer.Write(JobSlot);
            writer.Write((int)Block);
            writer.Write(Heat);
            writer.Write(IsOverheated);
            _workers.WriteSync(writer);
            writer.Write(_state.Stats.Goods);
            writer.Write(_state.Stats.Tips);
            writer.Write(_state.Stats.ServicePay);
            writer.Write(_state.Stats.ReputationChange);
            writer.Write(_state.Stats.OrdersTaken);
            writer.Write(_state.Stats.OrdersDelivered);
            writer.Write(_state.Stats.ShipsLeft);
            writer.Write(_state.Stats.ServicesAccepted);
            writer.Write(_state.Stats.ServicesDone);
            writer.Write(_state.Stats.HasDisposedWaste);
            writer.Write(_state.Stats.HasCooled);
        }

        internal void ReadSync(BinaryReader reader)
        {
            OpeningRank = reader.ReadInt32();
            PotentialArrivals = reader.ReadInt32();
            _state.Time = reader.ReadDouble();
            _state.Waste = reader.ReadDouble();
            _state.HasInterpreter = reader.ReadBoolean();
            _state.History.servicesFinished = reader.ReadInt32();
            for (int i = 0, count = reader.ReadInt32(); i < count; i++)
            {
                _state.Menu.Add(new MenuItem(_state.Catalog.Get(reader.ReadString()), reader.ReadInt32())
                {
                    Sold = reader.ReadInt32(),
                    Reserved = reader.ReadInt32()
                });
            }
            foreach (var dock in _state.Docks)
            {
                dock.NeedsReset = reader.ReadBoolean();
                dock.Ship = ReadShip(reader);
                if (dock.Ship?.Order != null)
                {
                    _state.Orders.Add(dock.Ship.Order);
                }
            }
            _state.Orders.Sort((first, second) => first.Id.CompareTo(second.Id));
            for (int i = 0, count = reader.ReadInt32(); i < count; i++)
            {
                _state.Queue.Add(ReadShip(reader));
            }
            for (var i = 0; i < _state.Counter.Length; i++)
            {
                _state.Counter[i] = ReadOptionalKey(reader);
            }
            ReadBag(reader, _state.Stash);
            ReadBag(reader, _state.Loaded);
            for (int i = 0, count = reader.ReadInt32(); i < count; i++)
            {
                _state.Hands.Add(new PlayerId(reader.ReadUInt64()), reader.ReadString());
            }
            _fabricator.ApplyView(ReadOptionalKey(reader), reader.ReadSingle(), reader.ReadInt32(),
                (TradeBlock)reader.ReadInt32(), reader.ReadSingle(), reader.ReadBoolean());
            _workers.ReadSync(reader);
            _state.Stats.Goods = reader.ReadInt32();
            _state.Stats.Tips = reader.ReadInt32();
            _state.Stats.ServicePay = reader.ReadInt32();
            _state.Stats.ReputationChange = reader.ReadInt32();
            _state.Stats.OrdersTaken = reader.ReadInt32();
            _state.Stats.OrdersDelivered = reader.ReadInt32();
            _state.Stats.ShipsLeft = reader.ReadInt32();
            _state.Stats.ServicesAccepted = reader.ReadInt32();
            _state.Stats.ServicesDone = reader.ReadInt32();
            _state.Stats.HasDisposedWaste = reader.ReadBoolean();
            _state.Stats.HasCooled = reader.ReadBoolean();
        }

        private static void WriteShip(BinaryWriter writer, Ship ship)
        {
            writer.Write(ship != null);
            if (ship == null)
            {
                return;
            }
            writer.Write(ship.Id);
            writer.Write(ship.TypeId ?? string.Empty);
            writer.Write(ship.ProfessionId ?? string.Empty);
            writer.Write(ship.IsRepaired);
            writer.Write(ship.Dock);
            writer.Write((int)ship.State);
            writer.Write(ship.Timer);
            writer.Write(ship.Waited);
            writer.Write(ship.Item?.ProductKey ?? string.Empty);
            writer.Write(ship.Order != null);
            if (ship.Order != null)
            {
                writer.Write(ship.Order.Id);
                writer.Write(ship.Order.Item.ProductKey);
                writer.Write(ship.Order.Max);
                writer.Write(ship.Order.Left);
            }
            var service = ship.Service;
            writer.Write(service != null);
            if (service == null)
            {
                return;
            }
            writer.Write((int)service.Kind);
            writer.Write((int)service.Timing);
            writer.Write(service.Max);
            writer.Write((int)service.State);
            writer.Write(service.Left);
            writer.Write(service.Pause);
            writer.Write(service.Charge);
            writer.Write(service.ZoneFrom);
            writer.Write(service.ZoneTo);
            writer.Write(service.FaultyModule);
            writer.Write(service.WrongModule);
            writer.Write(service.Leaks.Length);
            foreach (var leak in service.Leaks)
            {
                writer.Write(leak.Stand.x);
                writer.Write(leak.Stand.y);
                writer.Write(leak.Mark.x);
                writer.Write(leak.Mark.y);
                writer.Write(leak.IsSealed);
            }
        }

        private Ship ReadShip(BinaryReader reader)
        {
            if (!reader.ReadBoolean())
            {
                return null;
            }
            var ship = new Ship(reader.ReadInt32(), reader.ReadString())
            {
                ProfessionId = ReadOptionalKey(reader),
                IsRepaired = reader.ReadBoolean(),
                Dock = reader.ReadInt32(),
                State = (ShipState)reader.ReadInt32(),
                Timer = reader.ReadDouble(),
                Waited = reader.ReadDouble(),
                Item = FindMenuItem(ReadOptionalKey(reader))
            };
            if (reader.ReadBoolean())
            {
                ship.Order = new Order(reader.ReadInt32(), ship.Dock, FindMenuItem(reader.ReadString()), reader.ReadDouble())
                {
                    Left = reader.ReadDouble()
                };
            }
            if (!reader.ReadBoolean())
            {
                return ship;
            }
            var service = new ShipService((ServiceKind)reader.ReadInt32(), (ServiceTiming)reader.ReadInt32(),
                reader.ReadDouble(), _state.History)
            {
                State = (ServiceState)reader.ReadInt32(),
                Left = reader.ReadDouble(),
                Pause = reader.ReadDouble(),
                Charge = reader.ReadDouble(),
                ZoneFrom = reader.ReadDouble(),
                ZoneTo = reader.ReadDouble(),
                FaultyModule = reader.ReadInt32(),
                WrongModule = reader.ReadInt32(),
                Leaks = new Leak[reader.ReadInt32()]
            };
            for (var i = 0; i < service.Leaks.Length; i++)
            {
                service.Leaks[i] = new Leak(new Vector2(reader.ReadSingle(), reader.ReadSingle()),
                    new Vector2(reader.ReadSingle(), reader.ReadSingle())) { IsSealed = reader.ReadBoolean() };
            }
            ship.Service = service;
            return ship;
        }

        private MenuItem FindMenuItem(string key) => _state.Menu.Find(item => item.ProductKey == key);

        private static string ReadOptionalKey(BinaryReader reader)
        {
            var key = reader.ReadString();
            return key.Length == 0 ? null : key;
        }

        private static void WriteBag(BinaryWriter writer, Dictionary<string, int> bag)
        {
            writer.Write(bag.Count);
            foreach (var pair in bag)
            {
                writer.Write(pair.Key);
                writer.Write(pair.Value);
            }
        }

        private static void ReadBag(BinaryReader reader, Dictionary<string, int> bag)
        {
            for (int i = 0, count = reader.ReadInt32(); i < count; i++)
            {
                bag.Add(reader.ReadString(), reader.ReadInt32());
            }
        }
    }
}

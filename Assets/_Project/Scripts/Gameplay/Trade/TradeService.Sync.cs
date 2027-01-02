using System;
using System.Collections.Generic;
using System.IO;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Trade
{
    public sealed partial class TradeService
    {
        private TradeSession _replica;
        private bool _hasEnteredReplica;
        private bool _hasReplicaState;
        private int _viewReputation;
        private int _viewHighestRank;
        private int _viewSessionsPlayed;

        internal bool IsGuest => !_net().IsHost;

        public void WriteSync(BinaryWriter writer)
        {
            writer.Write(Reputation);
            writer.Write(HighestRank);
            writer.Write(SessionsPlayed);
            writer.Write(_menuRevision);
            writer.Write(_skipRevision);
            writer.Write((int)_preparationPhase);
            writer.Write(_draft?.Length ?? -1);
            if (_draft != null)
            {
                foreach (var line in _draft)
                {
                    writer.Write(line.ProductKey);
                    writer.Write(line.Quantity);
                }
            }
            WritePlayers(writer, _ready);
            WritePlayers(writer, _skipYes);
            var session = (TradeSession)Session;
            writer.Write(session != null);
            if (session != null)
            {
                writer.Write((int)session.Stage);
                session.WriteSync(writer);
            }
            writer.Write(LastReport != null);
            if (LastReport != null)
            {
                WriteReport(writer, LastReport);
            }
        }

        public void ReadSync(BinaryReader reader)
        {
            if (_net().IsHost)
            {
                return;
            }
            var hasPreviousSnapshot = _hasReplicaState;
            var previousPreparation = PreparationStamp();
            _viewReputation = reader.ReadInt32();
            _viewHighestRank = reader.ReadInt32();
            _viewSessionsPlayed = reader.ReadInt32();
            _menuRevision = reader.ReadInt32();
            _skipRevision = reader.ReadInt32();
            _preparationPhase = (DayPhase)reader.ReadInt32();
            var length = reader.ReadInt32();
            _draft = length < 0 ? null : new MenuLine[length];
            for (var i = 0; i < length; i++)
            {
                _draft[i] = new MenuLine { ProductKey = reader.ReadString(), Quantity = reader.ReadInt32() };
            }
            ReadPlayers(reader, _ready);
            ReadPlayers(reader, _skipYes);

            var previousSession = _replica;
            _replica = null;
            if (reader.ReadBoolean())
            {
                var stage = (TradeStage)reader.ReadInt32();
                var state = new SessionState(_balance, _settings, _catalog, _layout, new TradeSaveData(),
                    null, null, null, stage);
                _replica = new TradeSession(state, Array.Empty<MenuLine>(), Array.Empty<ItemAmount>(), 0);
                _replica.ReadSync(reader);
                _replica.PrepareDisplay(previousSession);
            }
            var previousReport = LastReport;
            LastReport = reader.ReadBoolean() ? ReadReport(reader) : null;
            _hasReplicaState = true;
            if (previousPreparation != PreparationStamp())
            {
                PublishPreparation();
            }
            if (previousReport?.OxygenSold != LastReport?.OxygenSold)
            {
                EventBus<TradePreparationChangedEvent>.Publish(new TradePreparationChangedEvent());
            }
            if (previousSession == null && _replica != null)
            {
                EventBus<TradeStartedEvent>.Publish(new TradeStartedEvent());
            }
            if (hasPreviousSnapshot && LastReport != null && previousReport?.Day != LastReport.Day)
            {
                EventBus<TradeEndedEvent>.Publish(new TradeEndedEvent(LastReport.Tally, LastReport.ReputationChange,
                    LastReport.OrdersDelivered > 0));
            }
        }

        private (int, int, DayPhase, int, bool, int, bool, bool) PreparationStamp() =>
            (_menuRevision, _skipRevision, _preparationPhase, ReadyCount, IsReady, _skipYes.Count, HasVotedToSkip, _draft != null);

        public void ClearSync()
        {
            if (_hasReplicaState)
            {
                _hasReplicaState = false;
                LastReport = null;
                ResetPreparation();
            }
            _replica = null;
            LeaveReplica();
        }

        private void StepReplica(float deltaTime)
        {
            if (_replica == null || IsPortScene?.Invoke() == false)
            {
                LeaveReplica();
                return;
            }
            if (!_hasEnteredReplica)
            {
                Presence?.Enter();
                _hasEnteredReplica = true;
            }
            _replica.AdvanceDisplay(deltaTime);
            Presence?.Step();
        }

        private void LeaveReplica()
        {
            if (_hasEnteredReplica)
            {
                // StationStage has already installed its own actor if the scene changed first.
                if (IsPortScene?.Invoke() != false)
                {
                    Presence?.Leave();
                }
                else
                {
                    Presence?.Detach();
                }
                _hasEnteredReplica = false;
            }
        }

        private static void WritePlayers(BinaryWriter writer, HashSet<PlayerId> players)
        {
            writer.Write(players.Count);
            foreach (var player in players)
            {
                writer.Write(player.Value);
            }
        }

        private static void ReadPlayers(BinaryReader reader, HashSet<PlayerId> players)
        {
            players.Clear();
            for (int i = 0, count = reader.ReadInt32(); i < count; i++)
            {
                players.Add(new PlayerId(reader.ReadUInt64()));
            }
        }

        private static void WriteReport(BinaryWriter writer, TradeReport report)
        {
            writer.Write(report.Day);
            writer.Write((int)report.Stage);
            writer.Write(report.IsTemporary);
            writer.Write(report.OxygenSold);
            writer.Write(report.Goods);
            writer.Write(report.Tips);
            writer.Write(report.ServicePay);
            writer.Write(report.Tally);
            writer.Write(report.OrdersTaken);
            writer.Write(report.OrdersDelivered);
            writer.Write(report.ShipsLeft);
            writer.Write(report.ServicesAccepted);
            writer.Write(report.ServicesDone);
            WriteAmounts(writer, report.Sold);
            WriteAmounts(writer, report.Leftover);
            WriteAmounts(writer, report.Lost);
            writer.Write(report.ReputationBefore);
            writer.Write(report.ReputationChange);
            writer.Write(report.ReputationAfter);
            writer.Write(report.Rank);
            writer.Write(report.HighestRank);
            writer.Write(report.HasDisposedWaste);
            writer.Write(report.HasCooled);
            writer.Write(report.Cause.Key ?? string.Empty);
            if (!report.Cause.IsEmpty)
            {
                writer.Write((int)report.Cause.Args[0]);
            }
        }

        private static TradeReport ReadReport(BinaryReader reader)
        {
            var report = new TradeReport
            {
                Day = reader.ReadInt32(),
                Stage = (TradeStage)reader.ReadInt32(),
                IsTemporary = reader.ReadBoolean(),
                OxygenSold = reader.ReadInt32(),
                Goods = reader.ReadInt32(),
                Tips = reader.ReadInt32(),
                ServicePay = reader.ReadInt32(),
                Tally = reader.ReadInt32(),
                OrdersTaken = reader.ReadInt32(),
                OrdersDelivered = reader.ReadInt32(),
                ShipsLeft = reader.ReadInt32(),
                ServicesAccepted = reader.ReadInt32(),
                ServicesDone = reader.ReadInt32(),
                Sold = ReadAmounts(reader),
                Leftover = ReadAmounts(reader),
                Lost = ReadAmounts(reader),
                ReputationBefore = reader.ReadInt32(),
                ReputationChange = reader.ReadInt32(),
                ReputationAfter = reader.ReadInt32(),
                Rank = reader.ReadInt32(),
                HighestRank = reader.ReadInt32(),
                HasDisposedWaste = reader.ReadBoolean(),
                HasCooled = reader.ReadBoolean(),
            };
            var cause = reader.ReadString();
            if (cause.Length > 0)
            {
                report.Cause = new TextRef(cause, reader.ReadInt32());
            }
            return report;
        }

        private static void WriteAmounts(BinaryWriter writer, IReadOnlyList<ItemAmount> amounts)
        {
            writer.Write(amounts.Count);
            foreach (var amount in amounts)
            {
                writer.Write(amount.ItemId);
                writer.Write(amount.Quantity);
            }
        }

        private static ItemAmount[] ReadAmounts(BinaryReader reader)
        {
            var amounts = new ItemAmount[reader.ReadInt32()];
            for (var i = 0; i < amounts.Length; i++)
            {
                amounts[i] = new ItemAmount(reader.ReadString(), reader.ReadInt32());
            }
            return amounts;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using Novent.Gameplay.Shared.Content;

namespace Novent.Gameplay.Trade
{
    /// <summary>The trading numbers, read once from ThamSoDon.csv and GameRule.csv.</summary>
    public sealed class TradeBalance
    {
        private const string Rules = "GameRule";
        private const string Chapter = "c1";
        private const string FirstRank = "c1_rank1";
        private const string TwoPlayers = "2p";

        public readonly double SessionDuration;
        public readonly double ArrivalWindowEnd;
        public readonly double LateOrderCutoff;
        public readonly double BaseCustomers;
        public readonly double DemandVariation;
        public readonly int DemandMinimum;
        public readonly double CoopDemandMultiplier;
        public readonly int QueueCapacity;
        public readonly double QueueTimeout;
        public readonly double DockingDuration;
        public readonly double UndockingDuration;
        public readonly double BasePatience;
        public readonly double PatienceVariation;
        public readonly double PostServicePatience;
        public readonly int MaxProductTypes;
        public readonly int TemporaryMaxOrders;
        public readonly int TraderOxygenStock;

        /// <summary>Longest the tutorial or a temporary session lasts, s (G51, G82).</summary>
        public readonly double TemporaryDuration;

        /// <summary>Index of the one berth of a broken port (G80).</summary>
        public readonly int TemporaryDock;

        /// <summary>Seconds a ship shows its mended hull before it leaves (G34b).</summary>
        public readonly double RepairedStay;
        public readonly double TutorialPayBubble;
        public readonly double TutorialPictureBubble;
        public readonly int CounterCapacity;
        public readonly int DockCount;
        public readonly double MaxTipRatio;
        public readonly int ServiceReward;
        public readonly double PreServiceChance;
        public readonly double PostServiceChance;
        public readonly double ResetChance;
        public readonly double ResetDuration;
        public readonly double WasteCapacity;
        public readonly double DisposalDuration;
        public readonly double MaxHeat;
        public readonly double HeatGain;
        public readonly double PassiveCooling;
        public readonly double ManualCooling;
        public readonly double HeatWarning;
        public readonly double OverheatThreshold;
        public readonly double ResumeHeat;
        public readonly int OrderSuccessRp;
        public readonly int FastDeliveryRp;
        public readonly int ServiceSuccessRp;
        public readonly int OrderFailureRp;
        public readonly int ServiceFailureRp;
        public readonly int MinRp;

        public readonly float InteractRange;
        public readonly double HeatSlowFactor;
        public readonly int WastePerProduct;
        public readonly double WasteRemovedPerCycle;
        public readonly double FastDeliveryRatio;
        public readonly double TutorialStay;
        public readonly double FirstShipRatio;
        public readonly string TutorialShip;
        public readonly string TutorialProduct;
        public readonly int VipRewardRp;
        public readonly int VipElonkoTally;
        public readonly int VipTrumboTally;
        public readonly int VipVisitGap;
        public readonly double VipVisitStartRatio;
        public readonly double VipVisitRangeRatio;
        public readonly double VipVisitLeadSeconds;
        public readonly double VipElonkoVisitSeconds;
        public readonly double VipTrumboVisitSeconds;

        /// <summary>Reputation needed for port rank 1, 2, 3…</summary>
        public readonly IReadOnlyList<int> RankThresholds;

        private readonly IContentDatabase _content;

        public TradeBalance(IContentDatabase content)
        {
            _content = content;
            SessionDuration = Number("TradeSession", "SessionDuration");
            ArrivalWindowEnd = Number("TradeSession", "ArrivalWindowEnd");
            LateOrderCutoff = Number("TradeSession", "LateOrderAcceptanceCutoff");
            BaseCustomers = Number("DemandProfile", "BasePotentialCustomers", FirstRank);
            DemandVariation = Number("DemandProfile", "DemandVariation", FirstRank);
            DemandMinimum = Whole("DemandProfile", "DemandMinimum", FirstRank);
            CoopDemandMultiplier = Number("TradeCoopProfile", "CustomerDemandMultiplier", TwoPlayers);
            QueueCapacity = Whole("DemandProfile", "OuterQueueCapacity", FirstRank);
            QueueTimeout = Number("DemandProfile", "OutsideQueueTimeout", FirstRank);
            DockingDuration = Number("Ship", "DockingDuration");
            UndockingDuration = Number("Ship", "UndockingDuration");
            BasePatience = Number("PatienceProfile", "BaseOrderPatience");
            PatienceVariation = Number("PatienceProfile", "OrderPatienceVariation");
            PostServicePatience = Number("PatienceProfile", "PostServicePatience");
            MaxProductTypes = Whole("Menu", "MaxProductTypes");
            TemporaryMaxOrders = Whole("TempPort", "MaxOrders");
            TraderOxygenStock = Whole("TempPort", "OxygenStock");
            TemporaryDuration = Number("TempPort", "SessionDuration");
            TemporaryDock = Whole("TempPort", "DockNumber") - 1;
            RepairedStay = Number("TempPort", "RepairedShipStay");
            TutorialPayBubble = Number("TempPort", "TutorialPayBubble");
            TutorialPictureBubble = Number("TempPort", "TutorialPictureBubble");
            CounterCapacity = Whole("Fabricator", "OutputCapacity");
            DockCount = Whole("PortLayout", "DockCount");
            MaxTipRatio = Number("RewardProfile", "MaxTipRatio");
            ServiceReward = Whole("RewardProfile", "ServiceBaseReward");
            PreServiceChance = Number("ServiceProfile", "PreDeliveryRequestChance");
            PostServiceChance = Number("ServiceProfile", "PostDeliveryRequestChance");
            ResetChance = Number("DockReset", "DefaultResetChance");
            ResetDuration = Number("DockReset", "ResetInteractionDuration");
            WasteCapacity = Number("Waste", "WasteCapacity");
            DisposalDuration = Number("Waste", "DisposalDuration");
            MaxHeat = Number("Cooling", "MaxHeat");
            HeatGain = Number("Cooling", "DefaultHeatGainPerActiveSecond");
            PassiveCooling = Number("Cooling", "PassiveCoolingRate");
            ManualCooling = Number("Cooling", "ManualCoolingRate");
            HeatWarning = Number("Cooling", "HeatWarningThreshold");
            OverheatThreshold = Number("Cooling", "OverheatThreshold");
            ResumeHeat = Number("Cooling", "ResumeHeatThreshold");
            OrderSuccessRp = Whole("Reputation", "OrderSuccessRP");
            FastDeliveryRp = Whole("Reputation", "FastDeliveryBonusRP");
            ServiceSuccessRp = Whole("Reputation", "ServiceSuccessRP");
            OrderFailureRp = Whole("Reputation", "OrderFailureRP");
            ServiceFailureRp = Whole("Reputation", "ServiceFailureRP");
            MinRp = Whole("Reputation", "MinRP");

            InteractRange = Rule("StationInteractRange").Float("Value");
            HeatSlowFactor = RuleNumber("HeatSlowFactor");
            WastePerProduct = Rule("WastePerProduct").Int("Value");
            WasteRemovedPerCycle = RuleNumber("WasteRemovedPerCycle");
            FastDeliveryRatio = RuleNumber("FastDeliveryPatienceRatio");
            TutorialStay = RuleNumber("TutorialStaySeconds");
            FirstShipRatio = RuleNumber("FirstShipArrivalRatio");
            TutorialShip = Rule("TutorialShipID").Text("Value");
            TutorialProduct = Rule("TutorialProductID").Text("Value");
            VipRewardRp = Rule("VipRewardRP").Int("Value");
            VipElonkoTally = Rule("VipElonkoTally").Int("Value");
            VipTrumboTally = Rule("VipTrumboTally").Int("Value");
            VipVisitGap = Rule("VipVisitGap").Int("Value");
            VipVisitStartRatio = RuleNumber("VipVisitStartRatio");
            VipVisitRangeRatio = RuleNumber("VipVisitRangeRatio");
            VipVisitLeadSeconds = RuleNumber("VipVisitLeadSeconds");
            VipElonkoVisitSeconds = RuleNumber("VipElonkoVisitSeconds");
            VipTrumboVisitSeconds = RuleNumber("VipTrumboVisitSeconds");

            var ranks = Rule("PortRankRP").List("Value");
            var thresholds = new int[ranks.Count];
            for (var i = 0; i < thresholds.Length; i++)
            {
                thresholds[i] = int.Parse(ranks[i], CultureInfo.InvariantCulture);
            }
            RankThresholds = thresholds;
        }

        internal double BaseCustomersAtRank(int rank)
        {
            // Chapter 1 currently supplies only the rank-one demand row.
            return rank > 1 && _content.TryNumber("DemandProfile", "c1_rank" + rank.ToString(CultureInfo.InvariantCulture),
                "BasePotentialCustomers", out var customers) ? Math.Round((double)customers, 6) : BaseCustomers;
        }

        public int RankFor(int reputation)
        {
            var rank = 1;
            for (var i = 0; i < RankThresholds.Count; i++)
            {
                if (reputation >= RankThresholds[i])
                {
                    rank = i + 1;
                }
            }
            return rank;
        }

        // Tables hold decimals such as 1.36; rounding the float keeps the double equal to the written value.
        private double Number(string table, string field, string row = Chapter)
        {
            return Math.Round((double)_content.Number(table, row, field), 6);
        }

        private int Whole(string table, string field, string row = Chapter)
        {
            return (int)Math.Round(_content.Number(table, row, field));
        }

        private double RuleNumber(string id)
        {
            return Math.Round((double)Rule(id).Float("Value"), 6);
        }

        private ITableRow Rule(string id)
        {
            var rows = _content.Rows(Rules);
            for (var i = 0; i < rows.Count; i++)
            {
                if (rows[i].Id == id)
                {
                    return rows[i];
                }
            }
            throw new InvalidOperationException($"{Rules}.csv has no row '{id}'.");
        }
    }
}

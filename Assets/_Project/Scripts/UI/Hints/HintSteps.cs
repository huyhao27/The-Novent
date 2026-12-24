using System.Collections.Generic;

namespace Novent.UI.Hints
{
    /// <summary>The new player's hints, most important first. Texts are "ui.hint.&lt;id&gt;".</summary>
    public static class HintSteps
    {
        private const float ReadSeconds = 8f;
        private const float FirstRingRadius = 1.6f;
        private const float SecondRingRadius = 1.8f;
        private const float StoppedSpeed = 0.6f;
        private const float QuietStartSeconds = 15f;
        private const float HalfOxygen = 0.5f;
        private const float LowOxygen = 0.25f;

        public static readonly IReadOnlyList<HintStep> All = new List<HintStep>
        {
            new("oxygen-low", facts => Flying(facts) && facts.OxygenRatio <= LowOxygen)
                { Seconds = ReadSeconds, IsUrgent = true, IsPerTrip = true },
            new("dodge", facts => Flying(facts) && facts.IsAttackComing)
                { IsUrgent = true, Learned = facts => facts.Dodged > 0 },
            new("beam-slip", facts => Flying(facts) && facts.IsBeamSlipping)
                { Learned = facts => facts.Saved > 0 || facts.Escaped > 0 },
            new("beam-hold", facts => Flying(facts) && facts.IsBeamHolding)
                { Learned = facts => facts.Caught > 0 || facts.Killed > 0 },
            new("move", facts => Outside(facts) && facts.TripIndex == 1 && facts.FirstRing.HasValue)
            {
                Seconds = 60f,
                Target = facts => facts.FirstRing,
                Learned = facts => Outside(facts) && facts.IsWithin(facts.FirstRing, FirstRingRadius)
            },
            new("brake", facts => Outside(facts) && facts.TripIndex == 1 && facts.SecondRing.HasValue)
            {
                Seconds = 20f,
                After = "move",
                Target = facts => facts.SecondRing,
                Learned = facts => Outside(facts) && facts.IsWithin(facts.SecondRing, SecondRingRadius) && facts.Speed < StoppedSpeed
            },
            new("drill", facts => Flying(facts) && facts.HasDrill && facts.NearNode.HasValue)
            {
                Target = facts => facts.NearNode,
                TextId = facts => facts.IsHoldingDrill ? "drill" : "drill-slot",
                Learned = facts => facts.Mined > 0
            },
            new("container", facts => Flying(facts) && facts.NearContainer.HasValue)
                { Target = facts => facts.NearContainer, Learned = facts => facts.Opened > 0 },
            new("pick", facts => Flying(facts) && facts.NearLoose.HasValue)
                { Target = facts => facts.NearLoose, Learned = facts => facts.Picked > 0 },
            new("bag", facts => Flying(facts) && facts.Picked >= 3)
                { Seconds = ReadSeconds, Learned = facts => facts.Place == HintPlace.Cargo },
            new("tether", facts => Flying(facts) && facts.NearCreature.HasValue)
                { Target = facts => facts.NearCreature, Learned = facts => facts.Held > 0 },
            new("oxygen-half", facts => Flying(facts) && facts.OxygenRatio <= HalfOxygen) { Seconds = ReadSeconds },
            new("return", facts => Outside(facts) && facts.Home.HasValue && (CanRepair(facts) || facts.OxygenRatio <= HalfOxygen))
                { Target = facts => facts.Home, Learned = facts => facts.Returned > 0 },
            new("dash-cost", facts => Flying(facts) && facts.Dashed > 0) { Seconds = ReadSeconds },
            new("rim", facts => Flying(facts) && facts.IsPushedByRim) { Seconds = ReadSeconds },
            new("nook", facts => Outside(facts) && facts.NearNook.HasValue)
                { Seconds = ReadSeconds, Target = facts => facts.NearNook },
            new("recall", facts => Flying(facts) && facts.NearBeacon.HasValue)
                { Target = facts => facts.NearBeacon, Learned = facts => facts.IsRecalling },
            new("oxygen", facts => Flying(facts) && facts.TripSeconds > QuietStartSeconds)
                { Seconds = ReadSeconds, Learned = facts => facts.Picked > 0 },
            new("objective", Flying) { Seconds = ReadSeconds, After = "brake" },
            new("map", facts => Flying(facts) && facts.IsMooringFixed)
                { Seconds = ReadSeconds, Learned = facts => facts.Place == HintPlace.WorldMap },
            new("repair", facts => facts.Place is HintPlace.Station or HintPlace.Repair && CanRepair(facts))
                { Learned = facts => facts.IsMooringFixed },
            new("airlock", facts => facts.Place is HintPlace.Station or HintPlace.Airlock && facts.TripIndex == 0 && !CanRepair(facts))
                { Learned = facts => facts.TripIndex > 0 },
            new("trade-menu", facts => facts.Place == HintPlace.TradeMenu)
                { Learned = facts => facts.Place == HintPlace.Port },
            new("patience", facts => facts.Place == HintPlace.Port && facts.IsShipWaiting) { Seconds = ReadSeconds },
            new("trade-report", facts => facts.Place == HintPlace.TradeReport) { Seconds = ReadSeconds }
        };

        private static bool Flying(HintFacts facts)
        {
            return facts.Place == HintPlace.Flying;
        }

        private static bool Outside(HintFacts facts)
        {
            return Flying(facts) && facts.IsInBelt;
        }

        private static bool CanRepair(HintFacts facts)
        {
            return !facts.IsMooringFixed && facts.CanFixMooring;
        }
    }
}

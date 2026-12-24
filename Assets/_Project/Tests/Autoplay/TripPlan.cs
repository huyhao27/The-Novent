using System;

namespace Novent.Tests.Gameplay.Autoplay
{
    /// <summary>What the crew agreed on before leaving.</summary>
    [Flags]
    internal enum TripPlan
    {
        Gather = 0,
        Hunt = 1,
        RescueIngrid = 2,
        RescueLinh = 4,
        LootCinder = 8,
        FightBoss = 16,
        Cinder = RescueIngrid | RescueLinh | LootCinder | FightBoss
    }
}

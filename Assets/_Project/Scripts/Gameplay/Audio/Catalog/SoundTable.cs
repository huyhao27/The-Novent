using System.Collections.Generic;

namespace Novent.Gameplay.Audio
{
    /// <summary>
    /// The mix as designed: group, volume and priority of every effect. The catalog starts from these numbers
    /// and is where they are tuned.
    /// </summary>
    public static class SoundTable
    {
        public const int VoicePriority = 11;

        private static readonly SoundDef[] s_all =
        {
            new(SoundIds.ThrustLoop, SoundGroup.Effects, 0.5f, 9),
            new(SoundIds.Brake, SoundGroup.Effects, 0.5f, 3),
            new(SoundIds.Dash, SoundGroup.Effects, 0.7f, 5),
            new(SoundIds.OxyBeep, SoundGroup.Warnings, 0.8f, 10, true),
            new(SoundIds.Step, SoundGroup.Effects, 0.25f, 1),
            new(SoundIds.PlayerHit, SoundGroup.Effects, 1f, 8),
            new(SoundIds.MineDrill, SoundGroup.Effects, 0.6f, 3),
            new(SoundIds.MineBreak, SoundGroup.Effects, 0.9f, 6),
            new(SoundIds.Pickup, SoundGroup.Effects, 0.55f, 4),
            new(SoundIds.TetherFire, SoundGroup.Effects, 0.75f, 5),
            new(SoundIds.TetherHoldLoop, SoundGroup.Effects, 0.7f, 9),
            new(SoundIds.CaptureSuccess, SoundGroup.Effects, 0.9f, 8, true),
            new(SoundIds.StasisFire, SoundGroup.Effects, 0.8f, 5),
            new(SoundIds.RifleFire, SoundGroup.Effects, 1f, 6),
            new(SoundIds.ShipDock, SoundGroup.Effects, 0.7f, 7, true),
            new(SoundIds.UiClick, SoundGroup.Effects, 0.8f, 4),
            new(SoundIds.AmbienceStationHum, SoundGroup.Effects, 0.9f, 9),
            new(SoundIds.AmbienceHelmetBreath, SoundGroup.Effects, 0.7f, 9),
            new(SoundIds.AmbienceVoidOuter, SoundGroup.Effects, 0.9f, 9),
            new(SoundIds.AirlockCycle, SoundGroup.Effects, 0.8f, 7),
            new(SoundIds.AirlockBreath, SoundGroup.Effects, 0.7f, 6),
            new(SoundIds.DoorUnlock, SoundGroup.Effects, 0.9f, 7),
            new(SoundIds.SessionStart, SoundGroup.Effects, 0.7f, 6),
            new(SoundIds.FabricatorLoop, SoundGroup.Effects, 0.45f, 8),
            new(SoundIds.ProductReady, SoundGroup.Effects, 0.7f, 6),
            new(SoundIds.HeatWarning, SoundGroup.Warnings, 0.6f, 9),
            new(SoundIds.MachineStop, SoundGroup.Warnings, 0.85f, 8),
            new(SoundIds.CoolingVent, SoundGroup.Effects, 0.65f, 8),
            new(SoundIds.RepairConfirm, SoundGroup.Effects, 0.8f, 7),
            new(SoundIds.RoomOnline, SoundGroup.Effects, 0.8f, 7),
            new(SoundIds.MineThermal, SoundGroup.Effects, 0.6f, 3),
            new(SoundIds.MineSalvage, SoundGroup.Effects, 0.6f, 3),
            new(SoundIds.EnemyAlert, SoundGroup.Effects, 0.7f, 6),
            new(SoundIds.EnemyTelegraph, SoundGroup.Warnings, 0.9f, 10, true),
            new(SoundIds.EnemyHit, SoundGroup.Effects, 0.6f, 4),
            new(SoundIds.AnchorCrack, SoundGroup.Effects, 0.75f, 6),
            new(SoundIds.AnchorBreak, SoundGroup.Effects, 1f, 8),
            new(SoundIds.BossArmorClank, SoundGroup.Effects, 0.6f, 4),
            new(SoundIds.BossPhase, SoundGroup.Effects, 1f, 9),
            new(SoundIds.CoreExposeLoop, SoundGroup.Effects, 0.8f, 9),
            new(SoundIds.CoreDischarge, SoundGroup.Warnings, 0.9f, 10, true),
            new(SoundIds.CoreBreak, SoundGroup.Effects, 1f, 9),
            new(SoundIds.DeliveryAccepted, SoundGroup.Effects, 0.8f, 7, true),
            new(SoundIds.ShipLeft, SoundGroup.Effects, 0.65f, 6, true),
            new(SoundIds.UiPanelOpen, SoundGroup.Effects, 0.8f, 4, true),
            new(SoundIds.UiPanelClose, SoundGroup.Effects, 0.8f, 4, true),
            new(SoundIds.UiDialogAdvance, SoundGroup.Effects, 0.6f, 2),
            new(SoundIds.UiTutorialPop, SoundGroup.Effects, 0.8f, 4, true),
            new(SoundIds.UiPurchaseDone, SoundGroup.Effects, 0.8f, 5, true),
            new(SoundIds.UiNotEnoughTally, SoundGroup.Effects, 0.8f, 4, true),
            new(SoundIds.EnemyDefeated, SoundGroup.Effects, 0.8f, 6),
            new(SoundIds.TetherWeakHit, SoundGroup.Effects, 0.7f, 5),
            new(SoundIds.TetherSlip, SoundGroup.Effects, 0.7f, 9),
            new(SoundIds.TetherBreak, SoundGroup.Effects, 0.8f, 7),
            new(SoundIds.Stun, SoundGroup.Effects, 0.8f, 6),
            new(SoundIds.ZoneCross, SoundGroup.Effects, 0.7f, 5, true),
            new(SoundIds.BagFull, SoundGroup.Warnings, 0.7f, 8, true),
            new(SoundIds.ExpeditionFail, SoundGroup.Effects, 0.9f, 9, true),
            new(SoundIds.ReturnStation, SoundGroup.Effects, 0.9f, 9, true),
            new(SoundIds.PodLock, SoundGroup.Effects, 0.9f, 7),
            new(SoundIds.CraftDone, SoundGroup.Effects, 0.8f, 6, true),
            new(SoundIds.TallyCoin, SoundGroup.Effects, 0.7f, 5, true),
            new(SoundIds.ShipServed, SoundGroup.Effects, 0.8f, 7, true),
            new(SoundIds.DayEnd, SoundGroup.Effects, 0.8f, 7, true)
        };

        public static IReadOnlyList<SoundDef> All => s_all;
    }
}

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>The Event column of VfxProfile.csv, as far as a trip plays it.</summary>
    public static class VfxEvents
    {
        public const string Shot = "gear:shot";
        public const string Empty = "gear:empty";
        public const string Immune = "gear:immune";
        public const string BeamHold = "beam:hold";
        public const string BeamCaptured = "beam:captured";
        public const string BeamEscaped = "beam:escaped";
        public const string HandCaptured = "hand:captured";
        public const string StasisHold = "stasis:hold";
        public const string StasisEnd = "stasis:end";
        public const string MineStart = "mine:start";
        public const string MineHold = "mine:hold";
        public const string MineHit = "mine:hit";

        public const string Jet = "player:jet";
        public const string Thrust = "player:thrust";
        public const string Dash = "player:dash";
        public const string DashGhost = "dash:ghost";
        public const string PlayerHit = "player:hit";
        public const string Leak = "player:leak";
        public const string Pickup = "item:pickup";
        public const string Drop = "item:drop";
        public const string OxygenHold = "oxy:hold";
        public const string OxygenGain = "oxy:gain";
        public const string OxygenFog = "oxy:fog";
        public const string OxygenBreath = "oxy:breath";
        public const string OxygenVent = "oxy:vent";

        public const string AttackMark = "creature:mark";
        public const string AttackTelegraph = "creature:telegraph";
        public const string AttackStrike = "creature:strike";
        public const string AttackActive = "creature:active";
        public const string AttackSlash = "creature:slash";
        public const string AttackDischarge = "creature:discharge";
        public const string AttackRecover = "creature:recover";
        public const string Wound = "creature:wound";
        public const string Bleed = "creature:bleed";
        public const string CreatureDied = "creature:died";
        public const string CreatureBump = "creature:bump";
        public const string CreatureStruck = "creature:struck";

        public const string BossHurt = "boss:hurt";
        public const string BossDeflect = "boss:deflect";
        public const string BossCrack = "boss:crack";
        public const string BossBreak = "boss:break";
        public const string BossRecoil = "boss:recoil";
        public const string BossRegrow = "boss:regrow";
        public const string BossRoar = "boss:roar";
        public const string BossPhase = "boss:phase";
        public const string BossOpen = "boss:open";
        public const string BossExposed = "boss:exposed";
        public const string BossBeat = "boss:beat";
        public const string BossClose = "boss:close";
        public const string BossDeath = "boss:death";

        public const string NodeGlint = "node:glint";
        public const string BeaconPing = "beacon:ping";
        public const string BeaconFound = "beacon:found";
        public const string RecallHold = "recall:hold";
        public const string RecallCancel = "recall:cancel";
        public const string AirlockVent = "airlock:vent";
        public const string SocketHold = "socket:hold";
        public const string DoorOpen = "door:open";
        public const string LightSpark = "light:spark";
    }
}

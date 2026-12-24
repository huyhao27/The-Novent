using Novent.Gameplay.Shared.Common;

namespace Novent.Gameplay.Gear
{
    /// <summary>Reasons this module gives, by key (Content/Text/gear.csv). Fixed ones are made once, so checking them each step is free.</summary>
    public static class GearText
    {
        public const string TetherLevelKey = "gear.tether-level";
        public const string NeedToolKey = "gear.need-tool";
        public const string NeedToolTierKey = "gear.need-tool-tier";

        public static readonly Verdict NotCapturable = Verdict.No("gear.not-capturable");
        public static readonly Verdict NotWeakEnough = Verdict.No("gear.not-weak");
        public static readonly Verdict HeldByOther = Verdict.No("gear.held-by-other");
        public static readonly Verdict Shielded = Verdict.No("gear.shielded");
        public static readonly Verdict StasisImmune = Verdict.No("gear.stasis-immune");
        public static readonly Verdict NoEffect = Verdict.No("gear.no-effect");
        public static readonly Verdict NoAmmo = Verdict.No("gear.no-ammo");
        public static readonly Verdict CargoFull = Verdict.No("gear.cargo-full");
        public static readonly Verdict BottleLimit = Verdict.No("gear.bottle-limit");

        private const string ToolNamePrefix = "tool.";

        public static Verdict NeedTetherLevel(int level)
        {
            return Verdict.No(TetherLevelKey, level);
        }

        public static Verdict NeedTool(string toolId, int tier)
        {
            var name = new TextRef(ToolNamePrefix + toolId);
            return tier > 1 ? Verdict.No(NeedToolTierKey, name, tier) : Verdict.No(NeedToolKey, name);
        }
    }
}

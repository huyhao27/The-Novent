using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Creatures;

namespace Novent.Gameplay.Gear.Tools
{
    /// <summary>Whether a creature can be taken alive now. No luck involved (combat-driftlife.md 2.3).</summary>
    public static class CaptureRules
    {
        private const float Tolerance = 1e-5f;

        /// <summary>Checked in the design order: species, Tether level, HP share, then power against resistance.</summary>
        public static Verdict CheckTether(CaptureDef capture, WeaponLevelDef tether, float hpRatio, float resistanceScale)
        {
            if (capture == null)
            {
                return GearText.NotCapturable;
            }
            if (tether.CaptureTier < capture.MinTier)
            {
                return GearText.NeedTetherLevel(capture.MinTier);
            }
            if (hpRatio > capture.MaxHpRatio + Tolerance)
            {
                return GearText.NotWeakEnough;
            }
            var resistance = ResistanceAt(capture, hpRatio) * resistanceScale;
            return tether.CapturePower + Tolerance >= resistance ? Verdict.Ok : GearText.NotWeakEnough;
        }

        /// <summary>Falls in a straight line from the full value at full HP to its share at 0 HP.</summary>
        public static float ResistanceAt(CaptureDef capture, float hpRatio)
        {
            return capture.Resistance * (capture.ResistanceAtZeroHp + (1f - capture.ResistanceAtZeroHp) * hpRatio);
        }

        /// <summary>Small species in stasis can be taken by hand; not any more once they start waking up.</summary>
        public static bool TryGetHandCapture(IContentDatabase content, ICreature creature, out CaptureDef capture)
        {
            capture = null;
            if (creature.Mood != CreatureMood.Stasis
                || creature.StasisRemaining <= 0f
                || !content.Creatures.TryGet(creature.SpeciesId, out var species)
                || species.Capture == null
                || species.Capture.HandSeconds <= 0f
                || species.Capture.HandRange <= 0f
                || species.Stasis == null
                || !species.Stasis.CanHandCapture)
            {
                return false;
            }
            capture = species.Capture;
            return true;
        }
    }
}

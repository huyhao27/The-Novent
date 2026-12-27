using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Visuals;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Which pictures of Scrapmaw show.</summary>
    public static class BossLook
    {
        private const float CrackedShare = 0.5f;

        /// <param name="phase">1 = held by its anchors, 2 = loose.</param>
        public static string BodyState(int phase, CreatureMood mood, bool isCoreOpen, bool isStunned, bool facesRight)
        {
            var isAttacking = mood == CreatureMood.Telegraphing || mood == CreatureMood.Attacking;
            if (phase <= 1)
            {
                return isAttacking ? "Phase1_Attack" : "Phase1";
            }
            if (isStunned)
            {
                return "Phase2_Stagger";
            }
            if (isCoreOpen)
            {
                return "Phase2_Open";
            }
            if (isAttacking)
            {
                return facesRight ? "Phase2_Attack" : "Phase2_Attack_Left";
            }
            // Only while it tears itself loose is a boss of phase 2 calm.
            return mood == CreatureMood.Calm ? "Transition" : "Phase2";
        }

        /// <summary>The energy core of the room, by the blast it is winding up.</summary>
        public static string RoomCoreState(AttackView? blast)
        {
            return blast is { } running ? running.IsActive ? "fire" : "charge" : VisualStates.Default;
        }

        public static string AnchorState(float hp, float maxHp)
        {
            return hp <= 0f ? VisualStates.Broken
                : hp <= maxHp * CrackedShare ? VisualStates.Cracked
                : VisualStates.Default;
        }
    }
}

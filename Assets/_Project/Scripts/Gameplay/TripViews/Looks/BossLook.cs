using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Visuals;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Which pictures of Scrapmaw show.</summary>
    public static class BossLook
    {
        private const float CrackedShare = 0.5f;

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

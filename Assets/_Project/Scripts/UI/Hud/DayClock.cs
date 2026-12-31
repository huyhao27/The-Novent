using Novent.Gameplay.Shared.DayCycle;

namespace Novent.UI.Hud
{
    public static class DayClock
    {
        public const float SweepSeconds = 0.6f;
        public const float BannerSeconds = 1.2f;

        public static bool IsVisible(bool isFlying, bool isTrading, bool isExpeditionScene)
        {
            return !isFlying && !isTrading && !isExpeditionScene;
        }

        public static int ActiveSlice(DayPhase phase)
        {
            return phase switch
            {
                DayPhase.Morning => 0,
                DayPhase.Afternoon => 1,
                _ => 2
            };
        }

        public static int TripsLeft(DayPhase phase)
        {
            return 2 - ActiveSlice(phase);
        }

        public static float NeedleAngle(DayPhase phase)
        {
            // UI rotation is counterclockwise in Unity, clockwise in web 164.
            return 60f - 120f * ActiveSlice(phase);
        }

        public static bool Advances(int previousDay, DayPhase previous, int day, DayPhase phase)
        {
            return previousDay == day && ActiveSlice(phase) > ActiveSlice(previous);
        }
    }
}

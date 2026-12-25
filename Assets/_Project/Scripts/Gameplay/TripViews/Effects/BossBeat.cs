namespace Novent.Gameplay.TripViews
{
    /// <summary>The heartbeat of the open core tells how long it stays open.</summary>
    public static class BossBeat
    {
        private const float HurrySeconds = 2f;

        /// <summary>Beats still to come: one a second, in the last two seconds quickening to three.</summary>
        public static float Left(float seconds)
        {
            return seconds >= HurrySeconds ? HurrySeconds + seconds : 3f * seconds - seconds * seconds / 2f;
        }
    }
}

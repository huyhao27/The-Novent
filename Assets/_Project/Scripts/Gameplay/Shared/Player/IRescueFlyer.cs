namespace Novent.Gameplay.Shared.Player
{
    /// <summary>The tank and effects that the host uses to settle co-op oxygen.</summary>
    public interface IRescueFlyer
    {
        double TankOxygen { get; set; }
        bool IsOxygenInfinite { get; }

        /// <summary>Seconds since the host last heard this player. The network takes far longer to report a lost one.</summary>
        float SilentSeconds => 0f;

        void ApplyRescueTimers(float suffocationSeconds, float protectionSeconds);
        void ApplyCrewOxygen(in CrewOxygen snapshot);
    }
}

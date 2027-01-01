namespace Novent.Gameplay.Shared.Player
{
    /// <summary>The tank and effects that the host uses to settle co-op oxygen.</summary>
    public interface IRescueFlyer
    {
        double TankOxygen { get; set; }
        bool IsOxygenInfinite { get; }
        void ApplyRescueTimers(float suffocationSeconds, float protectionSeconds);
        void ApplyCrewOxygen(in CrewOxygen snapshot);
    }
}

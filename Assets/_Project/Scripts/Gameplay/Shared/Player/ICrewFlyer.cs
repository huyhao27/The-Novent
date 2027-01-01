namespace Novent.Gameplay.Shared.Player
{
    /// <summary>What a trip with a crew asks of this machine's own flyer.</summary>
    public interface ICrewFlyer
    {
        /// <summary>Home ahead of the others: safe, still and out of Oxy's reach until the trip ends.</summary>
        void Board();

        /// <summary>Back after a lost connection: the tank is no fuller than when it dropped.</summary>
        void ResumeOxygen(float oxygen);
    }
}

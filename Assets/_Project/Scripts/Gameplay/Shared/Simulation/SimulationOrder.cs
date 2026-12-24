namespace Novent.Gameplay.Shared.Simulation
{
    /// <summary>
    /// Order inside one step. Creatures and hazards move and report hits before the player steps, so the
    /// player applies this step's hits in the same step.
    /// </summary>
    public static class SimulationOrder
    {
        public const int Input = 0;
        public const int Map = 100;
        public const int Hazards = 200;
        public const int Gear = 300;
        public const int Creatures = 400;
        public const int Player = 500;
        public const int Interaction = 600;
        public const int Expedition = 700;
        public const int Trade = 800;
    }
}

namespace Novent.Gameplay.Map.Data
{
    internal sealed class CinderBeacon
    {
        public string Id;
        public MapPoint Position;

        /// <summary>Door that lights it when it opens; null = always lit.</summary>
        public string DoorId;
    }
}

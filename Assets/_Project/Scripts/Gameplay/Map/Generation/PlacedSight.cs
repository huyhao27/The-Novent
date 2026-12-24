using Novent.Gameplay.Map.Data;

namespace Novent.Gameplay.Map.Generation
{
    internal sealed class PlacedSight
    {
        public PlacedSight(string id, SightData look, MapPoint position)
        {
            Id = id;
            Look = look;
            Position = position;
        }

        public string Id { get; }

        public SightData Look { get; }

        public MapPoint Position { get; }
    }
}

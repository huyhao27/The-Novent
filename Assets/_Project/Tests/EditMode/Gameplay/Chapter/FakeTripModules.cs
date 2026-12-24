using System.Collections.Generic;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Map;

namespace Novent.Tests.Gameplay.Chapter
{
    /// <summary>Stands for Map, Player and Gear: gives the trip a scene, flyers and Cargo, and logs the calls.</summary>
    public sealed class FakeTripModules : ITripParticipant
    {
        private readonly ChapterRig _rig;

        public FakeTripModules(ChapterRig rig)
        {
            _rig = rig;
        }

        public int Order => 100;
        public List<string> Log { get; } = new();
        public TripContext Trip { get; private set; }

        public void BeginTrip(TripContext trip)
        {
            Log.Add("begin");
            Trip = trip;
            _rig.Map.Current = _rig.Map.NewBelt();
            foreach (var player in _rig.Session.Players)
            {
                _rig.Flyers.Add(player);
                _rig.Gear.Add(player).Bottles = _rig.Equipment.BottlesOf(player);
            }
        }

        public void EnterScene(MapScene scene) => Log.Add("enter " + scene.Id);

        public void EndTrip()
        {
            Log.Add("end");
            _rig.Map.Current = null;
            _rig.Flyers.Clear();
            _rig.Gear.Clear();
        }
    }
}

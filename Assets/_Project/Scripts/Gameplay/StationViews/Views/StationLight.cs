using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Story;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>Lights the room the walker is in with its lamps of LightSource.csv.</summary>
    public sealed class StationLight
    {
        private readonly PlaceLighting _lighting;
        private readonly LightSettings _settings;
        private readonly StationPlan _plan;

        public StationLight(StationPlan plan, IContentDatabase content, LightSettings settings, VfxPlayer vfx)
        {
            _plan = plan;
            _settings = settings;
            _lighting = new PlaceLighting(settings, new SceneLightTable(content), vfx);
            foreach (var space in plan.Spaces)
            {
                if (space.Rim == null)
                {
                    continue;
                }
                var floor = new FloorOutline(space.Rim.Points);
                var look = new SpaceLook(space.Id);
                _lighting.SetFloor(look.BrokenId, floor);
                _lighting.SetFloor(look.RepairedId, floor);
            }
        }

        public void Draw(StationCanvas canvas, StationRoomViews rooms, in ViewWindow window, float time, float deltaTime,
            Vector2 walker, bool isWalkerHere, IStory story)
        {
            var current = rooms.Current;
            // The gray-box is darker than the paintings the table was made for.
            _lighting.RoomGain = rooms.IsPainted ? 1f : _settings.RoomGain;
            _lighting.Aim(rooms.Look);
            rooms.AddCasters(_lighting);
            if (isWalkerHere)
            {
                _lighting.AddCaster(ShadowCaster.Person(walker));
            }
            foreach (var resident in _plan.Residents)
            {
                if (resident.RoomId == current && story.HasReached(resident.MilestoneId))
                {
                    _lighting.AddCaster(ShadowCaster.Person(resident.Position));
                }
            }
            _lighting.Draw(window, time, deltaTime, false, canvas.Comfort, canvas.Floor, canvas.LightSheet, canvas.Glow);

            if (isWalkerHere && canvas.Comfort.HasLights &&
                _lighting.TryFindMainLight(walker, out var toLamp, out var color, out var strength))
            {
                RimLight.Set(toLamp, color, strength);
            }
            else
            {
                RimLight.Clear();
            }
        }
    }
}

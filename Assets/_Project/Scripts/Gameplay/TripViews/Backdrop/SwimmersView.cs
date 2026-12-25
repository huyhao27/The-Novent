using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Schools of animals far below, dim enough that nobody takes them for real ones.</summary>
    public sealed class SwimmersView : TripView
    {
        private const int Layers = 2;
        private const float SchoolReach = 3f;

        private static readonly string s_calm = VisualStates.OfMood(CreatureMood.Calm);

        private readonly LiveViews<Vector4, ISpriteView> _animals;

        public SwimmersView(TripViewKit kit)
            : base(kit)
        {
            _animals = new LiveViews<Vector4, ISpriteView>(_ => kit.Scenery.Rent(), kit.Scenery.Return);
        }

        public override void Refresh(in TripFrame frame)
        {
            _animals.Begin();
            // They would hang still in the water, so they stay away while motion is reduced.
            if (Scene.Id == SceneIds.Belt && !Kit.Comfort.IsMotionReduced)
            {
                for (var layer = 0; layer < Layers; layer++)
                {
                    DrawLayer(layer, frame);
                }
            }

            _animals.End();
        }

        protected override void OnLeave()
        {
            _animals.Clear();
        }

        private void DrawLayer(int layer, in TripFrame frame)
        {
            var settings = Kit.Settings.Ambient;
            var parallax = Kit.Layers.Of(layer == 0 ? "L2" : "L3").Parallax;
            var focus = frame.Window.Focus;
            var middle = ParallaxMath.LayerFocus(focus, parallax);
            var reach = Vector2.one * (frame.Window.Reach + settings.SchoolCell / 2f);
            var from = Vector2Int.FloorToInt((middle - reach) / settings.SchoolCell);
            var to = Vector2Int.FloorToInt((middle + reach) / settings.SchoolCell);
            for (var x = from.x; x <= to.x; x++)
            {
                for (var y = from.y; y <= to.y; y++)
                {
                    var school = SwimmerSchool.Of(layer, x, y, frame.Time, settings.SchoolCell, settings.SchoolSpeed);
                    var plane = ParallaxMath.ToPlane(school.Place, focus, parallax) + IsoView.PlaneRight * school.Travelled;
                    if (school.Clarity > 0f && frame.Window.Contains(plane, SchoolReach))
                    {
                        Draw(school, plane, new Vector3Int(x, y, layer), frame.Time);
                    }
                }
            }
        }

        private void Draw(in SwimmerSchool school, Vector2 plane, Vector3Int cell, float time)
        {
            var settings = Kit.Settings.Ambient;
            var backdrop = Kit.Settings.Backdrop;
            var isNear = cell.z == 0;
            var height = isNear ? settings.SchoolHeights.x : settings.SchoolHeights.y;
            var scale = (isNear ? settings.SchoolWidths.x : settings.SchoolWidths.y) / settings.SchoolArtWidth;
            var species = settings.SchoolSpecies[Mathf.Min((int)(school.SpeciesShare * settings.SchoolSpecies.Length), settings.SchoolSpecies.Length - 1)];
            var tint = Color.Lerp(Kit.Space.Mood.SkyBottom, backdrop.SilhouetteTint, school.Clarity);
            for (var i = 0; i < school.Count; i++)
            {
                var body = school.Body(i);
                var place = ParallaxMath.Behind(
                    plane + IsoView.PlaneRight * body.x, height + body.y / IsoView.Squash, backdrop.LayerPushBack + backdrop.LayerSpacing * cell.z);
                var pose = Kit.Floats.Pose(species, species, body, time + i);
                var view = _animals.Use(new Vector4(cell.x, cell.y, cell.z, i));
                view.SetFlip(school.IsRight == Kit.Settings.Motion.CreatureArtFacesLeft);
                view.Show(species, s_calm);
                view.SetScale(scale);
                view.SetTint(tint);
                view.SetPosition(place.ToPlane(), place.y + pose.Height * scale);
            }
        }
    }
}

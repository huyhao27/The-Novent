using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Sights below the play plane: wrecks with a lamp still burning, shadows of animals.</summary>
    public sealed class SightView : TripView
    {
        private const string LitWreck = "LitWreck";
        private const string Silhouette = "Silhouette";
        private const float LampRadius = 1.1f;
        private const float BulbRadius = 0.13f;
        private const float LampAlpha = 0.5f;
        private const float LampHeight = 0.5f;

        private static readonly string s_calm = VisualStates.OfMood(CreatureMood.Calm);

        private readonly MarkerSet _sights;

        public SightView(TripViewKit kit)
            : base(kit)
        {
            _sights = new MarkerSet(kit, kit.Scenery);
        }

        public override void Refresh(in TripFrame frame)
        {
            _sights.Resize(Scene.Marks.Count);
            for (var i = 0; i < Scene.Marks.Count; i++)
            {
                var mark = Scene.Marks[i];
                if (mark.Kind == LitWreck)
                {
                    DrawWreck(i, mark, frame);
                }
                else if (mark.Kind == Silhouette)
                {
                    DrawSilhouette(i, mark, frame);
                }
            }
        }

        protected override void OnLeave()
        {
            _sights.Clear();
        }

        private void DrawWreck(int index, MapMark mark, in TripFrame frame)
        {
            var settings = Kit.Settings.Backdrop;
            var state = ArtVariants.Pick(StableHash.Share(mark.Id), settings.WreckArtVariants);
            var marker = Marker.Of(settings.WreckArtId, state, default);
            marker.Scale = mark.Size.x / settings.WreckArtWidth;
            var plane = Place(ref marker, mark, frame);
            var isOn = Kit.Comfort.IsFlickerReduced || Kit.Comfort.IsMotionReduced || BlinkMath.IsWreckOn(frame.Time);
            if (_sights.Draw(index, marker, frame.Window) && isOn)
            {
                // In front of its wreck, which is pushed far back.
                var bulb = ParallaxMath.Behind(plane, mark.Height + LampHeight, settings.LayerPushBack / 2f);
                var lamp = Kit.Settings.Colors.Lamp;
                if (Kit.Comfort.HasLights)
                {
                    lamp.a = LampAlpha;
                    Kit.Shapes.AddGlow(bulb, LampRadius, lamp);
                }

                lamp.a = 1f;
                Kit.Shapes.AddSoftEllipse(bulb, Vector2.one * BulbRadius, 0f, lamp);
            }
        }

        private void DrawSilhouette(int index, MapMark mark, in TripFrame frame)
        {
            var settings = Kit.Settings.Backdrop;
            var marker = Marker.Of(settings.SilhouetteId, s_calm, default);
            marker.Scale = mark.Size.x / settings.SilhouetteArtWidth;
            marker.IsFlipped = StableHash.Share(mark.Id) < 0.5f;
            var sway = Kit.Comfort.IsMotionReduced
                ? 0f
                : Mathf.Sin(settings.SilhouetteSwayRate * frame.Time + mark.Position.x) * settings.SilhouetteSway;
            var plane = Place(ref marker, mark, frame, sway);
            var clarity = Mathf.InverseLerp(-settings.SilhouetteFade, settings.SilhouetteFade,
                NearestAnimal(plane) - settings.SilhouetteHideRange);
            if (clarity <= 0f)
            {
                _sights.Hide(index);
                return;
            }

            // Pictures are cut out, not blended, so a shadow fades into the colour of the space behind it.
            marker.Tint = Color.Lerp(Kit.Space.Mood.SkyBottom, settings.SilhouetteTint, clarity);
            _sights.Draw(index, marker, frame.Window);
        }

        private Vector2 Place(ref Marker marker, MapMark mark, in TripFrame frame, float sway = 0f)
        {
            var settings = Kit.Settings.Backdrop;
            var plane = IsoView.PlaneRight * sway + ParallaxMath.Anchored(mark.Position, frame.Window.Focus, settings.SightParallax);
            var place = ParallaxMath.Behind(plane, mark.Height, settings.LayerPushBack);
            marker.Position = place.ToPlane();
            marker.Height = place.y;
            return plane;
        }

        // A shadow right under a real animal reads as its own shadow or as a second one.
        private float NearestAnimal(Vector2 plane)
        {
            var nearest = float.PositiveInfinity;
            var creatures = Kit.Game.Creatures.Active;
            for (var i = 0; i < creatures.Count; i++)
            {
                nearest = Mathf.Min(nearest, (creatures[i].Position - plane).sqrMagnitude);
            }

            return Mathf.Sqrt(nearest);
        }
    }
}

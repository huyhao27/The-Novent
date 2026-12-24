using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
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
        private const float LampRadius = 1.2f;
        private const float LampAlpha = 0.5f;
        private const float LampHeight = 0.5f;

        private static readonly string s_calm = VisualStates.OfMood(CreatureMood.Calm);

        private readonly MarkerSet _sights;

        public SightView(TripViewKit kit)
            : base(kit)
        {
            _sights = new MarkerSet(kit);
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
            marker.Tint = Kit.BackdropTint(Color.white);
            var plane = Place(ref marker, mark, frame);
            if (_sights.Draw(index, marker, frame.Window))
            {
                var lamp = Kit.Settings.Colors.Lamp;
                lamp.a = LampAlpha;
                // In front of its wreck, which is pushed far back.
                Kit.Shapes.AddGlow(ParallaxMath.Behind(plane, mark.Height + LampHeight, settings.LayerPushBack / 2f), LampRadius, lamp);
            }
        }

        private void DrawSilhouette(int index, MapMark mark, in TripFrame frame)
        {
            var settings = Kit.Settings.Backdrop;
            var marker = Marker.Of(settings.SilhouetteId, s_calm, default);
            marker.Scale = mark.Size.x / settings.SilhouetteArtWidth;
            marker.Tint = Kit.BackdropTint(settings.SilhouetteTint);
            marker.IsFlipped = StableHash.Share(mark.Id) < 0.5f;
            var plane = Place(ref marker, mark, frame);
            if (HasAnimalNear(plane, settings.SilhouetteHideRange))
            {
                _sights.Hide(index);
                return;
            }
            _sights.Draw(index, marker, frame.Window);
        }

        private Vector2 Place(ref Marker marker, MapMark mark, in TripFrame frame)
        {
            var settings = Kit.Settings.Backdrop;
            var plane = ParallaxMath.Anchored(mark.Position, frame.Window.Focus, settings.SightParallax);
            var place = ParallaxMath.Behind(plane, mark.Height, settings.LayerPushBack);
            marker.Position = place.ToPlane();
            marker.Height = place.y;
            return plane;
        }

        // A shadow right under a real animal reads as its own shadow or as a second one.
        private bool HasAnimalNear(Vector2 plane, float range)
        {
            var creatures = Kit.Game.Creatures.Active;
            for (var i = 0; i < creatures.Count; i++)
            {
                if ((creatures[i].Position - plane).sqrMagnitude < range * range)
                {
                    return true;
                }
            }
            return false;
        }
    }
}

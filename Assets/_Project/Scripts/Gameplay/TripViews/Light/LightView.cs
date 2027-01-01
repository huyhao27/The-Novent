using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// Chooses which places light the picture of a trip and what throws a shadow in it. People, animals and
    /// things to take are drawn after the light and keep their brightness.
    /// </summary>
    public sealed class LightView : TripView
    {
        private const string Mooring = PaintedIds.Mooring;

        private readonly SceneLightDef _mooring;
        private readonly List<ShadowCaster> _furniture = new();

        public LightView(TripViewKit kit)
            : base(kit)
        {
            kit.Lights.TryGet(Mooring, out _mooring);
            kit.Lighting.DrawSilhouette = kit.ActorShadows.FromLamp;
            kit.Lighting.LayerParallax = layerId => kit.Layers.Of(layerId).Parallax;
            kit.Lighting.FollowLevel = (lamp, time, isSteady) =>
                BossLamps.Level(lamp, kit.Game.Creatures, kit.Lighting.Limit, time, isSteady);
        }

        public override void Refresh(in TripFrame frame)
        {
            var lighting = Kit.Lighting;
            if (Kit.Comfort.HasLights)
            {
                ChoosePlaces();
                AddCasters(frame);
                var me = Kit.Game.Flyers.Local;
                if (me != null)
                {
                    lighting.AddHeadlamp(Kit.LocalPosition, me.Facing);
                }
            }

            lighting.Draw(frame.Window, frame.Time, frame.DeltaTime, Kit.IsNight, Kit.Comfort, Kit.Haze, Kit.LightSheet, Kit.Glow);
            if (Kit.Comfort.HasLights && lighting.TryFindMainLight(Kit.LocalPosition, out var toLamp, out var color, out var strength))
            {
                RimLight.Set(toLamp, color, strength);
            }
            else
            {
                RimLight.Clear();
            }
        }

        public override void Dispose()
        {
            RimLight.Clear();
        }

        protected override void OnEnter()
        {
            Kit.Lighting.SunPool = _mooring;
            Kit.Lighting.SunPoolCenter = Kit.Space.Home;
            if (Scene.Id == SceneIds.Belt)
            {
                AddFurniture(PaintedIds.Mooring);
                return;
            }

            // Paintings are drawn for the light of the table; the gray rooms need it raised.
            Kit.Lighting.RoomGain = Kit.Paintings.Load(PaintedIds.CinderHull) != null ? 1f : Kit.Settings.Light.RoomGain;
            foreach (var zone in Scene.Zones)
            {
                AddFurniture(zone.Id);
                var corners = new Vector2[zone.Outline.Count];
                for (var i = 0; i < corners.Length; i++)
                {
                    corners[i] = zone.Outline[i];
                }

                Kit.Lighting.SetFloor(zone.Id, new FloorOutline(corners));
            }
        }

        protected override void OnLeave()
        {
            Kit.Lighting.Clear();
            _furniture.Clear();
        }

        private void AddFurniture(string placeId)
        {
            var place = Kit.Paintings.Load(placeId);
            if (place == null)
            {
                return;
            }

            foreach (var piece in place.Pieces)
            {
                if (piece.Layer == PaintedLayer.Standing && !piece.IsWall)
                {
                    _furniture.Add(ShadowCaster.Standing(piece.Foot, piece.Height));
                }
            }
        }

        private void ChoosePlaces()
        {
            var here = Kit.LocalPosition;
            if (Scene.Id == SceneIds.Belt)
            {
                var fade = Kit.Settings.Light.MooringFade;
                var atHome = _mooring == null
                    ? 0f
                    : 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(fade.x, fade.y, (here - Kit.Space.Home).magnitude));
                Kit.Lighting.Aim(_mooring, atHome);
                var inBelly = BellyLight.ShareAt(here, Kit.Pockets.Hollow, Kit.Pockets.KeelFloor);
                Kit.Lighting.Aim(Kit.Space.Zones.LightAt(here), (1f - atHome) * (1f - inBelly));
                Kit.Lighting.Aim(PaintedIds.Keel, inBelly);
                return;
            }

            for (var i = 0; i < Scene.Zones.Count; i++)
            {
                var id = Scene.Zones[i].Id;
                if (Kit.Lighting.TryGetFloor(id, out var floor) && floor.Contains(here))
                {
                    Kit.Lighting.Aim(id);
                    return;
                }
            }

            // Between two rooms, in a doorway: keep what is lit.
            if (Kit.Lighting.Places.Count > 0)
            {
                Kit.Lighting.Aim(Kit.Lighting.Places.Get(0, out _), 1f);
            }
        }

        private void AddCasters(in TripFrame frame)
        {
            const float BodyShare = 0.8f;
            const float HeightShare = 1.4f;
            foreach (var caster in _furniture)
            {
                Kit.Lighting.AddCaster(caster);
            }

            var flyers = Kit.Game.Flyers.All;
            for (var i = 0; i < flyers.Count; i++)
            {
                var caster = ShadowCaster.Person(Vector2.LerpUnclamped(flyers[i].PreviousPosition, flyers[i].Position, frame.Alpha));
                if (frame.Window.Contains(caster.Position, caster.Height + 4f))
                {
                    caster.SilhouetteKey = flyers[i];
                    Kit.Lighting.AddCaster(caster);
                }
            }

            var animals = Kit.Game.Creatures.Active;
            for (var i = 0; i < animals.Count; i++)
            {
                // Anchors of the boss are part of the room.
                if (!animals[i].Id.StartsWith(GameIds.Boss + ":", System.StringComparison.Ordinal))
                {
                    var caster = ShadowCaster.Round(
                        Vector2.LerpUnclamped(animals[i].PreviousPosition, animals[i].Position, frame.Alpha),
                        animals[i].HitRadius * BodyShare, animals[i].HitRadius * HeightShare);
                    if (frame.Window.Contains(caster.Position, caster.Height + 4f))
                    {
                        caster.SilhouetteKey = animals[i].Id;
                        Kit.Lighting.AddCaster(caster);
                    }
                }
            }

            for (var i = 0; i < Scene.Geometry.Solids.Count && Scene.Id != SceneIds.Belt; i++)
            {
                var solid = Scene.Geometry.Solids[i];
                if (solid.IsCircle)
                {
                    Kit.Lighting.AddCaster(ShadowCaster.Round(solid.Center, solid.Radius, solid.Height));
                }
            }
        }
    }
}

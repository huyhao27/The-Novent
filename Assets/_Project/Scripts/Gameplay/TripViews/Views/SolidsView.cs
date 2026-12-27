using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;
using UnityEngine.Rendering;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Everything one bumps into, plus the floors of the rooms. Built once per space and trip.</summary>
    public sealed class SolidsView : TripView
    {
        private const string Wall = "CinderWall";
        private const float FloorThickness = 0.2f;

        // Below the play plane, so floor pictures and ground shapes lie on top.
        private const float FloorTop = -0.02f;

        private static readonly int s_color = Shader.PropertyToID("_Color");
        private static readonly int s_hasHole = Shader.PropertyToID("_HasHole");

        private readonly Dictionary<MapScene, GameObject> _built = new();
        private GameObject _shown;

        public SolidsView(TripViewKit kit)
            : base(kit)
        {
        }

        public override void Refresh(in TripFrame frame)
        {
        }

        protected override void OnEnter()
        {
            if (!_built.TryGetValue(Scene, out _shown))
            {
                _built[Scene] = _shown = Build();
            }
            _shown.SetActive(true);
        }

        protected override void OnLeave()
        {
            _shown.SetActive(false);
        }

        private GameObject Build()
        {
            var isBelt = Scene.Id == SceneIds.Belt;
            var painting = Kit.Paintings.Load(isBelt ? PaintedIds.Mooring : PaintedIds.CinderHull);
            var solids = new List<MapSolid>(Scene.Geometry.Solids);
            solids.RemoveAll(solid => IsShownByScenery(solid) || (painting != null && IsPainted(solid, painting)));
            var root = Kit.Game.Factory.CreateSolids(solids, Kit.Root);
            if (!isBelt && painting == null)
            {
                BuildFloors(root.transform);
            }
            DarkenPictures(root);
            return root;
        }

        private static bool IsPainted(MapSolid solid, PaintedPlace painting)
        {
            return solid.Kind == Wall || System.Array.IndexOf(painting.Replaces, solid.Id) >= 0;
        }

        private bool IsShownByScenery(MapSolid solid)
        {
            foreach (var piece in Kit.Settings.Scenery)
            {
                if (piece.SolidId == solid.Id && piece.SceneId == Scene.Id)
                {
                    return Kit.HasArt(piece.ArtId, piece.State);
                }
            }
            return false;
        }

        private void BuildFloors(Transform root)
        {
            foreach (var zone in Scene.Zones)
            {
                var min = zone.Outline[0];
                var max = zone.Outline[0];
                foreach (var corner in zone.Outline)
                {
                    min = Vector2.Min(min, corner);
                    max = Vector2.Max(max, corner);
                }
                var floor = MapSolid.Box(zone.Id, VisualIds.KeelFloor, (min + max) / 2f, max - min, 0f, FloorThickness);
                var block = Kit.Game.Factory.CreateSolid(floor, root);
                block.transform.position = new Vector3(0f, FloorTop - FloorThickness, 0f);
            }
        }

        // The sheets of the night and of far space lie over solids but under every picture, so pictures of
        // rocks are tinted here. They open round a hidden player as the hulls do.
        private void DarkenPictures(GameObject root)
        {
            var block = new MaterialPropertyBlock();
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
            {
                if (renderer.sharedMaterial.renderQueue >= (int)RenderQueue.AlphaTest)
                {
                    block.SetColor(s_color, Kit.SceneryTint(Scene.Id, renderer.bounds.center.ToPlane()));
                    block.SetFloat(s_hasHole, 1f);
                    renderer.SetPropertyBlock(block);
                }
            }
        }
    }
}

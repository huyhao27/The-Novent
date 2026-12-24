using UnityEngine;

namespace Novent.Gameplay.Visuals
{
    /// <summary>The gray box shown for an id without art, sized like the thing it stands for.</summary>
    public static class VisualFallback
    {
        public static GameObject Create(VisualAssets assets, Transform parent, Vector2 footprint, float height)
        {
            var settings = assets.Settings;
            var data = new MeshData();
            var white = Vector2.one;
            BlockMeshMath.AddBoxTop(data, Vector2.zero, footprint, 0f, height, white, Vector2.zero, settings.FallbackColor);
            BlockMeshMath.AddBoxSides(data, Vector2.zero, footprint, 0f, 0f, height, white, 0f,
                settings.FallbackColor, settings.WestShade, settings.SouthShade);
            var renderer = VisualAssets.CreateRenderer("Fallback", parent, out var filter);
            var mesh = new Mesh { name = "Fallback" };
            data.CopyTo(mesh);
            filter.sharedMesh = mesh;
            renderer.sharedMaterial = assets.Solid(null);
            renderer.gameObject.AddComponent<OwnedMesh>().Mesh = mesh;
            return renderer.gameObject;
        }
    }
}

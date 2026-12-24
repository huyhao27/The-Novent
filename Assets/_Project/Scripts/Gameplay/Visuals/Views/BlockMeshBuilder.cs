using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.Visuals
{
    /// <summary>
    /// Builds the meshes of map solids. Solids sharing a chunk and a texture are merged, so a map of a
    /// thousand solids draws in a few dozen calls and the camera culls whole chunks.
    /// </summary>
    public sealed class BlockMeshBuilder
    {
        private const string DoorKind = "CinderDoor";
        private static readonly string[] s_variants = { "A", "B", "C", "D", "E", "F" };

        private readonly IVisualCatalog _catalog;
        private readonly VisualAssets _assets;
        private readonly Dictionary<(int, int, Texture), MeshData> _batches = new();

        public BlockMeshBuilder(IVisualCatalog catalog, VisualAssets assets)
        {
            _catalog = catalog;
            _assets = assets;
        }

        public GameObject Build(IReadOnlyList<MapSolid> solids, Transform parent)
        {
            var root = new GameObject("Solids");
            root.transform.SetParent(parent, false);
            _batches.Clear();
            for (var i = 0; i < solids.Count; i++)
            {
                if (solids[i].Kind != DoorKind)
                {
                    Add(solids[i], root.transform);
                }
            }
            Flush(root.transform);
            return root;
        }

        public GameObject BuildOne(MapSolid solid, Transform parent)
        {
            var root = new GameObject(solid.Id);
            root.transform.SetParent(parent, false);
            _batches.Clear();
            Add(solid, root.transform);
            Flush(root.transform);
            return root;
        }

        private void Add(MapSolid solid, Transform root)
        {
            // Height 0 is an invisible blocker.
            if (solid.Height <= 0f)
            {
                return;
            }
            var entry = Find(solid);
            if (entry != null && entry.Prefab != null)
            {
                PlacePrefab(solid, entry, root);
                return;
            }
            if (entry != null && entry.Sprite != null && solid.IsCircle && entry.Footprint.x > 0f)
            {
                PlaceSprite(solid, entry, root);
                return;
            }

            var settings = _assets.Settings;
            var top = entry != null ? entry.TopTexture : null;
            var side = entry != null && entry.SideTexture != null ? entry.SideTexture : top;
            var topTile = top != null && entry.TopTileSize.x > 0f ? entry.TopTileSize : Vector2.one;
            var sideTile = side != null && entry.SideTileSize.x > 0f ? entry.SideTileSize : topTile;
            Color32 topColor = top != null ? (Color32)entry.Tint : settings.ColorOfKind(solid.Kind);
            var offset = BlockMeshMath.UvOffset(solid.Id);
            var chunkX = Mathf.FloorToInt(solid.Center.x / settings.ChunkSize);
            var chunkZ = Mathf.FloorToInt(solid.Center.y / settings.ChunkSize);

            var topMesh = Batch(chunkX, chunkZ, top);
            var sideMesh = Batch(chunkX, chunkZ, side);
            if (solid.IsCircle)
            {
                BlockMeshMath.AddDisc(topMesh, solid.Center, solid.Radius, settings.CircleSegments, solid.Height,
                    topTile, offset, topColor);
                BlockMeshMath.AddCylinderSides(sideMesh, solid.Center, solid.Radius, settings.CircleSegments, 0f,
                    solid.Height, sideTile, offset.x, topColor, settings.WestShade, settings.SouthShade);
            }
            else
            {
                BlockMeshMath.AddBoxTop(topMesh, solid.Center, solid.Size, solid.RotationDegrees, solid.Height,
                    topTile, offset, topColor);
                BlockMeshMath.AddBoxSides(sideMesh, solid.Center, solid.Size, solid.RotationDegrees, 0f,
                    solid.Height, sideTile, offset.x, topColor, settings.WestShade, settings.SouthShade);
            }
        }

        private VisualEntry Find(MapSolid solid)
        {
            var variant = s_variants[BlockMeshMath.Hash(solid.Id) % (uint)s_variants.Length];
            return _catalog.TryGet(solid.Kind, variant, out var entry) ? entry : null;
        }

        private static void PlacePrefab(MapSolid solid, VisualEntry entry, Transform root)
        {
            var instance = Object.Instantiate(entry.Prefab, root);
            instance.transform.SetPositionAndRotation(new Vector3(solid.Center.x, 0f, solid.Center.y),
                Quaternion.Euler(0f, -solid.RotationDegrees, 0f));
        }

        private void PlaceSprite(MapSolid solid, VisualEntry entry, Transform root)
        {
            var view = new GameObject(solid.Id).AddComponent<BillboardSprite>();
            view.transform.SetParent(root, false);
            view.transform.position = new Vector3(solid.Center.x, 0f, solid.Center.y);
            var scale = solid.Radius * 2f / entry.Footprint.x;
            view.transform.localScale = new Vector3(scale, scale, scale);
            view.Show(_assets, entry.Sprite, entry.IsFlat, false);
        }

        private MeshData Batch(int chunkX, int chunkZ, Texture texture)
        {
            var key = (chunkX, chunkZ, texture != null ? texture : Texture2D.whiteTexture);
            if (!_batches.TryGetValue(key, out var data))
            {
                _batches[key] = data = new MeshData();
            }
            return data;
        }

        private void Flush(Transform root)
        {
            foreach (var batch in _batches)
            {
                var renderer = VisualAssets.CreateRenderer("Chunk", root, out var filter);
                var mesh = new Mesh { name = "Chunk" };
                batch.Value.CopyTo(mesh);
                filter.sharedMesh = mesh;
                renderer.sharedMaterial = _assets.Solid(batch.Key.Item3);
                renderer.gameObject.AddComponent<OwnedMesh>().Mesh = mesh;
            }
            _batches.Clear();
        }
    }
}

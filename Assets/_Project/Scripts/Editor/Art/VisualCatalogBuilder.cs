using System.Collections.Generic;
using Novent.Gameplay.Shared.Visuals;
using Novent.Gameplay.Visuals;
using Novent.Gameplay.Visuals.Art;
using Novent.Gameplay.Visuals.Creatures;
using UnityEditor;
using UnityEngine;

namespace Novent.Editor.Art
{
    /// <summary>Fills Resources/VisualCatalog from the manifest. Hand-made overrides are kept.</summary>
    public static class VisualCatalogBuilder
    {
        private const string ResourcesFolder = "Assets/_Project/Resources";

        [MenuItem("Novent/Art/Rebuild Visual Catalog")]
        public static void Rebuild()
        {
            var path = $"{ResourcesFolder}/{VisualCatalog.ResourcesPath}.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<VisualCatalog>(path);
            if (catalog == null)
            {
                if (!AssetDatabase.IsValidFolder(ResourcesFolder))
                {
                    AssetDatabase.CreateFolder("Assets/_Project", "Resources");
                }
                catalog = ScriptableObject.CreateInstance<VisualCatalog>();
                AssetDatabase.CreateAsset(catalog, path);
            }

            var rows = new List<VisualRow>();
            var byKey = new Dictionary<(string, string), VisualRow>();
            var missing = new HashSet<string>();
            foreach (var binding in ArtNaming.Bind(PlaceholderArtFolder.ReadRows()))
            {
                var key = (binding.Id, binding.State);
                if (!byKey.TryGetValue(key, out var row))
                {
                    row = new VisualRow { Id = binding.Id, State = binding.State };
                    byKey[key] = row;
                    rows.Add(row);
                }
                if (!Fill(row.Entry, binding))
                {
                    missing.Add(binding.Row.Path);
                }
            }
            rows.RemoveAll(row => row.Entry.Sprite == null && row.Entry.TopTexture == null && row.Entry.SideTexture == null);
            foreach (var row in rows)
            {
                if (row.State == VisualStates.Default && row.Entry.Sprite != null)
                {
                    BindJoints(row);
                }
            }

            catalog.SetGenerated(rows, Shader.Find("Novent/Billboard Cutout"), Shader.Find("Novent/Solid Block"),
                Shader.Find("Novent/Vertex Toon"), Shader.Find("Novent/Shape Decal"),
                Shader.Find("Novent/Driftlife Composite"));
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssetIfDirty(catalog);

            if (missing.Count > 0)
            {
                Debug.LogWarning($"Visual catalog: {missing.Count} manifest pictures could not be loaded, " +
                    $"e.g. {string.Join(", ", new List<string>(missing).GetRange(0, Mathf.Min(5, missing.Count)))}.");
            }
            Debug.Log($"Visual catalog rebuilt: {rows.Count} entries at {path}.", catalog);
        }

        private static void BindJoints(VisualRow row)
        {
            var data = AssetDatabase.LoadAssetAtPath<TextAsset>($"{DriftlifeRig.DataFolder}/{row.Id}.json");
            if (data == null || !DriftlifeRig.TryRead(data.text, out var rig))
            {
                return;
            }
            row.Entry.JointData = data;
            row.Entry.JointAtlas = AssetDatabase.LoadAssetAtPath<Texture2D>(PlaceholderArtFolder.Root + rig.AtlasPath);
            if (!string.IsNullOrEmpty(rig.OutlinePath))
            {
                row.Entry.JointOutline = AssetDatabase.LoadAssetAtPath<Texture2D>(PlaceholderArtFolder.Root + rig.OutlinePath);
            }
        }

        private static bool Fill(VisualEntry entry, ArtBinding binding)
        {
            var art = binding.Row;
            var path = PlaceholderArtFolder.Root + art.Path;
            var pixelsPerUnit = ArtImportRules.PixelsPerUnit(art);
            var size = new Vector2(art.Width, art.Height) / pixelsPerUnit;

            if (binding.Role == ArtRole.Sprite)
            {
                entry.Sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                entry.Height = art.WorldHeight > 0f ? art.WorldHeight : size.y;
                entry.Footprint = art.Footprint;
                entry.IsFlat = art.Stem.Contains("_Floor") || art.Path.StartsWith("Environment/Shatterline/");
                entry.HasAnchor = art.HasRoomPosition;
                entry.Anchor = art.RoomPosition;
                return entry.Sprite != null;
            }

            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (binding.Role == ArtRole.SideTexture)
            {
                entry.SideTexture = texture;
                entry.SideTileSize = size;
            }
            else
            {
                entry.TopTexture = texture;
                entry.TopTileSize = size;
            }
            return texture != null;
        }
    }
}

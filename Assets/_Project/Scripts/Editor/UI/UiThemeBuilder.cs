using System.Collections.Generic;
using System.IO;
using Novent.UI.Theme;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;

namespace Novent.Editor.UI
{
    /// <summary>
    /// Fills the theme with the frame sprites and fonts. Colours, sizes and aliases somebody changed in
    /// the asset stay.
    /// </summary>
    internal static class UiThemeBuilder
    {
        private const string ThemePath = UiAssets.ConfigFolder + "/UiTheme.asset";
        private const string ShapeFolder = UiAssets.ConfigFolder + "/Shapes";
        private const string FilePrefix = "UI_";
        private const string CoinPicture = "Assets/_Project/Art/Placeholder/Items/Icons/TALLY_Coin_Icon.png";
        private const string CoinPath = UiAssets.ConfigFolder + "/TallySprites.asset";
        private const int FlatSize = 8;
        private const int RingSize = 128;
        private const int StripeSize = 32;
        private const int DashSize = 30;
        private const float RingThickness = 12f;

        public static UiTheme Build()
        {
            var theme = UiAssets.LoadOrCreate<UiTheme>(ThemePath);
            using var serialized = new SerializedObject(theme);
            WriteFonts(serialized.FindProperty("_textStyles"));
            WriteSprites(serialized.FindProperty("_sprites"), CollectSprites());
            GiveTheWakeUpItsPicture(serialized.FindProperty("_iconAliases"));
            serialized.FindProperty("_tallySprites").objectReferenceValue = BuildCoin();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(theme);
            return theme;
        }

        // The coin that stands for the word Tally beside an amount.
        private static TMP_SpriteAsset BuildCoin()
        {
            var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(CoinPicture);
            var asset = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(CoinPath);
            if (picture == null || asset != null)
            {
                return asset;
            }
            asset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
            AssetDatabase.CreateAsset(asset, CoinPath);
            asset.spriteSheet = picture;
            var metrics = new GlyphMetrics(picture.width, picture.height, 0f, picture.height * 0.82f, picture.width);
            var glyph = new TMP_SpriteGlyph(0, metrics, new GlyphRect(0, 0, picture.width, picture.height), 1f, 0);
            asset.spriteGlyphTable.Add(glyph);
            asset.spriteCharacterTable.Add(new TMP_SpriteCharacter(0xFFFE, glyph) { name = "TALLY" });
            var material = new Material(Shader.Find("TextMeshPro/Sprite")) { name = "TallySprites Material", mainTexture = picture };
            asset.material = material;
            AssetDatabase.AddObjectToAsset(material, asset);
            using (var saved = new SerializedObject(asset))
            {
                saved.FindProperty("m_Version").stringValue = "1.1.0";
                var face = saved.FindProperty("m_FaceInfo");
                face.FindPropertyRelative("m_PointSize").floatValue = picture.height;
                face.FindPropertyRelative("m_Scale").floatValue = 1f;
                face.FindPropertyRelative("m_LineHeight").floatValue = picture.height;
                face.FindPropertyRelative("m_AscentLine").floatValue = picture.height * 0.82f;
                saved.ApplyModifiedPropertiesWithoutUndo();
            }
            asset.UpdateLookupTables();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        // A theme saved before the hibernation picture existed still shows the broken room; any other choice is kept.
        private static void GiveTheWakeUpItsPicture(SerializedProperty aliases)
        {
            for (var i = 0; i < aliases.arraySize; i++)
            {
                var alias = aliases.GetArrayElementAtIndex(i);
                var artId = alias.FindPropertyRelative("ArtId");
                if (alias.FindPropertyRelative("Id").stringValue == "scene/UI-05" && artId.stringValue == "KH01/broken")
                {
                    artId.stringValue = "ILL_Hibernation";
                }
            }
        }

        private static void WriteFonts(SerializedProperty styles)
        {
            var regular = UiFontBuilder.Build("Regular");
            var semiBold = UiFontBuilder.Build("SemiBold");
            var bold = UiFontBuilder.Build("Bold");
            AddKeyStyle(styles);
            for (var i = 0; i < styles.arraySize; i++)
            {
                var entry = styles.GetArrayElementAtIndex(i);
                var font = entry.FindPropertyRelative("Font");
                if (font.objectReferenceValue == null)
                {
                    font.objectReferenceValue = (TextStyle)entry.FindPropertyRelative("Style").intValue switch
                    {
                        TextStyle.Strong or TextStyle.Button or TextStyle.Key => semiBold,
                        TextStyle.Heading or TextStyle.Title or TextStyle.Number => bold,
                        _ => regular
                    };
                }
            }
        }

        // A theme saved before key caps had their own style keeps its other sizes.
        private static void AddKeyStyle(SerializedProperty styles)
        {
            for (var i = 0; i < styles.arraySize; i++)
            {
                if (styles.GetArrayElementAtIndex(i).FindPropertyRelative("Style").intValue == (int)TextStyle.Key)
                {
                    return;
                }
            }
            styles.InsertArrayElementAtIndex(styles.arraySize);
            var entry = styles.GetArrayElementAtIndex(styles.arraySize - 1);
            entry.FindPropertyRelative("Style").intValue = (int)TextStyle.Key;
            entry.FindPropertyRelative("Size").floatValue = UiTheme.KeySize;
            entry.FindPropertyRelative("Font").objectReferenceValue = null;
        }

        private static SortedDictionary<string, Sprite> CollectSprites()
        {
            var sprites = new SortedDictionary<string, Sprite>(System.StringComparer.Ordinal);
            foreach (var guid in AssetDatabase.FindAssets("t:Sprite", new[] { UiAssets.SpriteFolder }))
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid));
                if (sprite != null)
                {
                    var name = sprite.name;
                    sprites[name.StartsWith(FilePrefix) ? name.Substring(FilePrefix.Length) : name] = sprite;
                }
            }
            if (sprites.Count == 0)
            {
                Debug.LogWarning($"No sprites in {UiAssets.SpriteFolder}: the UI is built as flat gray-box shapes. " +
                    "Run Novent > Art > Reimport Placeholder Art, then rebuild.");
            }
            // Slots call their usual state Normal like every other frame; the art calls it Filled.
            if (sprites.TryGetValue("SlotItem_Filled", out var slot))
            {
                sprites["SlotItem_Normal"] = slot;
            }
            sprites[UiTheme.FlatSprite] = Shape(UiTheme.FlatSprite, FlatSize, (x, y) => 1f);
            sprites[UiTheme.RingSprite] = Shape(UiTheme.RingSprite, RingSize, RingAlpha);
            sprites[UiTheme.StripeSprite] = Shape(UiTheme.StripeSprite, StripeSize, (x, y) => (x + y) % StripeSize < StripeSize / 2 ? 1f : 0f);
            sprites[UiTheme.DashSprite] = Shape(UiTheme.DashSprite, DashSize, (x, y) => x < DashSize * 2f / 3f ? 1f : 0f);
            sprites[UiTheme.NeedleSprite] = Shape(UiTheme.NeedleSprite, RingSize, NeedleAlpha);
            return sprites;
        }

        private static void WriteSprites(SerializedProperty list, SortedDictionary<string, Sprite> sprites)
        {
            list.arraySize = sprites.Count;
            var index = 0;
            foreach (var pair in sprites)
            {
                var entry = list.GetArrayElementAtIndex(index++);
                entry.FindPropertyRelative("Name").stringValue = pair.Key;
                entry.FindPropertyRelative("Sprite").objectReferenceValue = pair.Value;
            }
        }

        private static float RingAlpha(float x, float y)
        {
            var radius = RingSize * 0.5f;
            var distance = Vector2.Distance(new Vector2(x, y), new Vector2(radius, radius));
            var middle = radius - 1f - RingThickness * 0.5f;
            return Mathf.Clamp01(RingThickness * 0.5f + 0.5f - Mathf.Abs(distance - middle));
        }

        // Points right: a wide head that narrows into a long thin tail, with a soft glow (render/kim.mjs in web 164).
        private static float NeedleAlpha(float x, float y)
        {
            const float drawn = 56f;
            const float tail = -20f;
            const float shoulder = 3.3f;
            const float tip = 13f;
            var along = x / RingSize * drawn - drawn * 0.5f;
            var aside = Mathf.Abs(y / RingSize * drawn - drawn * 0.5f);
            var width = along < shoulder ? 1.5f * Mathf.InverseLerp(tail, shoulder, along) : 5.2f * Mathf.InverseLerp(tip, shoulder, along);
            var beyond = Mathf.Max(aside - width, along - tip, tail - along);
            var core = Mathf.Clamp01(0.5f - beyond * 2f);
            var glow = 0.35f * Mathf.Exp(-Mathf.Max(0f, beyond) * 0.6f) * Mathf.InverseLerp(drawn * 0.5f, drawn * 0.35f, Mathf.Max(Mathf.Abs(along), aside));
            return Mathf.Max(core, glow) * Mathf.InverseLerp(tail, tail + 12f, along);
        }

        private static Sprite Shape(string name, int size, System.Func<float, float, float> alpha)
        {
            var path = $"{ShapeFolder}/{name}.png";
            if (AssetDatabase.LoadAssetAtPath<Sprite>(path) == null)
            {
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (var y = 0; y < size; y++)
                {
                    for (var x = 0; x < size; x++)
                    {
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha(x + 0.5f, y + 0.5f)));
                    }
                }
                UiAssets.EnsureFolder(ShapeFolder);
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}

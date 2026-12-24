using System;
using System.Linq;
using Novent.UI;
using Novent.UI.Flow;
using Novent.UI.Hud;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Novent.Editor.UI
{
    /// <summary>
    /// Makes the whole UI from code: theme, fonts, widget and panel prefabs, the panel registry and the
    /// root canvas. Safe to run again: assets keep their GUIDs, and prefabs marked with Keep Selected
    /// Prefabs are left as they are.
    /// </summary>
    public static class UiPrefabBuilder
    {
        private const string Menu = "Novent/UI/";
        private const string RegistryPath = UiAssets.ConfigFolder + "/PanelRegistry.asset";
        private const string HudConfigPath = UiAssets.ConfigFolder + "/HudConfig.asset";

        [MenuItem(Menu + "Import TextMeshPro Resources", priority = 0)]
        public static void ImportTextMeshPro()
        {
            if (UiFontBuilder.HasEssentials)
            {
                Debug.Log("TextMeshPro resources are already in the project.");
                return;
            }
            UiFontBuilder.ImportEssentials();
        }

        [MenuItem(Menu + "Rebuild Prefabs", priority = 1)]
        public static void Rebuild()
        {
            if (!UiFontBuilder.HasEssentials)
            {
                throw new InvalidOperationException("Run Novent > UI > Import TextMeshPro Resources first.");
            }
            var theme = UiThemeBuilder.Build();
            var kit = new UiKit(theme, UiAssets.LoadOrCreate<HudConfig>(HudConfigPath));
            UiWidgetBuilder.Build(kit);
            UiItemBuilder.Build(kit);
            UiMenuBuilder.Build(kit);
            UiScreenBuilder.Build(kit);
            UiHudBuilder.Build(kit);
            UiPortHudBuilder.Build(kit);
            var registry = UiAssets.LoadOrCreate<PanelRegistry>(RegistryPath);
            FillRegistry(registry, kit);
            BuildRoot(kit, registry);
            AssetDatabase.SaveAssets();
            Debug.Log($"UI rebuilt: {kit.Panels.Count} panels."
                + (kit.Kept.Count > 0 ? " Kept by hand: " + string.Join(", ", kit.Kept) : string.Empty));
        }

        [MenuItem(Menu + "Keep Selected Prefabs", priority = 20)]
        public static void KeepSelected()
        {
            SetKept(true);
        }

        [MenuItem(Menu + "Let Builder Overwrite Selected", priority = 21)]
        public static void ReleaseSelected()
        {
            SetKept(false);
        }

        // Panels somebody added by hand stay registered.
        private static void FillRegistry(PanelRegistry registry, UiKit kit)
        {
            using var serialized = new SerializedObject(registry);
            var list = serialized.FindProperty("_panels");
            var panels = kit.Panels.ToList();
            for (var i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue is Panel panel
                    && panel != null && panels.TrueForAll(built => built.GetType() != panel.GetType()))
                {
                    panels.Add(panel);
                }
            }
            UiFields.Set(registry, "_panels", panels);
            EditorUtility.SetDirty(registry);
        }

        private static void BuildRoot(UiKit kit, PanelRegistry registry)
        {
            var root = new GameObject("UIRoot", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.layer = LayerMask.NameToLayer("UI");
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1
                | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(UiPanelDraft.FrameWidth, UiPanelDraft.FrameHeight);
            // The whole 1920x1080 frame fits on any aspect ratio; wider or taller screens get more margin.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            UiFields.Set(root.AddComponent<UIRoot>(), "_registry", registry);
            root.AddComponent<UiFlow>();

            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(root.transform, false);
            // A click beside a button must not take the focus away from the keyboard.
            events.GetComponent<InputSystemUIInputModule>().deselectOnBackgroundClick = false;
            UiAssets.SavePrefab(root, UiAssets.PrefabFolder, kit.Kept);
        }

        private static void SetKept(bool isKept)
        {
            foreach (var target in Selection.objects)
            {
                var path = AssetDatabase.GetAssetPath(target);
                if (!path.StartsWith(UiAssets.PrefabFolder, StringComparison.Ordinal))
                {
                    continue;
                }
                var labels = AssetDatabase.GetLabels(target).Where(label => label != UiAssets.KeepLabel);
                AssetDatabase.SetLabels(target, isKept ? labels.Append(UiAssets.KeepLabel).ToArray() : labels.ToArray());
            }
        }
    }
}

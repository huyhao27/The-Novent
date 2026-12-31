using System.Collections.Generic;
using Novent.UI.Hud;
using Novent.UI.Theme;
using Novent.UI.Widgets;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.Editor.UI
{
    /// <summary>What every builder draws with: the theme, the HUD values, and the widget prefabs made so far.</summary>
    internal sealed class UiKit
    {
        private const string WidgetFolder = UiAssets.PrefabFolder + "/Widgets";
        private const string PanelFolder = UiAssets.PrefabFolder + "/Panels";

        private readonly Dictionary<string, GameObject> _widgets = new();

        public UiKit(UiTheme theme, HudConfig hud)
        {
            Theme = theme;
            Hud = hud;
        }

        public UiTheme Theme { get; }

        public HudConfig Hud { get; }

        /// <summary>Prefabs left alone because they carry the keep label.</summary>
        public List<string> Kept { get; } = new();

        public List<Novent.UI.Panel> Panels { get; } = new();

        public void SaveWidget(RectTransform root)
        {
            var name = root.name;
            _widgets[name] = UiAssets.SavePrefab(root.gameObject, WidgetFolder, Kept);
        }

        public void SavePanel(RectTransform root)
        {
            Panels.Add(UiAssets.SavePrefab(root.gameObject, PanelFolder, Kept).GetComponent<Novent.UI.Panel>());
        }

        public T Widget<T>(string name) where T : Component
        {
            return _widgets[name].GetComponent<T>();
        }

        /// <summary>A linked instance: editing the widget prefab changes every panel that uses it.</summary>
        public T Add<T>(Transform parent, string widget, string name) where T : Component
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(_widgets[widget], parent);
            instance.name = name;
            return instance.GetComponent<T>();
        }

        public ThemedImage Paint(RectTransform rect, string sprite, ColorRole color, bool isTinted = false, bool takesClicks = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.raycastTarget = takesClicks;
            return Skin(rect, sprite, color, isTinted);
        }

        /// <summary>A filled Image; its method decides how the gauge runs.</summary>
        public Image PaintFill(RectTransform rect, string sprite, ColorRole color, Image.FillMethod method, bool isTinted = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            // The type goes first: without art the theme gives a Filled image the flat sprite it needs.
            image.type = Image.Type.Filled;
            image.fillMethod = method;
            image.fillOrigin = method == Image.FillMethod.Radial360 ? (int)Image.Origin360.Top : 0;
            image.fillAmount = 1f;
            Skin(rect, sprite, color, isTinted);
            return image;
        }

        /// <summary>One frame of a strip of equal frames lying side by side.</summary>
        public void PaintFrame(RectTransform rect, string strip, int index, int count)
        {
            var image = rect.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            var sprite = Theme.Sprite(strip);
            image.texture = sprite != null ? sprite.texture : null;
            image.uvRect = new Rect(index / (float)count, 0f, 1f / count, 1f);
        }

        /// <summary>An Image whose sprite comes from the visual catalog at runtime.</summary>
        public Image Picture(RectTransform rect)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = true;
            return image;
        }

        public ThemedText Write(RectTransform rect, TextStyle style, ColorRole color, TextAnchor align = TextAnchor.UpperLeft, bool wraps = true)
        {
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.raycastTarget = false;
            label.text = string.Empty;
            label.alignment = UiNodes.ToTextAlignment(align);
            label.textWrappingMode = wraps ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            label.overflowMode = wraps ? TextOverflowModes.Overflow : TextOverflowModes.Ellipsis;
            var text = rect.gameObject.AddComponent<ThemedText>();
            UiFields.Set(text, "_theme", Theme, "_style", style, "_color", color);
            text.Apply();
            return text;
        }

        public ThemedText WriteKey(RectTransform rect, string key, TextStyle style, ColorRole color, TextAnchor align = TextAnchor.UpperLeft, bool wraps = true)
        {
            var text = Write(rect, style, color, align, wraps);
            UiFields.Set(rect.gameObject.AddComponent<LocalizedText>(), "_key", key);
            return text;
        }

        /// <summary>A button with a fixed label by text key.</summary>
        public Button AddButton(Transform parent, string widget, string name, string textKey)
        {
            var button = Add<Button>(parent, widget, name);
            var label = button.transform.Find(UiWidgetBuilder.Label).gameObject;
            UiFields.Set(label.AddComponent<LocalizedText>(), "_key", textKey);
            return button;
        }

        /// <summary>A button driven by an ActionModel. The reason text may sit anywhere, usually beside it.</summary>
        public UiActionButton AddAction(Transform parent, string widget, string name, ThemedText reason = null)
        {
            var skin = Add<ThemedButton>(parent, widget, name);
            var isPrimary = widget == UiWidgetBuilder.Primary;
            UiGauge progress = null;
            if (isPrimary)
            {
                progress = UiHudBuilder.SlimBar(this, UiNodes.Fill(skin.transform, "Progress", 24f, 0f, 24f, 15f), ColorRole.Cream);
                var bar = (RectTransform)progress.transform;
                bar.anchorMax = new Vector2(1f, 0f);
                bar.offsetMax = new Vector2(-24f, 25f);
                progress.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                progress.gameObject.SetActive(false);
            }
            return UiFields.Set(skin.gameObject.AddComponent<UiActionButton>(),
                "_label", skin.transform.Find(UiWidgetBuilder.Label).GetComponent<ThemedText>(),
                "_reason", reason,
                "_skin", skin,
                "_progress", progress,
                "_family", isPrimary ? UiWidgetBuilder.Primary : UiWidgetBuilder.Secondary,
                "_color", isPrimary ? ColorRole.Accent : ColorRole.Cream);
        }

        public UiItemList List(RectTransform content, string itemWidget, ScrollRect scroll = null)
        {
            var owner = scroll != null ? scroll.gameObject : content.gameObject;
            return UiFields.Set(owner.AddComponent<UiItemList>(),
                "_prefab", Widget<UiItem>(itemWidget), "_content", content, "_scroll", scroll);
        }

        /// <summary>A vertical scroll view filling the rect; returns the content that grows.</summary>
        public ScrollRect Scroll(RectTransform area, out RectTransform content)
        {
            const float barWidth = 12f;
            var viewport = UiNodes.Fill(area, "Viewport", right: barWidth + 6f);
            viewport.gameObject.AddComponent<RectMask2D>();
            // Catches the wheel between items.
            var catcher = viewport.gameObject.AddComponent<Image>();
            catcher.color = Color.clear;
            content = UiNodes.At(viewport, "Content", UiNodes.TopLeft, 0f, 0f, 0f, 0f);
            content.anchorMax = Vector2.one;
            content.sizeDelta = Vector2.zero;
            UiNodes.Hug(content, false, true);

            var track = UiNodes.Fill(area, "Scrollbar");
            track.anchorMin = new Vector2(1f, 0f);
            track.offsetMin = new Vector2(-barWidth, 0f);
            Paint(track, "Scroll_Track", ColorRole.Background, takesClicks: true);
            var handle = UiNodes.Fill(track, "Handle");
            var handleSkin = Paint(handle, "Scroll_Handle", ColorRole.Border, takesClicks: true);
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = handle;
            bar.targetGraphic = handleSkin.GetComponent<Image>();
            bar.transition = Selectable.Transition.None;
            bar.navigation = new Navigation { mode = Navigation.Mode.None };

            var scroll = area.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return scroll;
        }

        private ThemedImage Skin(RectTransform rect, string sprite, ColorRole color, bool isTinted)
        {
            var skin = rect.gameObject.AddComponent<ThemedImage>();
            UiFields.Set(skin, "_theme", Theme, "_sprite", sprite ?? string.Empty, "_color", color, "_isTinted", isTinted);
            skin.Apply();
            return skin;
        }
    }
}

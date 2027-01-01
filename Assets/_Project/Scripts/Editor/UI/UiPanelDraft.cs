using System.Collections.Generic;
using Novent.UI;
using Novent.UI.Screens;
using Novent.UI.Theme;
using Novent.UI.Widgets;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.Editor.UI
{
    /// <summary>
    /// One panel being built. Screens lay out inside a centred 1920x1080 frame, which stays whole on
    /// any wider or narrower display; the backdrop covers the rest.
    /// </summary>
    internal sealed class UiPanelDraft
    {
        public const float Margin = 58f;
        public const float Top = 112f;
        public const float FrameWidth = 1920f;
        public const float FrameHeight = 1080f;

        // The footer's button would fill a dialog on its own.
        private const float DialogButtonWidth = 250f;
        private const float DialogButtonHeight = 60f;

        private readonly UiKit _kit;
        private readonly List<object> _view = new();

        private UiPanelDraft(UiKit kit, RectTransform root)
        {
            _kit = kit;
            Root = root;
        }

        public RectTransform Root { get; }

        public RectTransform Frame { get; private set; }

        public static UiPanelDraft Start<T>(UiKit kit, ColorRole backdrop, bool pauses = true, bool takesInput = true, bool closesOnBack = true) where T : Panel
        {
            var draft = Open<T>(kit, PanelLayer.Screen, pauses, takesInput, closesOnBack);
            kit.Paint(UiNodes.Fill(draft.Root, "Backdrop"), null, backdrop, takesClicks: takesInput);
            draft.Frame = UiNodes.At(draft.Root, "Frame", UiNodes.Center, 0f, 0f, FrameWidth, FrameHeight);
            return draft;
        }

        /// <summary>A HUD or overlay: no backdrop, no frame, never takes the controls.</summary>
        public static UiPanelDraft StartOverlay<T>(UiKit kit, PanelLayer layer) where T : Panel
        {
            return Open<T>(kit, layer, false, false, false);
        }

        private static UiPanelDraft Open<T>(UiKit kit, PanelLayer layer, bool pauses, bool takesInput, bool closesOnBack) where T : Panel
        {
            var root = UiNodes.Root(typeof(T).Name, 0f, 0f);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.gameObject.AddComponent<CanvasGroup>();
            UiFields.Set(root.gameObject.AddComponent<T>(),
                "_layer", layer, "_pausesGame", pauses, "_takesInput", takesInput, "_closeOnBack", closesOnBack);
            return new UiPanelDraft(kit, root);
        }

        /// <summary>Names a ScreenView field and what fills it.</summary>
        public void Show(string field, Object value)
        {
            _view.Add(field);
            _view.Add(value);
        }

        // The button picture at the web's size; its visible patch is half of it.
        private const float CornerSize = 94f;

        /// <summary>The X at the top right of a panel (web 164, GD-205); the bottom keeps only actions.</summary>
        /// <param name="inset">Centre of the button in from the corner.</param>
        public Button CornerClose(Transform panel, float inset = 32f)
        {
            var button = UiWidgetBuilder.SquareButton(_kit, panel, "Close", "ButtonClose", CornerSize);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(-inset, -inset);
            // Inside a column box it must stay in the corner.
            var layout = rect.TryGetComponent<LayoutElement>(out var existing)
                ? existing
                : rect.gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;
            return button;
        }

        public void Header(bool hasTally = false)
        {
            UiFields.Set(Root.GetComponent<Panel>(), "_isFullScreen", true);
            var left = UiNodes.At(Frame, "Header", UiNodes.TopLeft, Margin, 26f, 1100f, 60f);
            UiNodes.Row(left, 28f);
            Show("_title", _kit.Write(UiNodes.Item(left, "Title"), TextStyle.Title, ColorRole.Text, TextAnchor.MiddleLeft, false));
            Show("_subtitle", _kit.Write(UiNodes.Item(left, "Subtitle"), TextStyle.Body, ColorRole.TextSecondary, TextAnchor.MiddleLeft, false));
            var right = UiNodes.At(Frame, "HeaderRight", UiNodes.TopRight, Margin + CornerSize, 28f, 600f, 56f);
            UiNodes.Row(right, 24f, 0, TextAnchor.MiddleRight);
            if (hasTally)
            {
                Show("_tally", _kit.Write(UiNodes.Item(right, "Tally"), TextStyle.Strong, ColorRole.Text, TextAnchor.MiddleRight, false));
            }
            Show("_close", CornerClose(Frame, Margin));
        }

        public Button CloseButton(Transform parent, string textKey = "ui.back", string keyName = "ui.key.Cancel")
        {
            var button = _kit.AddButton(parent, UiWidgetBuilder.KeyButton, "Close", textKey);
            var cap = button.transform.Find(UiWidgetBuilder.KeyText).gameObject;
            UiFields.Set(cap.AddComponent<LocalizedText>(), "_key", keyName);
            return button;
        }

        public RectTransform Box(string name, float x, float y, float width, float height, bool isCream)
        {
            var rect = UiNodes.At(Frame, name, UiNodes.TopLeft, x, y, width, height);
            _kit.Paint(rect, isCream ? "PanelMain" : "PanelSub", isCream ? ColorRole.Cream : ColorRole.Panel, takesClicks: true);
            return rect;
        }

        /// <summary>A scrolling list filling a box.</summary>
        public UiItemList ScrollList(RectTransform box, string itemWidget, float top = 20f, float bottom = 20f)
        {
            var scroll = _kit.Scroll(UiNodes.Fill(box, "List", 18f, top, 14f, bottom), out var content);
            UiNodes.Column(content, 8f, 6);
            return _kit.List(content, itemWidget, scroll);
        }

        public UiItemList ScrollGrid(RectTransform box, string itemWidget, Vector2 cell, float top = 20f)
        {
            var scroll = _kit.Scroll(UiNodes.Fill(box, "List", 18f, top, 14f, 20f), out var content);
            UiNodes.Grid(content, cell, new Vector2(14f, 14f), 8);
            return _kit.List(content, itemWidget, scroll);
        }

        /// <summary>A list that is as tall as its items, inside a column.</summary>
        public UiItemList FlowList(RectTransform column, string name, string itemWidget, float spacing = 4f)
        {
            var rect = UiNodes.Item(column, name);
            UiNodes.Column(rect, spacing);
            return _kit.List(rect, itemWidget);
        }

        public ThemedText EmptyText(RectTransform box)
        {
            return _kit.Write(UiNodes.Fill(box, "Empty", 40f, 40f, 40f, 40f), TextStyle.Body, ColorRole.TextSecondary, TextAnchor.MiddleCenter);
        }

        /// <summary>Buttons at the lower right, each hidden when the screen has no such action. The reason stands left of them.</summary>
        public RectTransform Footer(bool hasSecondary = false, bool hasExtra = false)
        {
            var row = UiNodes.At(Frame, "Footer", UiNodes.BottomRight, Margin, 44f, 1500f, 72f);
            UiNodes.Row(row, 20f, 0, TextAnchor.MiddleRight);
            Actions(row, ColorRole.Text, hasSecondary, hasExtra);
            return row;
        }

        /// <summary>Adds the buttons to a row; returns the primary one.</summary>
        public RectTransform Actions(RectTransform row, ColorRole textColor, bool hasSecondary, bool hasExtra)
        {
            var reason = _kit.Write(UiNodes.Item(row, "Reason"), TextStyle.Body, textColor, TextAnchor.MiddleRight, false);
            if (hasExtra)
            {
                Show("_extra", _kit.AddAction(row, UiWidgetBuilder.Secondary, "Extra"));
            }
            if (hasSecondary)
            {
                Show("_secondary", _kit.AddAction(row, UiWidgetBuilder.Secondary, "Secondary"));
            }
            var primary = _kit.AddAction(row, UiWidgetBuilder.Primary, "Primary", reason);
            Show("_primary", primary);
            return (RectTransform)primary.transform;
        }

        /// <summary>A cream box in the middle, as tall as its content.</summary>
        public RectTransform Dialog(float width)
        {
            var box = Box("Box", 0f, 0f, width, 400f, true);
            UiNodes.Place(box, UiNodes.Center, 0f, 0f);
            UiNodes.Column(box, 16f, 44);
            UiNodes.Hug(box, false, true);
            return box;
        }

        public static void Compact(RectTransform button)
        {
            UiNodes.Size(button, DialogButtonWidth, DialogButtonHeight);
        }

        /// <summary>Writes the ScreenView, if this panel has one, and saves the prefab.</summary>
        public void Save()
        {
            if (Root.TryGetComponent(out ScreenView view))
            {
                var tooltip = _kit.Add<UiTooltip>(Root, UiWidgetBuilder.Tooltip, "Tooltip");
                tooltip.gameObject.SetActive(false);
                Show("_tooltip", tooltip);
                Show("_theme", _kit.Theme);
                UiFields.Set(view, _view.ToArray());
            }
            _kit.SavePanel(Root);
        }
    }
}

using Novent.UI.Hud;
using Novent.UI.Map;
using Novent.UI.Theme;
using Novent.UI.Widgets;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.Editor.UI
{
    /// <summary>Buttons, gauges and the small parts of the HUD. List items are in UiItemBuilder.</summary>
    internal static class UiWidgetBuilder
    {
        // Prefab names; buttons are named like their sprite family.
        public const string Primary = "ButtonPrimary";
        public const string Secondary = "ButtonSecondary";
        public const string KeyButton = "ButtonKey";
        public const string Stepper = "Stepper";
        public const string Bar = "GaugeBar";
        public const string PatienceBar = "GaugePatience";
        public const string VerticalGauge = "GaugeVertical";
        public const string Ring = "GaugeRing";
        public const string Toast = "Toast";
        public const string Prompt = "Prompt";
        public const string BeltSlot = "BeltSlot";
        public const string EdgeArrow = "EdgeArrow";
        public const string Marker = "MapMarker";
        public const string NamedMarker = "MapMarkerNamed";
        public const string PlayerMarker = "MapPlayer";
        public const string Tooltip = "Tooltip";

        /// <summary>Child of every button that holds its text.</summary>
        public const string Label = "Label";

        /// <summary>Child of a key button that holds the key cap's text.</summary>
        public const string KeyText = "Key/KeyText";

        private const float ButtonHeight = 56f;

        public static void Build(UiKit kit)
        {
            kit.SaveWidget(Button(kit, Primary, 418f, 72f, ColorRole.Accent));
            kit.SaveWidget(Button(kit, Secondary, 240f, ButtonHeight, ColorRole.Cream));
            kit.SaveWidget(ButtonWithKey(kit));
            kit.SaveWidget(BuildStepper(kit));
            kit.SaveWidget(BuildBar(kit, Bar, 224f, 36f, "Cargo_Frame", "Cargo_Fill"));
            kit.SaveWidget(BuildBar(kit, PatienceBar, 160f, 30f, "Patience_Frame", "Patience_Enough"));
            kit.SaveWidget(BuildVerticalGauge(kit));
            kit.SaveWidget(BuildRing(kit));
            kit.SaveWidget(BuildToast(kit));
            kit.SaveWidget(BuildPrompt(kit));
            kit.SaveWidget(BuildBeltSlot(kit));
            kit.SaveWidget(BuildEdgeArrow(kit));
            kit.SaveWidget(BuildMarker(kit, Marker, 32f, false));
            kit.SaveWidget(BuildMarker(kit, NamedMarker, 48f, true));
            kit.SaveWidget(BuildMarker(kit, PlayerMarker, 40f, false));
            kit.SaveWidget(BuildTooltip(kit));
        }

        /// <summary>A key cap with its letter, for layout groups.</summary>
        public static ThemedText KeyCap(UiKit kit, Transform parent, string name = "Key")
        {
            var cap = UiNodes.Item(parent, name);
            kit.Paint(cap, "KeyCap_Short", ColorRole.Cream);
            UiNodes.Row(cap, 0f, 8, TextAnchor.MiddleCenter);
            var size = cap.GetComponent<LayoutElement>();
            size.minWidth = 36f;
            size.minHeight = 38f;
            // The text inside grows to centre itself; the cap itself must not take the row's spare width.
            size.flexibleWidth = 0f;
            var text = kit.Write(UiNodes.Item(cap, "KeyText", grows: true), TextStyle.Key, ColorRole.Ink, TextAnchor.MiddleCenter, false);
            // A cap is laid out before its letter arrives; an ellipsis would then swallow the letter.
            text.GetComponent<TMPro.TextMeshProUGUI>().overflowMode = TMPro.TextOverflowModes.Overflow;
            return text;
        }

        private static RectTransform Button(UiKit kit, string name, float width, float height, ColorRole color)
        {
            var root = ButtonRoot(kit, name, width, height, name, color);
            var label = UiNodes.Fill(root, Label, 14f, 6f, 14f, 8f);
            Shrinkable(kit.Write(label, TextStyle.Button, ColorRole.Ink, TextAnchor.MiddleCenter, false));
            UiNodes.Size(root, width, height);
            return root;
        }

        /// <summary>For captions of a fixed width: rather smaller letters than a cut word.</summary>
        public static void Shrinkable(ThemedText text)
        {
            var label = text.GetComponent<TMPro.TextMeshProUGUI>();
            label.fontSizeMin = 14f;
            label.fontSizeMax = label.fontSize;
            label.enableAutoSizing = true;
        }

        private static RectTransform ButtonWithKey(UiKit kit)
        {
            var root = ButtonRoot(kit, KeyButton, 180f, ButtonHeight, Secondary, ColorRole.Cream);
            UiNodes.Row(root, 10f, 10, TextAnchor.MiddleCenter).padding = new RectOffset(18, 22, 6, 10);
            UiNodes.Hug(root, true, false);
            root.gameObject.AddComponent<LayoutElement>().minHeight = ButtonHeight;
            KeyCap(kit, root);
            kit.Write(UiNodes.Item(root, Label), TextStyle.Strong, ColorRole.Ink, TextAnchor.MiddleCenter, false);
            return root;
        }

        private static RectTransform ButtonRoot(UiKit kit, string name, float width, float height, string family, ColorRole color)
        {
            var root = UiNodes.Root(name, width, height);
            root.gameObject.AddComponent<Image>();
            root.gameObject.AddComponent<Button>();
            Skin(kit, root, family, color);
            return root;
        }

        public static void Skin(UiKit kit, RectTransform button, string family, ColorRole color)
        {
            var skin = button.gameObject.AddComponent<ThemedButton>();
            UiFields.Set(skin, "_theme", kit.Theme, "_family", family, "_color", color);
            skin.Apply();
        }

        private static RectTransform BuildStepper(UiKit kit)
        {
            var root = UiNodes.Root(Stepper, 300f, 60f);
            UiNodes.Row(root, 12f);
            var label = kit.Write(UiNodes.Item(root, "Label"), TextStyle.Body, ColorRole.Text, TextAnchor.MiddleLeft, false);
            var minus = SquareButton(kit, root, "Minus", "ButtonMinus");
            var value = kit.Write(UiNodes.Item(root, "Value", 96f, 56f), TextStyle.Strong, ColorRole.Text, TextAnchor.MiddleCenter, false);
            var plus = SquareButton(kit, root, "Plus", "ButtonPlus");
            UiFields.Set(root.gameObject.AddComponent<UiStepper>(), "_label", label, "_value", value, "_minus", minus, "_plus", plus);
            return root;
        }

        public static Button SquareButton(UiKit kit, Transform parent, string name, string family, float size = 56f)
        {
            var rect = UiNodes.Item(parent, name, size, size);
            rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            Skin(kit, rect, family, ColorRole.Cream);
            return button;
        }

        private static RectTransform BuildBar(UiKit kit, string name, float width, float height, string frame, string fill)
        {
            var root = UiNodes.Root(name, width, height);
            kit.Paint(root, frame, ColorRole.Background);
            var bar = UiNodes.Fill(root, "Fill", 8f, 8f, 8f, 8f);
            var image = kit.PaintFill(bar, fill, ColorRole.Text, Image.FillMethod.Horizontal);
            var value = kit.Write(UiNodes.At(root, "Value", UiNodes.Right, -92f, 0f, 84f, 30f), TextStyle.Small, ColorRole.Text, TextAnchor.MiddleLeft, false);
            UiFields.Set(root.gameObject.AddComponent<UiGauge>(), "_fill", image, "_fillSkin", bar.GetComponent<ThemedImage>(), "_value", value);
            return root;
        }

        private static RectTransform BuildVerticalGauge(UiKit kit)
        {
            var root = UiNodes.Root(VerticalGauge, 48f, 132f);
            kit.Paint(root, "VerticalGauge_Frame", ColorRole.Background);
            var bar = UiNodes.Fill(root, "Fill", 9f, 9f, 9f, 9f);
            var image = kit.PaintFill(bar, null, ColorRole.Text, Image.FillMethod.Vertical);
            var value = kit.Write(UiNodes.At(root, "Value", UiNodes.Bottom, 0f, -32f, 110f, 28f), TextStyle.Small, ColorRole.Text, TextAnchor.MiddleCenter, false);
            UiFields.Set(root.gameObject.AddComponent<UiGauge>(), "_fill", image, "_fillSkin", bar.GetComponent<ThemedImage>(), "_value", value);
            return root;
        }

        private static RectTransform BuildRing(UiKit kit)
        {
            var root = UiNodes.Root(Ring, 40f, 40f);
            kit.Paint(root, UiTheme.RingSprite, ColorRole.Border, true);
            var fill = UiNodes.Fill(root, "Fill");
            var image = kit.PaintFill(fill, UiTheme.RingSprite, ColorRole.Accent, Image.FillMethod.Radial360, true);
            UiFields.Set(root.gameObject.AddComponent<UiGauge>(), "_fill", image);
            return root;
        }

        private static RectTransform BuildToast(UiKit kit)
        {
            var root = UiNodes.Root(Toast, 400f, 52f);
            kit.Paint(root, null, ColorRole.HudBack);
            UiNodes.Row(root, 10f, 10);
            var badge = kit.Paint(UiNodes.Item(root, "Badge", 32f, 32f), null, ColorRole.Text);
            var icon = kit.Picture(UiNodes.Item(root, "Icon", 36f, 36f));
            var text = kit.Write(UiNodes.Item(root, "Text"), TextStyle.Body, ColorRole.Text, TextAnchor.MiddleLeft, false);
            UiFields.Set(root.gameObject.AddComponent<UiToast>(), "_theme", kit.Theme, "_text", text, "_icon", icon, "_badge", badge);
            return root;
        }

        private static RectTransform BuildPrompt(UiKit kit)
        {
            var root = UiNodes.Root(Prompt, 320f, 52f);
            kit.Paint(root, null, ColorRole.HudBack);
            UiNodes.Row(root, 10f, 8);
            var key = KeyCap(kit, root);
            var ring = kit.Add<UiGauge>(root, Ring, "Hold");
            UiNodes.Size((RectTransform)ring.transform, 36f, 36f);
            var texts = UiNodes.Item(root, "Texts");
            UiNodes.Column(texts, 0f);
            var action = kit.Write(UiNodes.Item(texts, "Action"), TextStyle.Strong, ColorRole.Text, TextAnchor.MiddleLeft, false);
            var reason = kit.Write(UiNodes.Item(texts, "Reason"), TextStyle.Small, ColorRole.Warning, TextAnchor.MiddleLeft, false);
            UiFields.Set(root.gameObject.AddComponent<UiPrompt>(), "_key", key, "_action", action, "_reason", reason, "_ring", ring);
            return root;
        }

        private static RectTransform BuildBeltSlot(UiKit kit)
        {
            var root = UiNodes.Root(BeltSlot, 96f, 96f);
            // The empty slot's picture is only a dashed line.
            kit.Paint(UiNodes.Fill(root, "Back", 10f, 10f, 10f, 14f), null, ColorRole.Panel);
            var frame = kit.Paint(UiNodes.Fill(root, "Frame"), "SlotTool_Normal", ColorRole.Cell);
            var icon = kit.Picture(UiNodes.Fill(root, "Icon", 8f, 8f, 8f, 10f));
            var cooldown = UiNodes.Fill(root, "Cooldown", 8f, 8f, 8f, 8f);
            var fill = kit.PaintFill(cooldown, null, ColorRole.HudBack, Image.FillMethod.Vertical);
            var gauge = UiFields.Set(cooldown.gameObject.AddComponent<UiGauge>(), "_fill", fill);
            var cap = UiNodes.At(root, "Key", UiNodes.TopLeft, -6f, -10f, 32f, 34f);
            kit.Paint(cap, "KeyCap_Short", ColorRole.Cream);
            var key = kit.Write(UiNodes.Fill(cap, "Text", bottom: 4f), TextStyle.Key, ColorRole.Ink, TextAnchor.MiddleCenter, false);
            var ammo = kit.Write(UiNodes.At(root, "Ammo", UiNodes.BottomRight, 10f, 16f, 60f, 30f), TextStyle.Button, ColorRole.Ink, TextAnchor.MiddleRight, false);
            var level = kit.Write(UiNodes.At(root, "Level", UiNodes.TopRight, 8f, 4f, 30f, 28f), TextStyle.Strong, ColorRole.Accent, TextAnchor.MiddleRight, false);
            UiNodes.Size(root, 96f, 96f);
            UiFields.Set(root.gameObject.AddComponent<BeltSlot>(),
                "_theme", kit.Theme, "_frame", frame, "_icon", icon, "_key", key, "_ammo", ammo, "_cooldown", gauge, "_level", level);
            return root;
        }

        private static RectTransform BuildEdgeArrow(UiKit kit)
        {
            var root = UiNodes.Root(EdgeArrow, 56f, 56f);
            // The pointer turns; the icon and the number on it stay upright.
            var pointer = UiNodes.Fill(root, "Pointer");
            var arrow = UiNodes.At(pointer, "Arrow", UiNodes.Right, -26f, 0f, 30f, 30f);
            arrow.localRotation = Quaternion.Euler(0f, 0f, -90f);
            kit.Paint(arrow, "Map_Heading", ColorRole.Text);
            kit.Paint(UiNodes.Fill(root, "Icon", 4f, 4f, 4f, 4f), null, ColorRole.Good);
            var distance = kit.Write(UiNodes.At(root, "Distance", UiNodes.Bottom, 0f, -30f, 120f, 28f), TextStyle.Small, ColorRole.Text, TextAnchor.MiddleCenter, false);
            UiFields.Set(root.gameObject.AddComponent<EdgeArrow>(), "_pointer", pointer, "_distance", distance);
            return root;
        }

        private static RectTransform BuildMarker(UiKit kit, string name, float size, bool hasName)
        {
            var root = UiNodes.Root(name, size, size);
            var picture = kit.Paint(UiNodes.Fill(root, "Picture"), null, ColorRole.Text);
            var marker = root.gameObject.AddComponent<MapMarker>();
            UiFields.Set(marker, "_picture", picture);
            if (hasName)
            {
                var texts = UiNodes.At(root, "Texts", UiNodes.Top, 0f, size + 2f, 260f, 56f);
                UiNodes.Column(texts, 0f, 0, TextAnchor.UpperCenter);
                UiNodes.Hug(texts, false, true);
                UiFields.Set(marker,
                    "_name", kit.Write(UiNodes.Item(texts, "Name"), TextStyle.Small, ColorRole.Text, TextAnchor.UpperCenter),
                    "_note", kit.Write(UiNodes.Item(texts, "Note"), TextStyle.Small, ColorRole.TextSecondary, TextAnchor.UpperCenter));
            }
            return root;
        }

        private static RectTransform BuildTooltip(UiKit kit)
        {
            var root = UiNodes.Root(Tooltip, 420f, 60f);
            root.pivot = new Vector2(0.5f, 0f);
            kit.Paint(root, "PanelSub_Small", ColorRole.Background);
            UiNodes.Column(root, 0f, 18);
            UiNodes.Hug(root, false, true);
            UiNodes.IgnoreLayout(root);
            var text = kit.Write(UiNodes.Item(root, "Text"), TextStyle.Small, ColorRole.Text);
            UiFields.Set(root.gameObject.AddComponent<UiTooltip>(), "_text", text);
            return root;
        }
    }
}

using System.Collections.Generic;
using Novent.UI.Theme;
using Novent.UI.Widgets;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.Editor.UI
{
    /// <summary>Every look of a UiItem: rows, lines, cards, slots, tabs and menu buttons.</summary>
    internal static class UiItemBuilder
    {
        public const string Row = "ItemRow";
        public const string PlainRow = "ItemRowPlain";
        public const string LineOnCream = "ItemLineCream";
        public const string PlainLineOnCream = "ItemLineCreamPlain";
        public const string LineOnNavy = "ItemLineNavy";
        public const string PlainLineOnNavy = "ItemLineNavyPlain";
        public const string Card = "ItemCard";
        public const string LargeCard = "ItemCardLarge";
        public const string Slot = "ItemSlot";
        public const string SmallSlot = "ItemSlotSmall";
        public const string Tab = "ItemTab";
        public const string MenuButton = "ItemMenuButton";
        public const string KeyLine = "ItemKeyLine";

        public static readonly Vector2 CardSize = new(232f, 236f);
        public static readonly Vector2 LargeCardSize = new(400f, 520f);
        public static readonly Vector2 SlotSize = new(190f, 200f);
        public static readonly Vector2 SmallSlotSize = new(56f, 56f);

        private const float RowHeight = 60f;
        private const float LineHeight = 52f;

        public static void Build(UiKit kit)
        {
            kit.SaveWidget(BuildRow(kit, Row, true));
            kit.SaveWidget(BuildRow(kit, PlainRow, false));
            kit.SaveWidget(BuildLine(kit, LineOnCream, true, true));
            kit.SaveWidget(BuildLine(kit, PlainLineOnCream, true, false));
            kit.SaveWidget(BuildLine(kit, LineOnNavy, false, true));
            kit.SaveWidget(BuildLine(kit, PlainLineOnNavy, false, false));
            kit.SaveWidget(BuildCard(kit));
            kit.SaveWidget(BuildLargeCard(kit));
            kit.SaveWidget(BuildSlot(kit));
            kit.SaveWidget(BuildSmallSlot(kit));
            kit.SaveWidget(BuildTab(kit));
            kit.SaveWidget(BuildMenuButton(kit));
            kit.SaveWidget(BuildKeyLine(kit));
        }

        private static RectTransform BuildRow(UiKit kit, string name, bool hasIcon)
        {
            var root = UiNodes.Root(name, 520f, RowHeight);
            var fields = Clickable(kit, root, "Row");
            root.gameObject.AddComponent<LayoutElement>().minHeight = RowHeight;
            AddLineParts(kit, root, hasIcon, false, fields);
            AddFocus(kit, root, fields);
            return Finish(kit, root, fields);
        }

        private static RectTransform BuildLine(UiKit kit, string name, bool isOnCream, bool hasIcon)
        {
            var root = UiNodes.Root(name, 520f, LineHeight);
            root.gameObject.AddComponent<LayoutElement>().minHeight = LineHeight;
            var fields = new List<object> { "_isOnCream", isOnCream };
            AddLineParts(kit, root, hasIcon, isOnCream, fields);
            var rule = UiNodes.Fill(root, "Rule");
            rule.anchorMax = new Vector2(1f, 0f);
            rule.offsetMax = new Vector2(0f, 1f);
            UiNodes.IgnoreLayout(rule);
            kit.Paint(rule, null, isOnCream ? ColorRole.InkSecondary : ColorRole.Border);
            return Finish(kit, root, fields);
        }

        private static void AddLineParts(UiKit kit, RectTransform root, bool hasIcon, bool isOnCream, List<object> fields)
        {
            UiNodes.Row(root, 12f).padding = new RectOffset(18, 14, 6, 6);
            if (hasIcon)
            {
                Add(fields, "_icon", kit.Picture(UiNodes.Item(root, "Icon", 40f, 40f)));
            }
            var texts = UiNodes.Item(root, "Texts");
            UiNodes.Column(texts, 0f, 0, TextAnchor.MiddleLeft);
            var size = texts.gameObject.GetComponent<LayoutElement>();
            // The value on the right takes what it needs; the texts wrap in the rest.
            size.minWidth = size.preferredWidth = 0f;
            size.flexibleWidth = 1f;
            var main = isOnCream ? ColorRole.Ink : ColorRole.Text;
            var second = isOnCream ? ColorRole.InkSecondary : ColorRole.TextSecondary;
            Add(fields, "_title", kit.Write(UiNodes.Item(texts, "Title"), TextStyle.Body, main, TextAnchor.MiddleLeft));
            Add(fields, "_subtitle", kit.Write(UiNodes.Item(texts, "Subtitle"), TextStyle.Small, second, TextAnchor.MiddleLeft));
            AddStars(kit, UiNodes.Item(root, "Stars"), 24f, fields);
            Add(fields, "_value", kit.Write(UiNodes.Item(root, "Value"), TextStyle.Strong, main, TextAnchor.MiddleRight, false));
            Add(fields, "_mark", kit.Paint(UiNodes.Item(root, "Mark", 32f, 32f), null, ColorRole.Text));
        }

        private static RectTransform BuildCard(UiKit kit)
        {
            var root = UiNodes.Root(Card, CardSize.x, CardSize.y);
            var fields = Clickable(kit, root, "CardItem");
            Add(fields, "_icon", kit.Picture(UiNodes.At(root, "Icon", UiNodes.Top, 0f, 16f, 88f, 88f)));
            var title = kit.Write(UiNodes.At(root, "Title", UiNodes.Top, 0f, 106f, 204f, 58f), TextStyle.Small, ColorRole.Text, TextAnchor.MiddleCenter);
            Add(fields, "_title", title);
            var strip = UiNodes.At(root, "Strip", UiNodes.Bottom, 0f, 18f, 200f, 44f);
            UiNodes.Row(strip, 8f);
            Add(fields, "_value", kit.Write(UiNodes.Item(strip, "Value", grows: true), TextStyle.Strong, ColorRole.Text, TextAnchor.MiddleLeft, false));
            AddStars(kit, UiNodes.Item(strip, "Stars"), 22f, fields);
            Add(fields, "_mark", kit.Paint(UiNodes.At(root, "Mark", UiNodes.TopRight, 14f, 14f, 32f, 32f), null, ColorRole.Text));
            AddFocus(kit, root, fields);
            return Finish(kit, root, fields);
        }

        private static RectTransform BuildLargeCard(UiKit kit)
        {
            var root = UiNodes.Root(LargeCard, LargeCardSize.x, LargeCardSize.y);
            var fields = Clickable(kit, root, "CardLarge");
            Add(fields, "_icon", kit.Picture(UiNodes.At(root, "Icon", UiNodes.Top, 0f, 20f, 360f, 260f)));
            var texts = UiNodes.At(root, "Texts", UiNodes.Top, 0f, 296f, 344f, 200f);
            UiNodes.Column(texts, 10f);
            Add(fields, "_title", kit.Write(UiNodes.Item(texts, "Title"), TextStyle.Heading, ColorRole.Text));
            Add(fields, "_subtitle", kit.Write(UiNodes.Item(texts, "Subtitle"), TextStyle.Body, ColorRole.TextSecondary));
            Add(fields, "_value", kit.Write(UiNodes.Item(texts, "Value"), TextStyle.Strong, ColorRole.Text));
            Add(fields, "_mark", kit.Paint(UiNodes.At(root, "Mark", UiNodes.TopRight, 18f, 18f, 40f, 40f), null, ColorRole.Text));
            AddFocus(kit, root, fields);
            return Finish(kit, root, fields);
        }

        private static RectTransform BuildSlot(UiKit kit)
        {
            const float frameSize = 116f;
            var root = UiNodes.Root(Slot, SlotSize.x, SlotSize.y);
            var fields = new List<object>();
            var frame = UiNodes.At(root, "Frame", UiNodes.Top, 0f, 0f, frameSize, frameSize);
            Add(fields, "_frame", kit.Paint(frame, "SlotItem_Empty", ColorRole.Background, takesClicks: true));
            Add(fields, "_frameFamily", "SlotItem");
            Add(fields, "_icon", kit.Picture(UiNodes.Fill(frame, "Icon", 16f, 16f, 16f, 16f)));
            var number = UiNodes.At(frame, "Number", UiNodes.TopLeft, -10f, -8f, 48f, 38f);
            kit.Paint(number, "KeyCap_Short", ColorRole.Cream);
            var value = kit.Write(UiNodes.Fill(number, "Value", bottom: 4f), TextStyle.Small, ColorRole.Ink, TextAnchor.MiddleCenter, false);
            Add(fields, "_mark", kit.Paint(UiNodes.At(frame, "Mark", UiNodes.TopRight, 4f, 4f, 32f, 32f), null, ColorRole.Text));
            var texts = UiNodes.At(root, "Texts", UiNodes.Top, 0f, frameSize + 6f, SlotSize.x, SlotSize.y - frameSize - 6f);
            UiNodes.Column(texts, 0f, 0, TextAnchor.UpperCenter);
            // Texts lie on the dark panel, not on the frame, so a selected cream frame must not darken them.
            var title = kit.Write(UiNodes.Item(texts, "Title"), TextStyle.Small, ColorRole.Text, TextAnchor.UpperCenter);
            var subtitle = kit.Write(UiNodes.Item(texts, "Subtitle"), TextStyle.Small, ColorRole.TextSecondary, TextAnchor.UpperCenter);
            AddStars(kit, UiNodes.Item(texts, "Stars"), 22f, fields);
            Add(fields, "_title", title);
            Add(fields, "_subtitle", subtitle);
            Add(fields, "_value", value);
            Add(fields, "_keepsTextColors", true);
            var button = root.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = frame.GetComponent<Image>();
            Add(fields, "_button", button);
            AddFocus(kit, frame, fields);
            return Finish(kit, root, fields);
        }

        private static RectTransform BuildSmallSlot(UiKit kit)
        {
            var root = UiNodes.Root(SmallSlot, SmallSlotSize.x, SmallSlotSize.y);
            UiNodes.Size(root, SmallSlotSize.x, SmallSlotSize.y);
            var fields = new List<object>();
            Add(fields, "_frame", kit.Paint(UiNodes.Fill(root, "Frame"), "SlotItem_Empty", ColorRole.Cell));
            Add(fields, "_frameFamily", "SlotItem");
            Add(fields, "_icon", kit.Picture(UiNodes.Fill(root, "Icon", 6f, 6f, 6f, 6f)));
            Add(fields, "_value", kit.Write(UiNodes.At(root, "Value", UiNodes.BottomRight, 2f, 0f, 52f, 26f), TextStyle.Small, ColorRole.Text, TextAnchor.MiddleRight, false));
            return Finish(kit, root, fields);
        }

        private static RectTransform BuildTab(UiKit kit)
        {
            var root = UiNodes.Root(Tab, 262f, 62f);
            var size = root.gameObject.AddComponent<LayoutElement>();
            size.minHeight = 62f;
            size.flexibleWidth = 1f;
            var fields = Clickable(kit, root, "Tab");
            var title = kit.Write(UiNodes.Fill(root, "Title", 24f, 8f, 8f, 4f), TextStyle.Strong, ColorRole.Text, TextAnchor.MiddleCenter, false);
            // Four tabs share one column in the workshop: rather smaller letters than a cut word.
            var label = title.GetComponent<TMPro.TextMeshProUGUI>();
            label.fontSizeMin = 14f;
            label.fontSizeMax = label.fontSize;
            label.enableAutoSizing = true;
            Add(fields, "_title", title);
            AddFocus(kit, root, fields);
            return Finish(kit, root, fields);
        }

        private static RectTransform BuildMenuButton(UiKit kit)
        {
            var root = UiNodes.Root(MenuButton, 418f, 64f);
            root.gameObject.AddComponent<Image>();
            var button = root.gameObject.AddComponent<Button>();
            UiWidgetBuilder.Skin(kit, root, UiWidgetBuilder.Secondary, ColorRole.Cream);
            root.gameObject.AddComponent<LayoutElement>().minHeight = 64f;
            UiNodes.Column(root, 0f, 0, TextAnchor.MiddleCenter).padding = new RectOffset(20, 20, 8, 12);
            var fields = new List<object> { "_isOnCream", true, "_button", button };
            Add(fields, "_title", kit.Write(UiNodes.Item(root, "Title"), TextStyle.Button, ColorRole.Ink, TextAnchor.MiddleCenter));
            Add(fields, "_subtitle", kit.Write(UiNodes.Item(root, "Subtitle"), TextStyle.Small, ColorRole.InkSecondary, TextAnchor.MiddleCenter));
            AddFocus(kit, root, fields);
            return Finish(kit, root, fields);
        }

        private static RectTransform BuildKeyLine(UiKit kit)
        {
            var root = UiNodes.Root(KeyLine, 420f, 46f);
            UiNodes.Row(root, 12f);
            var cap = UiNodes.Item(root, "Key");
            kit.Paint(cap, "KeyCap_Long", ColorRole.Cream);
            UiNodes.Row(cap, 0f, 8, TextAnchor.MiddleCenter);
            var fields = new List<object>();
            Add(fields, "_title", kit.Write(UiNodes.Item(cap, "Title"), TextStyle.Small, ColorRole.Ink, TextAnchor.MiddleCenter, false));
            var action = kit.Write(UiNodes.Item(root, "Action", grows: true), TextStyle.Small, ColorRole.Text, TextAnchor.MiddleLeft);
            Add(fields, "_value", action);
            Add(fields, "_keepsTextColors", true);
            return Finish(kit, root, fields);
        }

        private static List<object> Clickable(UiKit kit, RectTransform root, string family)
        {
            var frame = kit.Paint(root, family + "_Normal", ColorRole.Cell, takesClicks: true);
            var button = root.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            return new List<object> { "_frame", frame, "_frameFamily", family, "_button", button };
        }

        private static void AddFocus(UiKit kit, RectTransform parent, List<object> fields)
        {
            var focus = UiNodes.Fill(parent, "Focus", -8f, -8f, -8f, -8f);
            UiNodes.IgnoreLayout(focus);
            kit.Paint(focus, "Focus", ColorRole.Clear);
            focus.gameObject.SetActive(false);
            Add(fields, "_focus", focus.gameObject);
        }

        private static void AddStars(UiKit kit, RectTransform row, float size, List<object> fields)
        {
            const int maxStars = 3;
            UiNodes.Row(row, 2f);
            var stars = new ThemedImage[maxStars];
            for (var i = 0; i < maxStars; i++)
            {
                stars[i] = kit.Paint(UiNodes.Item(row, "Star" + (i + 1), size, size), "Star_Empty", ColorRole.Border);
            }
            Add(fields, "_starRow", row.gameObject);
            Add(fields, "_stars", stars);
        }

        private static void Add(List<object> fields, string name, object value)
        {
            fields.Add(name);
            fields.Add(value);
        }

        private static RectTransform Finish(UiKit kit, RectTransform root, List<object> fields)
        {
            Add(fields, "_theme", kit.Theme);
            Add(fields, "_group", root.gameObject.AddComponent<CanvasGroup>());
            UiFields.Set(root.gameObject.AddComponent<UiItem>(), fields.ToArray());
            return root;
        }
    }
}

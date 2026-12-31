using Novent.UI.Flow;
using Novent.UI.Station;
using Novent.UI.Story;
using Novent.UI.Theme;
using Novent.UI.Trade;
using Novent.UI.Trips;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.Editor.UI
{
    /// <summary>The screens drawn by ScreenView that open during a game.</summary>
    internal static class UiScreenBuilder
    {
        private const float FullHeight = 910f;

        /// <summary>Leaves room for the footer buttons.</summary>
        private const float BodyHeight = 826f;
        private const float Padding = 28f;

        public static void Build(UiKit kit)
        {
            Storage(kit);
            Workshop(kit);
            Shop(kit);
            Notebook(kit);
            Repair(kit);
            Sleep(kit);
            Evening(kit);
            Airlock(kit);
            TradeMenu(kit);
            TradeReport(kit);
            TripReport(kit);
            Cargo(kit);
            Pause(kit);
            ChapterEnd(kit);
        }

        private static void Storage(UiKit kit)
        {
            var draft = UiPanelDraft.Start<StoragePanel>(kit, ColorRole.Scrim);
            draft.Header(true, "ui.close");
            draft.Show("_tabs", draft.ScrollList(draft.Box("Tabs", 58f, UiPanelDraft.Top, 267f, FullHeight, false), UiItemBuilder.PlainRow));
            var grid = draft.Box("Items", 341f, UiPanelDraft.Top, 1083f, FullHeight, false);
            draft.Show("_items", draft.ScrollGrid(grid, UiItemBuilder.Card, UiItemBuilder.CardSize));
            draft.Show("_emptyText", draft.EmptyText(grid));
            Detail(kit, draft, 1440f, 422f, FullHeight, UiItemBuilder.PlainLineOnCream);
            draft.Save();
        }

        private static void Workshop(UiKit kit)
        {
            var draft = UiPanelDraft.Start<WorkshopPanel>(kit, ColorRole.Scrim);
            draft.Header(true, "ui.close");
            var tabs = UiNodes.At(draft.Frame, "Tabs", UiNodes.TopLeft, 58f, UiPanelDraft.Top, 542f, 62f);
            UiNodes.Row(tabs, 4f);
            draft.Show("_tabs", kit.List(tabs, UiItemBuilder.Tab));
            var list = draft.Box("Items", 58f, UiPanelDraft.Top + 58f, 542f, BodyHeight - 58f, false);
            draft.Show("_items", draft.ScrollList(list, UiItemBuilder.Row));
            draft.Show("_emptyText", draft.EmptyText(list));
            Detail(kit, draft, 624f, 796f, BodyHeight, UiItemBuilder.LineOnCream, true);
            var side = draft.Box("Actions", 1444f, UiPanelDraft.Top, 418f, BodyHeight, false);
            UiNodes.Column(side, 24f, (int)Padding, stretches: false);
            draft.Show("_stepper", kit.Add<Novent.UI.Widgets.UiStepper>(side, UiWidgetBuilder.Stepper, "Stepper"));
            draft.Show("_secondary", kit.AddAction(side, UiWidgetBuilder.Secondary, "Secondary"));
            draft.Footer();
            draft.Save();
        }

        private static void Shop(UiKit kit)
        {
            var draft = UiPanelDraft.Start<ShopPanel>(kit, ColorRole.Scrim);
            draft.Header(true, "ui.close");
            var list = draft.Box("Items", 58f, UiPanelDraft.Top, 832f, BodyHeight, false);
            draft.Show("_items", draft.ScrollList(list, UiItemBuilder.Row));
            draft.Show("_emptyText", draft.EmptyText(list));
            Detail(kit, draft, 914f, 948f, BodyHeight, UiItemBuilder.PlainLineOnCream);
            draft.Footer();
            draft.Save();
        }

        private static void Notebook(UiKit kit)
        {
            var draft = UiPanelDraft.Start<NotebookPanel>(kit, ColorRole.Scrim);
            draft.Header(false, "ui.close");
            draft.Show("_tabs", draft.ScrollList(draft.Box("Tabs", 58f, UiPanelDraft.Top, 267f, FullHeight, false), UiItemBuilder.PlainRow));
            draft.Show("_items", draft.ScrollList(draft.Box("Items", 341f, UiPanelDraft.Top, 460f, FullHeight, false), UiItemBuilder.PlainRow));
            Detail(kit, draft, 817f, 1045f, FullHeight, UiItemBuilder.LineOnCream, hasPicture: true);
            draft.Save();
        }

        private static void Repair(UiKit kit)
        {
            var draft = UiPanelDraft.Start<RepairPanel>(kit, ColorRole.Scrim);
            var box = draft.Dialog(860f);
            draft.Show("_title", kit.Write(UiNodes.Item(box, "Title"), TextStyle.Heading, ColorRole.Ink));
            draft.Show("_picture", kit.Picture(UiNodes.Item(box, "Picture", height: 300f)));
            draft.Show("_detailBody", kit.Write(UiNodes.Item(box, "Body"), TextStyle.Strong, ColorRole.Ink));
            draft.Show("_linesTitle", kit.Write(UiNodes.Item(box, "LinesTitle"), TextStyle.Strong, ColorRole.InkSecondary));
            draft.Show("_lines", draft.FlowList(box, "Lines", UiItemBuilder.LineOnCream));
            draft.Show("_note", kit.Write(UiNodes.Item(box, "Note"), TextStyle.Body, ColorRole.InkEnough));
            DialogButtons(draft, box, false);
            draft.Save();
        }

        private static void Sleep(UiKit kit)
        {
            var draft = UiPanelDraft.Start<SleepPanel>(kit, ColorRole.Scrim);
            var box = draft.Dialog(960f);
            draft.Show("_title", kit.Write(UiNodes.Item(box, "Title"), TextStyle.Heading, ColorRole.Ink));
            draft.Show("_detailTitle", kit.Write(UiNodes.Item(box, "Days"), TextStyle.Number, ColorRole.Ink));
            draft.Show("_detailBody", kit.Write(UiNodes.Item(box, "Body"), TextStyle.Body, ColorRole.InkSecondary));
            draft.Show("_note", kit.Write(UiNodes.Item(box, "Note"), TextStyle.Strong, ColorRole.InkMissing));
            DialogButtons(draft, box, true);
            draft.Save();
        }

        private static void Evening(UiKit kit)
        {
            const int cards = 3;
            const float spacing = 40f;
            var draft = UiPanelDraft.Start<EveningPanel>(kit, ColorRole.Scrim);
            draft.Header(true);
            var size = UiItemBuilder.LargeCardSize;
            var row = UiNodes.At(draft.Frame, "Items", UiNodes.Center, 0f, -10f, cards * size.x + (cards - 1) * spacing, size.y);
            UiNodes.Grid(row, size, new Vector2(spacing, 0f));
            draft.Show("_items", kit.List(row, UiItemBuilder.LargeCard));
            var foot = UiNodes.At(draft.Frame, "Repair", UiNodes.Bottom, 0f, 60f, 300f, 60f);
            UiNodes.Row(foot, 0f, 0, TextAnchor.MiddleCenter);
            draft.Show("_secondary", kit.AddAction(foot, UiWidgetBuilder.Secondary, "Secondary"));
            draft.Save();
        }

        private static void Airlock(UiKit kit)
        {
            var draft = UiPanelDraft.Start<AirlockPanel>(kit, ColorRole.Scrim);
            draft.Header();
            var tools = draft.Box("Items", 58f, UiPanelDraft.Top, 560f, BodyHeight, false);
            kit.WriteKey(UiNodes.At(tools, "Title", UiNodes.TopLeft, Padding, 24f, 480f, 40f), "ui.airlock.gear", TextStyle.Heading, ColorRole.Text);
            draft.Show("_items", draft.ScrollGrid(tools, UiItemBuilder.Card, UiItemBuilder.CardSize, 76f));
            draft.Show("_emptyText", draft.EmptyText(tools));

            var middle = UiNodes.At(draft.Frame, "Belt", UiNodes.TopLeft, 642f, UiPanelDraft.Top, 778f, BodyHeight);
            draft.Show("_picture", kit.Picture(UiNodes.At(middle, "Picture", UiNodes.Center, 0f, -10f, 340f, 640f)));
            draft.Show("_sideTitle", kit.Write(UiNodes.At(middle, "Title", UiNodes.Top, 0f, 24f, 600f, 40f), TextStyle.Heading, ColorRole.Text, TextAnchor.UpperCenter));
            // Two slots on each side of the character.
            var slot = UiItemBuilder.SlotSize;
            var slots = UiNodes.At(middle, "Slots", UiNodes.Center, 0f, -30f, 760f, 2f * slot.y + 90f);
            UiNodes.Grid(slots, slot, new Vector2(760f - 2f * slot.x, 90f));
            draft.Show("_side", kit.List(slots, UiItemBuilder.Slot));

            var suit = draft.Box("Suit", 1444f, UiPanelDraft.Top, 418f, BodyHeight, false);
            UiNodes.Column(suit, 18f, (int)Padding);
            draft.Show("_linesTitle", kit.Write(UiNodes.Item(suit, "Title"), TextStyle.Heading, ColorRole.Text));
            draft.Show("_lines", draft.FlowList(suit, "Lines", UiItemBuilder.PlainLineOnNavy));
            draft.Show("_stepper", kit.Add<Novent.UI.Widgets.UiStepper>(suit, UiWidgetBuilder.Stepper, "Stepper"));
            draft.Footer();
            draft.Save();
        }

        private static void TradeMenu(UiKit kit)
        {
            var draft = UiPanelDraft.Start<TradeMenuPanel>(kit, ColorRole.Scrim);
            draft.Header(true);
            var offers = draft.Box("Items", 58f, UiPanelDraft.Top, 640f, BodyHeight, false);
            draft.Show("_items", draft.ScrollList(offers, UiItemBuilder.Row));
            draft.Show("_emptyText", draft.EmptyText(offers));

            var menu = draft.Box("Menu", 722f, UiPanelDraft.Top, 480f, BodyHeight, false);
            var column = UiNodes.Column(menu, 20f, (int)Padding, TextAnchor.UpperCenter, false);
            column.childForceExpandWidth = false;
            draft.Show("_sideTitle", kit.Write(UiNodes.Item(menu, "Title"), TextStyle.Heading, ColorRole.Text));
            var slots = UiNodes.Item(menu, "Slots");
            var grid = UiNodes.Grid(slots, UiItemBuilder.SlotSize, new Vector2(20f, 12f));
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            draft.Show("_side", kit.List(slots, UiItemBuilder.Slot));
            draft.Show("_stepper", kit.Add<Novent.UI.Widgets.UiStepper>(menu, UiWidgetBuilder.Stepper, "Stepper"));
            draft.Show("_secondary", kit.AddAction(menu, UiWidgetBuilder.Secondary, "Secondary"));
            draft.Show("_extra", kit.AddAction(menu, UiWidgetBuilder.Secondary, "Extra"));

            Detail(kit, draft, 1226f, 636f, BodyHeight, UiItemBuilder.LineOnCream);
            draft.Footer();
            draft.Save();
        }

        private static void TradeReport(UiKit kit)
        {
            const float width = 890f;
            var draft = UiPanelDraft.Start<TradeReportPanel>(kit, ColorRole.Scrim);
            draft.Header(true, "ui.close");
            var earned = Column(kit, draft, "Earned", 58f, width, true);
            draft.Show("_detailTitle", kit.Write(UiNodes.Item(earned, "Title"), TextStyle.Heading, ColorRole.Ink));
            draft.Show("_items", draft.FlowList(earned, "Items", UiItemBuilder.PlainLineOnCream));
            draft.Show("_detailBody", kit.Write(UiNodes.Item(earned, "Rank"), TextStyle.Strong, ColorRole.Ink));
            var lost = Column(kit, draft, "Lost", 58f + width + 24f, width, false);
            draft.Show("_linesTitle", kit.Write(UiNodes.Item(lost, "Title"), TextStyle.Heading, ColorRole.Text));
            draft.Show("_note", kit.Write(UiNodes.Item(lost, "Cause"), TextStyle.Strong, ColorRole.Warning));
            draft.Show("_lines", draft.FlowList(lost, "Lines", UiItemBuilder.LineOnNavy));
            draft.Show("_sideTitle", kit.Write(UiNodes.Item(lost, "LeftoverTitle"), TextStyle.Heading, ColorRole.Text));
            draft.Show("_side", draft.FlowList(lost, "Leftover", UiItemBuilder.LineOnNavy));
            draft.Footer();
            draft.Save();
        }

        private static void TripReport(UiKit kit)
        {
            var draft = UiPanelDraft.Start<TripReportPanel>(kit, ColorRole.Scrim);
            draft.Header();
            draft.Show("_detailBody", kit.Write(
                UiNodes.At(draft.Frame, "Weight", UiNodes.TopLeft, 58f, 96f, 1000f, 40f), TextStyle.Strong, ColorRole.TextSecondary));
            var grid = draft.Box("Items", 58f, 150f, 1804f, 788f, false);
            draft.Show("_items", draft.ScrollGrid(grid, UiItemBuilder.Card, UiItemBuilder.CardSize));
            draft.Show("_emptyText", draft.EmptyText(grid));
            draft.Show("_note", kit.Write(
                UiNodes.At(draft.Frame, "Note", UiNodes.BottomLeft, 58f, 60f, 800f, 40f), TextStyle.Body, ColorRole.TextSecondary));
            draft.Footer();
            draft.Save();
        }

        private static void Cargo(UiKit kit)
        {
            const float width = 640f;
            var draft = UiPanelDraft.Start<CargoPanel>(kit, ColorRole.Clear);
            var box = draft.Box("Box", UiPanelDraft.FrameWidth - width - 96f, 54f, width, 972f, false);
            var head = UiNodes.Fill(box, "Head", Padding, 24f, Padding, 0f);
            head.offsetMin = new Vector2(Padding, 972f - 160f);
            UiNodes.Column(head, 2f);
            draft.Show("_title", kit.Write(UiNodes.Item(head, "Title"), TextStyle.Heading, ColorRole.Text));
            draft.Show("_subtitle", kit.Write(UiNodes.Item(head, "Free"), TextStyle.Title, ColorRole.Text));
            // The weight stands to the right of the bar, so the bar keeps its own width.
            var bar = UiNodes.Item(head, "Bar", height: 36f);
            var capacity = kit.Add<Novent.UI.Widgets.UiGauge>(bar, UiWidgetBuilder.Bar, "Capacity");
            UiNodes.Place((RectTransform)capacity.transform, UiNodes.Left, 0f, 0f);
            // The widget leaves room for a short number only.
            ((RectTransform)capacity.transform.Find("Value")).offsetMax += new Vector2(100f, 0f);
            draft.Show("_capacity", capacity);
            draft.Show("_close", draft.CloseButton(CornerButton(box), "ui.close", "ui.key.Cargo"));
            draft.Show("_items", draft.ScrollList(box, UiItemBuilder.Row, 172f, 296f));
            draft.Show("_emptyText", draft.EmptyText(box));
            var foot = UiNodes.At(box, "Drop", UiNodes.BottomLeft, Padding, 24f, width - 2f * Padding, 260f);
            UiNodes.Column(foot, 8f, 0, TextAnchor.LowerLeft, false);
            draft.Show("_detailTitle", kit.Write(UiNodes.Item(foot, "Item"), TextStyle.Strong, ColorRole.Text));
            draft.Show("_note", kit.Write(UiNodes.Item(foot, "Note"), TextStyle.Body, ColorRole.TextSecondary));
            draft.Show("_stepper", kit.Add<Novent.UI.Widgets.UiStepper>(foot, UiWidgetBuilder.Stepper, "Stepper"));
            var reason = kit.Write(UiNodes.Item(foot, "Reason"), TextStyle.Small, ColorRole.Warning);
            draft.Show("_primary", kit.AddAction(foot, UiWidgetBuilder.Primary, "Primary", reason));
            draft.Save();
        }

        private static void Pause(UiKit kit)
        {
            var draft = UiPanelDraft.Start<PausePanel>(kit, ColorRole.Scrim);
            var box = draft.Box("Box", 0f, 0f, 560f, 600f, false);
            UiNodes.Place(box, UiNodes.Center, 0f, 0f);
            UiNodes.Column(box, 14f, (int)Padding + 6);
            UiNodes.Hug(box, false, true);
            draft.Show("_title", kit.Write(UiNodes.Item(box, "Title"), TextStyle.Title, ColorRole.Text, TextAnchor.UpperCenter));
            draft.Show("_items", draft.FlowList(box, "Items", UiItemBuilder.MenuButton, 10f));
            draft.Show("_note", kit.Write(UiNodes.Item(box, "Note"), TextStyle.Small, ColorRole.TextSecondary, TextAnchor.UpperCenter));
            draft.Save();
        }

        private static void ChapterEnd(UiKit kit)
        {
            var draft = UiPanelDraft.Start<ChapterEndPanel>(kit, ColorRole.Background);
            draft.Show("_picture", FullPicture(kit, draft));
            var box = draft.Box("Box", 0f, 0f, 1060f, 600f, false);
            UiNodes.Place(box, UiNodes.Right, 96f, 0f);
            UiNodes.Column(box, 18f, 48);
            UiNodes.Hug(box, false, true);
            draft.Show("_title", kit.Write(UiNodes.Item(box, "Title"), TextStyle.Number, ColorRole.Text));
            draft.Show("_detailBody", kit.Write(UiNodes.Item(box, "Body"), TextStyle.Body, ColorRole.Text));
            draft.Show("_lines", draft.FlowList(box, "Lines", UiItemBuilder.PlainLineOnNavy));
            draft.Show("_note", kit.Write(UiNodes.Item(box, "Note"), TextStyle.Body, ColorRole.TextSecondary));
            var row = UiNodes.Item(box, "Buttons");
            UiNodes.Row(row, 20f, 0, TextAnchor.MiddleRight);
            draft.Actions(row, ColorRole.Text, true, false);
            draft.Save();
        }

        /// <summary>A 16:9 picture that covers the screen on any aspect ratio.</summary>
        public static Image FullPicture(UiKit kit, UiPanelDraft draft)
        {
            var rect = UiNodes.Fill(draft.Root, "Picture");
            // Over the backdrop, under the frame.
            rect.SetSiblingIndex(1);
            var fitter = rect.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = UiPanelDraft.FrameWidth / UiPanelDraft.FrameHeight;
            return kit.Picture(rect);
        }

        private static void DialogButtons(UiPanelDraft draft, RectTransform box, bool hasSecondary)
        {
            var row = UiNodes.Item(box, "Buttons");
            UiNodes.Row(row, 16f, 0, TextAnchor.MiddleRight);
            draft.Show("_close", draft.CloseButton(row));
            UiPanelDraft.Compact(draft.Actions(row, ColorRole.InkSecondary, hasSecondary, false));
        }

        private static RectTransform CornerButton(RectTransform box)
        {
            var corner = UiNodes.At(box, "Corner", UiNodes.TopRight, Padding, 24f, 260f, 56f);
            UiNodes.Row(corner, 0f, 0, TextAnchor.MiddleRight);
            return corner;
        }

        private static RectTransform Column(UiKit kit, UiPanelDraft draft, string name, float x, float width, bool isCream)
        {
            var box = draft.Box(name, x, UiPanelDraft.Top, width, BodyHeight, isCream);
            // Long lists scroll instead of running over the footer.
            kit.Scroll(UiNodes.Fill(box, "Scroll", Padding, Padding, 14f, Padding), out var content);
            UiNodes.Column(content, 14f);
            return content;
        }

        /// <summary>Before → after of an upgrade that changes how the tool looks.</summary>
        private static void UpgradePair(UiKit kit, UiPanelDraft draft, RectTransform content)
        {
            var pair = UiNodes.Item(content, "Pair", height: 200f);
            UiNodes.Row(pair, 24f, 0, TextAnchor.MiddleCenter);
            draft.Show("_detailPair", pair.gameObject);
            draft.Show("_detailBefore", Tier(kit, pair, "Before", "ui.workshop.tier-1"));
            kit.WriteKey(UiNodes.Item(pair, "Arrow", 60f, 60f), "ui.workshop.tier-arrow", TextStyle.Title, ColorRole.Ink, TextAnchor.MiddleCenter, false);
            draft.Show("_detailAfter", Tier(kit, pair, "After", "ui.workshop.tier-2"));
        }

        private static Image Tier(UiKit kit, RectTransform pair, string name, string textKey)
        {
            var column = UiNodes.Item(pair, name, 260f, 200f);
            var picture = kit.Picture(UiNodes.Fill(column, "Picture", bottom: 38f));
            kit.WriteKey(UiNodes.At(column, "Tier", UiNodes.Bottom, 0f, 0f, 260f, 34f), textKey, TextStyle.Small, ColorRole.InkSecondary, TextAnchor.MiddleCenter, false);
            return picture;
        }

        private static void Detail(UiKit kit, UiPanelDraft draft, float x, float width, float height, string lineWidget, bool hasPair = false,
            bool hasPicture = false)
        {
            var box = draft.Box("Detail", x, UiPanelDraft.Top, width, height, true);
            kit.Scroll(UiNodes.Fill(box, "Scroll", Padding, Padding, 14f, Padding), out var content);
            UiNodes.Column(content, 12f);
            draft.Show("_detailIcon", kit.Picture(UiNodes.Item(content, "Icon", height: 160f)));
            if (hasPicture)
            {
                draft.Show("_picture", kit.Picture(UiNodes.Item(content, "Picture", height: 460f)));
            }
            if (hasPair)
            {
                UpgradePair(kit, draft, content);
            }
            draft.Show("_detailTitle", kit.Write(UiNodes.Item(content, "Title"), TextStyle.Heading, ColorRole.Ink));
            draft.Show("_detailBody", kit.Write(UiNodes.Item(content, "Body"), TextStyle.Body, ColorRole.Ink));
            draft.Show("_linesTitle", kit.Write(UiNodes.Item(content, "LinesTitle"), TextStyle.Strong, ColorRole.InkSecondary));
            draft.Show("_lines", draft.FlowList(content, "Lines", lineWidget));
            draft.Show("_note", kit.Write(UiNodes.Item(content, "Note"), TextStyle.Strong, ColorRole.Ink));
        }
    }
}

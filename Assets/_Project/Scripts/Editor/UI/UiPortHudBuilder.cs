using System.Collections.Generic;
using Novent.UI;
using Novent.UI.Hud;
using Novent.UI.Port;
using Novent.UI.Theme;
using Novent.UI.Widgets;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.Editor.UI
{
    /// <summary>The HUD of the trading hour.</summary>
    internal static class UiPortHudBuilder
    {
        private const string DockCardWidget = "DockCard";
        private const string MenuRowWidget = "PortMenuRow";
        private const string QueueItemWidget = "PortQueueItem";
        private const float LeftColumn = 96f;
        private const float EdgeOffset = 54f;

        public static void Build(UiKit kit)
        {
            kit.SaveWidget(BuildDockCard(kit));
            kit.SaveWidget(BuildMenuRow(kit));
            kit.SaveWidget(BuildQueueItem(kit));
            var draft = UiPanelDraft.StartOverlay<PortHudPanel>(kit, PanelLayer.Hud);
            var parts = new List<Object>();
            UiHudBuilder.Prompts(kit, UiHudBuilder.Part<PromptPart>(kit, draft, parts, "Prompts"));
            Clock(kit, UiHudBuilder.Part<PortClockPart>(kit, draft, parts, "Clock"));
            Tally(kit, UiHudBuilder.Part<PortTallyPart>(kit, draft, parts, "Tally"));
            Docks(kit, UiHudBuilder.Part<DocksPart>(kit, draft, parts, "Docks"));
            Menu(kit, UiHudBuilder.Part<PortMenuPart>(kit, draft, parts, "Menu"));
            Fabricator(kit, UiHudBuilder.Part<FabricatorPart>(kit, draft, parts, "Fabricator"));
            Hand(kit, UiHudBuilder.Part<PortHandPart>(kit, draft, parts, "Hand"));
            Board(kit, UiHudBuilder.Part<PortBoardPart>(kit, draft, parts, "Board"));
            UiHudBuilder.Finish(draft, parts);
        }

        private static void Clock(UiKit kit, RectTransform part)
        {
            var column = UiNodes.At(part, "Column", UiNodes.TopLeft, LeftColumn, EdgeOffset, 192f, 64f);
            kit.Paint(column, "PanelSub_Small", ColorRole.HudBack);
            UiNodes.Column(column, 2f, 12);
            UiNodes.Hug(column, true, true);
            UiHudBuilder.Fill(part,
                "_time", kit.Write(UiNodes.Item(column, "Time"), TextStyle.Heading, ColorRole.Text, TextAnchor.MiddleLeft, false),
                "_closed", kit.Write(UiNodes.Item(column, "Closed"), TextStyle.Strong, ColorRole.Warning));
        }

        private static void Tally(UiKit kit, RectTransform part)
        {
            var column = UiNodes.At(part, "Balance", UiNodes.TopRight, LeftColumn, EdgeOffset, 124f, 64f);
            kit.Paint(column, "PanelSub_Small", ColorRole.HudBack);
            UiNodes.Row(column, 20f, 12, TextAnchor.MiddleRight);
            UiNodes.Hug(column, true, true);
            UiHudBuilder.Fill(part,
                "_gain", kit.Write(UiNodes.Item(column, "Gain"), TextStyle.Strong, ColorRole.Good, TextAnchor.MiddleRight, false),
                "_waiting", kit.Write(UiNodes.Item(column, "Waiting"), TextStyle.Strong, ColorRole.Warning, TextAnchor.MiddleRight, false),
                "_tally", kit.Write(UiNodes.Item(column, "Tally"), TextStyle.Heading, ColorRole.Text, TextAnchor.MiddleRight, false));
        }

        private static void Docks(UiKit kit, RectTransform part)
        {
            const int maxDocks = 4;
            var bubbles = new List<Object>();
            for (var i = 0; i < maxDocks; i++)
            {
                var bubble = UiNodes.At(part, "Bubble" + (i + 1), UiNodes.Center, 0f, 0f, 240f, 132f);
                bubble.pivot = UiNodes.TopLeft;
                var picture = bubble.gameObject.AddComponent<RawImage>();
                picture.raycastTarget = false;
                bubbles.Add(picture);
            }
            var cards = new List<Object>();
            for (var i = 0; i < maxDocks; i++)
            {
                cards.Add(kit.Add<DockCard>(part, DockCardWidget, "Dock" + (i + 1)));
            }
            UiHudBuilder.Fill(part, "_cards", cards, "_bubbles", bubbles);
        }

        private static RectTransform BuildDockCard(UiKit kit)
        {
            var root = UiNodes.Root(DockCardWidget, 300f, 144f);
            UiNodes.Column(root, 8f);
            var orderPanel = UiNodes.Item(root, "Order Panel");
            kit.Paint(orderPanel, "PanelSub_Small", ColorRole.HudBack);
            UiNodes.Column(orderPanel, 4f, 12);
            var dock = kit.Write(UiNodes.Item(orderPanel, "Dock"), TextStyle.Small, ColorRole.TextSecondary, TextAnchor.MiddleLeft, false);
            var order = UiNodes.Item(orderPanel, "Order");
            UiNodes.Row(order, 10f);
            var icon = kit.Picture(UiNodes.Item(order, "Icon", 68f, 68f));
            var product = kit.Write(UiNodes.Item(order, "Product", grows: true), TextStyle.Strong, ColorRole.Text, TextAnchor.MiddleLeft);
            var patience = kit.Add<UiGauge>(orderPanel, UiWidgetBuilder.PatienceBar, "Patience");
            UiNodes.Size((RectTransform)patience.transform, 0f, 28f);
            var service = UiNodes.Item(root, "Service");
            kit.Paint(service, "PanelSub_Small", ColorRole.HudBack);
            UiNodes.Column(service, 4f, 12);
            var line = UiNodes.Item(service, "Line");
            UiNodes.Row(line, 10f);
            var title = kit.Write(UiNodes.Item(line, "Title", grows: true), TextStyle.Small, ColorRole.Text, TextAnchor.MiddleLeft, false);
            var pay = kit.Write(UiNodes.Item(line, "Pay"), TextStyle.Small, ColorRole.Good, TextAnchor.MiddleRight, false);
            var status = kit.Write(UiNodes.Item(service, "Status"), TextStyle.Small, ColorRole.TextSecondary, TextAnchor.MiddleLeft, false);
            var servicePatience = kit.Add<UiGauge>(service, UiWidgetBuilder.PatienceBar, "Patience");
            UiNodes.Size((RectTransform)servicePatience.transform, 160f, 30f);
            var progress = UiHudBuilder.SlimBar(kit, UiNodes.Item(service, "Progress", height: 14f), ColorRole.Accent);
            UiFields.Set(root.gameObject.AddComponent<DockCard>(),
                "_theme", kit.Theme, "_orderPanel", orderPanel, "_dock", dock, "_icon", icon, "_product", product, "_patience", patience,
                "_service", service, "_serviceTitle", title, "_servicePay", pay, "_serviceStatus", status,
                "_servicePatience", servicePatience, "_serviceProgress", progress);
            return root;
        }

        private static void Menu(UiKit kit, RectTransform part)
        {
            var box = UiNodes.At(part, "Box", UiNodes.BottomLeft, LeftColumn, EdgeOffset, 326f, 240f);
            kit.Paint(box, "PanelSub_Small", ColorRole.HudBack);
            UiNodes.Column(box, 6f, 18, TextAnchor.LowerLeft);
            UiNodes.Hug(box, false, true);
            var rows = UiNodes.Item(box, "Rows");
            UiNodes.Column(rows, 2f);
            UiHudBuilder.Fill(part, "_list", kit.List(rows, MenuRowWidget));
        }

        private static RectTransform BuildMenuRow(UiKit kit)
        {
            var row = UiNodes.Root(MenuRowWidget, 258f, 64f);
            UiNodes.Size(row, 0f, 64f);
            UiNodes.Row(row, 8f);
            var icon = kit.Picture(UiNodes.Item(row, "Icon", 56f, 56f));
            var names = UiNodes.Item(row, "Names", grows: true);
            UiNodes.Column(names, 0f);
            var title = kit.Write(UiNodes.Item(names, "Title"), TextStyle.Body, ColorRole.Text, TextAnchor.MiddleLeft);
            var subtitle = kit.Write(UiNodes.Item(names, "Subtitle"), TextStyle.Small, ColorRole.TextSecondary);
            var amount = kit.Write(UiNodes.Item(row, "Amount", 62f), TextStyle.Strong, ColorRole.Text,
                TextAnchor.MiddleRight, false);
            UiFields.Set(row.gameObject.AddComponent<UiItem>(), "_theme", kit.Theme, "_icon", icon, "_title", title,
                "_subtitle", subtitle, "_value", amount, "_group", row.gameObject.AddComponent<CanvasGroup>());
            return row;
        }

        private static RectTransform BuildQueueItem(UiKit kit)
        {
            var icon = UiNodes.Root(QueueItemWidget, 32f, 32f);
            UiNodes.Size(icon, 32f, 32f);
            var picture = kit.Picture(UiNodes.Fill(icon, "Product"));
            UiFields.Set(icon.gameObject.AddComponent<UiItem>(), "_theme", kit.Theme, "_icon", picture);
            return icon;
        }

        private static void Fabricator(UiKit kit, RectTransform part)
        {
            var box = UiNodes.At(part, "Box", UiNodes.BottomLeft, 480f, EdgeOffset, 314f, 188f);
            kit.Paint(box, "PanelSub_Small", ColorRole.HudBack);
            UiNodes.Column(box, 4f, 16, TextAnchor.UpperLeft);
            UiNodes.Hug(box, false, true);
            var header = UiNodes.Item(box, "Header");
            UiNodes.Row(header, 6f);
            kit.WriteKey(UiNodes.Item(header, "Title", grows: true), "ui.port.fabricator", TextStyle.Strong, ColorRole.Text);
            var state = kit.Write(UiNodes.Item(header, "State"), TextStyle.Small, ColorRole.Text, TextAnchor.MiddleRight, false);
            var jobRow = UiNodes.Item(box, "Job", height: 40f);
            UiNodes.Row(jobRow, 12f);
            var product = kit.Picture(UiNodes.Item(jobRow, "Product", 40f, 40f));
            var job = UiHudBuilder.SlimBar(kit, UiNodes.Item(jobRow, "Progress", height: 14f, grows: true), ColorRole.Text);
            var heat = Gauge(kit, box, "Heat", "ui.port.heat");
            var waste = Gauge(kit, box, "Waste", "ui.port.waste");
            var queueRow = UiNodes.Item(box, "Queue", height: 32f);
            UiNodes.Row(queueRow, 4f);
            kit.WriteKey(UiNodes.Item(queueRow, "Title", 92f), "ui.port.queue", TextStyle.Small, ColorRole.Text);
            var icons = UiNodes.Item(queueRow, "Icons", grows: true);
            UiNodes.Row(icons, 2f);
            var queue = kit.List(icons, QueueItemWidget);
            var more = kit.Write(UiNodes.Item(queueRow, "More"), TextStyle.Small, ColorRole.Text, TextAnchor.MiddleRight, false);
            UiHudBuilder.Fill(part, "_state", state, "_job", job, "_jobRow", jobRow, "_jobProduct", product,
                "_queue", queue, "_queueMore", more, "_heat", heat, "_waste", waste);
            Dial(kit, part);
        }

        // Over the machine itself: the ring runs round the product while it is made.
        private static void Dial(UiKit kit, RectTransform part)
        {
            var dial = UiNodes.At(part, "Dial", UiNodes.Center, 0f, 0f, 88f, 90f);
            kit.Paint(dial, "MachineDial", ColorRole.HudBack);
            var ring = UiNodes.Fill(dial, "Ring");
            var fill = kit.PaintFill(ring, "MachineDial_Ring_Good", ColorRole.Good, Image.FillMethod.Radial360);
            var product = kit.Picture(UiNodes.At(dial, "Product", UiNodes.Center, 0f, 1f, 44f, 44f));
            var gauge = UiFields.Set(dial.gameObject.AddComponent<UiGauge>(), "_fill", fill, "_fillSkin", ring.GetComponent<ThemedImage>());
            var blocked = UiNodes.At(part, "Blocked", UiNodes.Center, 0f, 0f, 40f, 40f);
            kit.Paint(blocked, "Badge_Warning", ColorRole.Clear);
            dial.gameObject.SetActive(false);
            blocked.gameObject.SetActive(false);
            UiHudBuilder.Fill(part, "_dialArea", part, "_dial", gauge, "_dialProduct", product, "_dialTheme", kit.Theme, "_blockedBadge", blocked);
        }

        private static UiGauge Gauge(UiKit kit, Transform parent, string name, string labelKey)
        {
            var row = UiNodes.Item(parent, name, height: 28f);
            UiNodes.Row(row, 8f);
            kit.WriteKey(UiNodes.Item(row, "Title", 98f), labelKey, TextStyle.Small, ColorRole.Text);
            var bar = UiNodes.Item(row, "Bar", 68f, 14f);
            kit.Paint(bar, null, ColorRole.Border);
            var fill = UiNodes.Fill(bar, "Fill");
            var image = kit.PaintFill(fill, null, ColorRole.Text, Image.FillMethod.Horizontal);
            var threshold = UiNodes.At(bar, "Warning", UiNodes.Center, 0f, 0f, 3f, 20f);
            kit.Paint(threshold, null, ColorRole.TextSecondary);
            var value = kit.Write(UiNodes.Item(row, "Value", grows: true), TextStyle.Small, ColorRole.Text,
                TextAnchor.MiddleRight, false);
            return UiFields.Set(row.gameObject.AddComponent<UiGauge>(), "_fill", image,
                "_fillSkin", fill.GetComponent<ThemedImage>(), "_threshold", threshold, "_value", value);
        }

        private static void Board(UiKit kit, RectTransform part)
        {
            const int modules = 6;
            var box = UiNodes.At(part, "Box", UiNodes.Center, 0f, 0f, 640f, 330f);
            kit.Paint(box, "PanelSub_Small", ColorRole.HudBack, takesClicks: true);
            UiNodes.Column(box, 14f, 24);
            var head = UiNodes.Item(box, "Head");
            UiNodes.Row(head, 12f);
            kit.WriteKey(UiNodes.Item(head, "Title", grows: true), "ui.port.board.title", TextStyle.Strong, ColorRole.Text, TextAnchor.MiddleLeft, false);
            var grid = UiNodes.Item(box, "Modules", height: 188f);
            UiNodes.Grid(grid, new Vector2(188f, 88f), new Vector2(14f, 12f));
            var buttons = new List<Object>();
            for (var i = 1; i <= modules; i++)
            {
                buttons.Add(Module(kit, grid, i));
            }
            var footer = kit.Write(UiNodes.Item(box, "Footer"), TextStyle.Small, ColorRole.TextSecondary, TextAnchor.MiddleCenter);
            UiHudBuilder.Fill(part, "_board", box, "_footer", footer, "_modules", buttons);
            box.gameObject.SetActive(false);
        }

        private static ModuleButton Module(UiKit kit, Transform parent, int number)
        {
            var root = UiNodes.At(parent, "Module" + number, UiNodes.TopLeft, 0f, 0f, 188f, 88f);
            var frame = kit.Paint(root, null, ColorRole.Background, takesClicks: true);
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = frame.GetComponent<Image>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var key = kit.Write(UiNodes.At(root, "Key", UiNodes.TopLeft, 10f, 6f, 40f, 30f), TextStyle.Strong, ColorRole.Text);
            key.Set(number.ToString());
            var wave = UiNodes.At(root, "Wave", UiNodes.Center, 0f, -4f, 144f, 54f).gameObject.AddComponent<SignalWave>();
            wave.raycastTarget = false;
            return UiFields.Set(root.gameObject.AddComponent<ModuleButton>(), "_theme", kit.Theme, "_wave", wave, "_number", number);
        }

        private static void Hand(UiKit kit, RectTransform part)
        {
            var column = UiNodes.At(part, "Column", UiNodes.Bottom, 350f, EdgeOffset, 900f, 130f);
            UiNodes.Column(column, 8f, 0, TextAnchor.LowerCenter, false);
            UiHudBuilder.Fill(part,
                "_advice", kit.Add<UiToast>(column, UiWidgetBuilder.Toast, "Advice"),
                "_hand", kit.Add<UiToast>(column, UiWidgetBuilder.Toast, "Hand"));
        }
    }
}

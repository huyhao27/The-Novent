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
        private const float LeftColumn = 58f;
        private const float EdgeOffset = 32f;

        public static void Build(UiKit kit)
        {
            kit.SaveWidget(BuildDockCard(kit));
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
            var column = UiNodes.At(part, "Column", UiNodes.TopLeft, LeftColumn, 32f, 420f, 100f);
            UiNodes.Column(column, 2f);
            UiHudBuilder.Fill(part,
                "_time", kit.Write(UiNodes.Item(column, "Time"), TextStyle.Title, ColorRole.Text),
                "_closed", kit.Write(UiNodes.Item(column, "Closed"), TextStyle.Strong, ColorRole.Warning));
        }

        private static void Tally(UiKit kit, RectTransform part)
        {
            var column = UiNodes.At(part, "Column", UiNodes.TopRight, LeftColumn, 32f, 420f, 130f);
            UiNodes.Column(column, 2f);
            UiHudBuilder.Fill(part,
                "_tally", kit.Write(UiNodes.Item(column, "Tally"), TextStyle.Title, ColorRole.Text, TextAnchor.MiddleRight),
                "_reputation", kit.Write(UiNodes.Item(column, "Reputation"), TextStyle.Small, ColorRole.TextSecondary, TextAnchor.MiddleRight),
                "_gain", kit.Write(UiNodes.Item(column, "Gain"), TextStyle.Strong, ColorRole.Good, TextAnchor.MiddleRight),
                "_waiting", kit.Write(UiNodes.Item(column, "Waiting"), TextStyle.Strong, ColorRole.Warning, TextAnchor.MiddleRight));
        }

        private static void Docks(UiKit kit, RectTransform part)
        {
            const int maxDocks = 4;
            var column = UiNodes.At(part, "Cards", UiNodes.TopRight, LeftColumn, 180f, 320f, 760f);
            UiNodes.Column(column, 14f);
            var cards = new List<Object>();
            for (var i = 0; i < maxDocks; i++)
            {
                cards.Add(kit.Add<DockCard>(column, DockCardWidget, "Dock" + (i + 1)));
            }
            UiHudBuilder.Fill(part, "_cards", cards);
        }

        private static RectTransform BuildDockCard(UiKit kit)
        {
            var root = UiNodes.Root(DockCardWidget, 320f, 150f);
            kit.Paint(root, "PanelSub_Small", ColorRole.HudBack);
            UiNodes.Column(root, 6f, 18);
            var dock = kit.Write(UiNodes.Item(root, "Dock"), TextStyle.Small, ColorRole.TextSecondary, TextAnchor.MiddleLeft, false);
            var order = UiNodes.Item(root, "Order");
            UiNodes.Row(order, 10f);
            var icon = kit.Picture(UiNodes.Item(order, "Icon", 48f, 48f));
            var product = kit.Write(UiNodes.Item(order, "Product", grows: true), TextStyle.Strong, ColorRole.Text, TextAnchor.MiddleLeft);
            var patience = kit.Add<UiGauge>(root, UiWidgetBuilder.PatienceBar, "Patience");
            UiNodes.Size((RectTransform)patience.transform, 160f, 30f);
            var service = UiNodes.Item(root, "Service");
            UiNodes.Column(service, 4f);
            var line = UiNodes.Item(service, "Line");
            UiNodes.Row(line, 10f);
            var title = kit.Write(UiNodes.Item(line, "Title", grows: true), TextStyle.Small, ColorRole.Text, TextAnchor.MiddleLeft, false);
            var pay = kit.Write(UiNodes.Item(line, "Pay"), TextStyle.Small, ColorRole.Good, TextAnchor.MiddleRight, false);
            var status = kit.Write(UiNodes.Item(service, "Status"), TextStyle.Small, ColorRole.TextSecondary, TextAnchor.MiddleLeft, false);
            var servicePatience = kit.Add<UiGauge>(service, UiWidgetBuilder.PatienceBar, "Patience");
            UiNodes.Size((RectTransform)servicePatience.transform, 160f, 30f);
            var progress = UiHudBuilder.SlimBar(kit, UiNodes.Item(service, "Progress", height: 14f), ColorRole.Accent);
            UiFields.Set(root.gameObject.AddComponent<DockCard>(),
                "_theme", kit.Theme, "_dock", dock, "_icon", icon, "_product", product, "_patience", patience,
                "_service", service, "_serviceTitle", title, "_servicePay", pay, "_serviceStatus", status,
                "_servicePatience", servicePatience, "_serviceProgress", progress);
            return root;
        }

        private static void Menu(UiKit kit, RectTransform part)
        {
            var box = UiNodes.At(part, "Box", UiNodes.BottomLeft, LeftColumn, EdgeOffset, 380f, 300f);
            kit.Paint(box, "PanelSub_Small", ColorRole.HudBack);
            UiNodes.Column(box, 6f, 18, TextAnchor.LowerLeft);
            UiNodes.Hug(box, false, true);
            kit.WriteKey(UiNodes.Item(box, "Title"), "ui.port.menu", TextStyle.Strong, ColorRole.Text);
            var rows = UiNodes.Item(box, "Rows");
            UiNodes.Column(rows, 2f);
            UiHudBuilder.Fill(part, "_list", kit.List(rows, UiItemBuilder.LineOnNavy));
        }

        private static void Fabricator(UiKit kit, RectTransform part)
        {
            var box = UiNodes.At(part, "Box", UiNodes.BottomLeft, LeftColumn + 396f, EdgeOffset, 580f, 220f);
            kit.Paint(box, "PanelSub_Small", ColorRole.HudBack);
            UiNodes.Row(box, 44f, 20, TextAnchor.UpperLeft);
            UiNodes.Hug(box, false, true);
            var left = UiNodes.Item(box, "Work", grows: true);
            UiNodes.Column(left, 8f);
            kit.WriteKey(UiNodes.Item(left, "Title"), "ui.port.fabricator", TextStyle.Strong, ColorRole.Text);
            var state = kit.Write(UiNodes.Item(left, "State"), TextStyle.Body, ColorRole.Text);
            var job = UiHudBuilder.SlimBar(kit, UiNodes.Item(left, "Job", height: 14f), ColorRole.Accent);
            // Side by side: a taller card would cover the machines at the bottom of the room.
            var lists = UiNodes.Item(left, "Lists");
            UiNodes.Row(lists, 12f, 0, TextAnchor.UpperLeft);
            var queue = IconColumn(kit, lists, "Queue", "ui.port.queue");
            var counter = IconColumn(kit, lists, "Counter", "ui.port.counter");
            var stash = kit.Write(UiNodes.Item(left, "Stash"), TextStyle.Small, ColorRole.TextSecondary);
            UiHudBuilder.Fill(part, "_state", state, "_job", job, "_queue", queue, "_counter", counter, "_stash", stash,
                "_heat", Gauge(kit, box, "Heat", "Icon_Heat"), "_waste", Gauge(kit, box, "Waste", "Icon_Waste"));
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

        private static UiItemList IconColumn(UiKit kit, Transform parent, string name, string titleKey)
        {
            var column = UiNodes.Item(parent, name, grows: true);
            UiNodes.Column(column, 4f);
            kit.WriteKey(UiNodes.Item(column, "Title"), titleKey, TextStyle.Small, ColorRole.TextSecondary);
            return Icons(kit, column, "Icons");
        }

        private static UiItemList Icons(UiKit kit, Transform parent, string name)
        {
            var row = UiNodes.Item(parent, name, height: UiItemBuilder.SmallSlotSize.y);
            UiNodes.Row(row, 6f);
            return kit.List(row, UiItemBuilder.SmallSlot);
        }

        private static UiGauge Gauge(UiKit kit, Transform parent, string name, string icon)
        {
            var gauge = kit.Add<UiGauge>(parent, UiWidgetBuilder.VerticalGauge, name);
            UiNodes.Size((RectTransform)gauge.transform, 48f, 150f);
            kit.Paint(UiNodes.At(gauge.transform, "Icon", UiNodes.Top, 0f, -2f, 30f, 30f), icon, ColorRole.Clear);
            return gauge;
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
            var column = UiNodes.At(part, "Column", UiNodes.Bottom, 0f, 356f, 900f, 130f);
            UiNodes.Column(column, 8f, 0, TextAnchor.LowerCenter, false);
            UiHudBuilder.Fill(part,
                "_advice", kit.Add<UiToast>(column, UiWidgetBuilder.Toast, "Advice"),
                "_hand", kit.Add<UiToast>(column, UiWidgetBuilder.Toast, "Hand"));
        }
    }
}

using System.Collections.Generic;
using Novent.UI;
using Novent.UI.Hints;
using Novent.UI.Hud;
using Novent.UI.Map;
using Novent.UI.Theme;
using Novent.UI.Widgets;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.Editor.UI
{
    /// <summary>The HUDs outside and in the station, the map, and what lies over every screen.</summary>
    internal static class UiHudBuilder
    {
        public const float SideMargin = 96f;
        public const float EdgeMargin = 54f;

        public static void Build(UiKit kit)
        {
            TripHud(kit);
            StationHud(kit);
            WorldMap(kit);
            Hints(kit);
            Toasts(kit);
            DayCard(kit);
            PhaseBanner(kit);
        }

        /// <summary>A HUD part on its own object that covers the screen, so its elements can sit anywhere.</summary>
        public static RectTransform Part<T>(UiKit kit, UiPanelDraft draft, List<Object> parts, string name) where T : HudPart
        {
            var rect = UiNodes.Fill(draft.Root, name);
            parts.Add(UiFields.Set(rect.gameObject.AddComponent<T>(), "_config", kit.Hud));
            return rect;
        }

        public static void Fill(RectTransform part, params object[] fields)
        {
            UiFields.Set(part.GetComponent<HudPart>(), fields);
        }

        public static void Finish(UiPanelDraft draft, List<Object> parts)
        {
            UiFields.Set(draft.Root.GetComponent<HudPanel>(), "_parts", parts);
            draft.Save();
        }

        private static void TripHud(UiKit kit)
        {
            var draft = UiPanelDraft.StartOverlay<TripHudPanel>(kit, PanelLayer.Hud);
            var parts = new List<Object>();
            // The first one lies lowest.
            Compass(kit, Part<CompassPart>(kit, draft, parts, "Compass"));
            Target(kit, Part<TargetPart>(kit, draft, parts, "Target"));
            Prompts(kit, Part<PromptPart>(kit, draft, parts, "Prompts"));
            Oxygen(kit, Part<OxygenPart>(kit, draft, parts, "Oxygen"));
            Cargo(kit, Part<CargoPart>(kit, draft, parts, "Cargo"));
            Dash(kit, Part<DashPart>(kit, draft, parts, "Dash"));
            Belt(kit, Part<BeltPart>(kit, draft, parts, "Belt"));
            Minimap(kit, Part<MinimapPart>(kit, draft, parts, "Minimap"));
            Objective(kit, Part<ObjectivePart>(kit, draft, parts, "Objective"), 290f, false);
            Zone(kit, Part<ZonePart>(kit, draft, parts, "Zone"));
            Boss(kit, Part<BossPart>(kit, draft, parts, "Boss"));
            Pickups(kit, Part<PickupPart>(kit, draft, parts, "Pickups"));
            Crew(kit, Part<CrewPart>(kit, draft, parts, "Crew"));
            Finish(draft, parts);
        }

        private static void StationHud(UiKit kit)
        {
            var draft = UiPanelDraft.StartOverlay<StationHudPanel>(kit, PanelLayer.Hud);
            var parts = new List<Object>();
            Prompts(kit, Part<PromptPart>(kit, draft, parts, "Prompts"));
            StationInfo(kit, Part<StationInfoPart>(kit, draft, parts, "Info"));
            Objective(kit, Part<ObjectivePart>(kit, draft, parts, "Objective"), 100f, true);
            Finish(draft, parts);
        }

        private static void Compass(UiKit kit, RectTransform part)
        {
            const int maxBeacons = 4;
            // The Oxy column and the bag stand at the lower left; arrows stop beside them.
            var area = UiNodes.Fill(part, "Area", 140f, 0f, 0f, 200f);
            var home = Arrow(kit, area, "Home", "Map_Home");
            var beacons = new List<Object>();
            for (var i = 0; i < maxBeacons; i++)
            {
                beacons.Add(Arrow(kit, area, "Beacon" + (i + 1), "Map_Beacon_On"));
            }
            Fill(part, "_area", area, "_home", home, "_beacons", beacons);
        }

        private static EdgeArrow Arrow(UiKit kit, Transform parent, string name, string sprite)
        {
            var arrow = kit.Add<EdgeArrow>(parent, UiWidgetBuilder.EdgeArrow, name);
            var icon = arrow.transform.Find("Icon").GetComponent<ThemedImage>();
            UiFields.Set(icon, "_sprite", sprite);
            icon.Apply();
            arrow.gameObject.SetActive(false);
            return arrow;
        }

        private static void Target(UiKit kit, RectTransform part)
        {
            var root = UiNodes.At(part, "Root", UiNodes.Center, 0f, 0f, 96f, 96f);
            var ring = kit.Paint(UiNodes.Fill(root, "Ring"), UiTheme.RingSprite, ColorRole.Accent, true);
            var progress = RingGauge(kit, root, "Progress", 124f, ColorRole.Good);
            var grace = RingGauge(kit, root, "Grace", 148f, ColorRole.Danger);
            var label = kit.Write(UiNodes.At(root, "Label", UiNodes.Top, 0f, -52f, 460f, 32f), TextStyle.Strong, ColorRole.Text, TextAnchor.MiddleCenter);
            var health = SlimBar(kit, UiNodes.At(root, "Health", UiNodes.Bottom, 0f, -40f, 120f, 10f), ColorRole.Danger);
            Fill(part, "_area", part, "_root", root, "_ring", ring, "_progress", progress, "_grace", grace, "_label", label, "_health", health);
            root.gameObject.SetActive(false);
        }

        private static UiGauge RingGauge(UiKit kit, Transform parent, string name, float size, ColorRole color)
        {
            var rect = UiNodes.At(parent, name, UiNodes.Center, 0f, 0f, size, size);
            var fill = kit.PaintFill(rect, UiTheme.RingSprite, color, Image.FillMethod.Radial360, true);
            return UiFields.Set(rect.gameObject.AddComponent<UiGauge>(), "_fill", fill);
        }

        /// <summary>A plain bar without frame art, for places too small for one.</summary>
        public static UiGauge SlimBar(UiKit kit, RectTransform rect, ColorRole color)
        {
            kit.Paint(rect, null, ColorRole.HudBack);
            var bar = UiNodes.Fill(rect, "Fill", 2f, 2f, 2f, 2f);
            var fill = kit.PaintFill(bar, null, color, Image.FillMethod.Horizontal);
            return UiFields.Set(rect.gameObject.AddComponent<UiGauge>(), "_fill", fill, "_fillSkin", bar.GetComponent<ThemedImage>());
        }

        public static void Prompts(UiKit kit, RectTransform part)
        {
            const int maxPrompts = 4;
            var stack = UiNodes.At(part, "Stack", UiNodes.Bottom, 0f, 0f, 320f, 60f);
            // Centred so that the projected point is the middle of its lower edge.
            stack.anchorMin = stack.anchorMax = UiNodes.Center;
            UiNodes.Column(stack, 6f, 0, TextAnchor.LowerCenter, false);
            UiNodes.Hug(stack, true, true);
            var prompts = new List<Object>();
            for (var i = 0; i < maxPrompts; i++)
            {
                prompts.Add(kit.Add<UiPrompt>(stack, UiWidgetBuilder.Prompt, "Prompt" + (i + 1)));
            }
            stack.gameObject.SetActive(false);
            Fill(part, "_area", part, "_stack", stack, "_prompts", prompts);
        }

        private static void Oxygen(UiKit kit, RectTransform part)
        {
            const int steps = 20;
            var low = ScreenFrame(kit, part, "LowFrame", "Focus", ColorRole.Clear);
            var critical = ScreenFrame(kit, part, "CriticalFrame", "PanelWarning", ColorRole.Clear);
            // The warning frame's middle is painted; only its border may cover the game.
            critical.GetComponent<Image>().fillCenter = false;

            var column = UiNodes.At(part, "Column", UiNodes.BottomLeft, SideMargin, EdgeMargin, 112f, 398f);
            var frame = kit.Paint(column, "Oxygen_Frame_Enough", ColorRole.Background);
            // The window of the frame art.
            var window = UiNodes.At(column, "Fill", UiNodes.TopLeft, 24f, 39f, 40f, 320f);
            var fill = kit.PaintFill(window, "Oxygen_Fill_Enough", ColorRole.Oxygen, Image.FillMethod.Vertical);
            kit.Paint(UiNodes.At(column, "Glass", UiNodes.TopLeft, 24f, 39f, 40f, 320f), "Oxygen_Glass", ColorRole.Clear);
            var gauge = UiFields.Set(column.gameObject.AddComponent<UiGauge>(),
                "_fill", fill, "_fillSkin", window.GetComponent<ThemedImage>(), "_steps", steps);

            var texts = UiNodes.At(part, "Texts", UiNodes.BottomLeft, SideMargin + 124f, EdgeMargin + 96f, 420f, 220f);
            UiNodes.Column(texts, 4f, 0, TextAnchor.LowerLeft);
            var warning = kit.Write(UiNodes.Item(texts, "Warning"), TextStyle.Heading, ColorRole.Warning);
            var drain = kit.Write(UiNodes.Item(texts, "Drain"), TextStyle.Strong, ColorRole.Warning);
            var bottles = kit.Write(UiNodes.Item(texts, "Bottles"), TextStyle.Small, ColorRole.TextSecondary);
            var number = kit.Write(UiNodes.Item(texts, "Number"), TextStyle.Heading, ColorRole.Text);
            Fill(part, "_gauge", gauge, "_frame", frame, "_number", number, "_warning", warning, "_drain", drain,
                "_bottles", bottles, "_lowFrame", low, "_criticalFrame", critical);
        }

        private static CanvasGroup ScreenFrame(UiKit kit, RectTransform part, string name, string sprite, ColorRole color)
        {
            var rect = UiNodes.Fill(part, name, 16f, 16f, 16f, 16f);
            kit.Paint(rect, sprite, color);
            rect.gameObject.SetActive(false);
            return rect.gameObject.AddComponent<CanvasGroup>();
        }

        private static void Cargo(UiKit kit, RectTransform part)
        {
            var column = UiNodes.At(part, "Column", UiNodes.BottomLeft, SideMargin + 124f, EdgeMargin, 420f, 92f);
            UiNodes.Column(column, 4f, 0, TextAnchor.LowerLeft, false);
            var state = kit.Write(UiNodes.Item(column, "State"), TextStyle.Small, ColorRole.Warning, TextAnchor.MiddleLeft, false);
            var weight = kit.Write(UiNodes.Item(column, "Weight"), TextStyle.Strong, ColorRole.Text, TextAnchor.MiddleLeft, false);
            var bar = kit.Add<UiGauge>(column, UiWidgetBuilder.Bar, "Bar");
            UiNodes.Size((RectTransform)bar.transform, 224f, 36f);
            Fill(part, "_weight", weight, "_bar", bar, "_state", state);
        }

        private static void Dash(UiKit kit, RectTransform part)
        {
            Fill(part, "_gauge", SlimBar(kit, UiNodes.At(part, "Bar", UiNodes.Bottom, 0f, EdgeMargin + 112f, 160f, 12f), ColorRole.Oxygen));
        }

        private static void Belt(UiKit kit, RectTransform part)
        {
            const int slotCount = 4;
            const float slotSize = 96f;
            const float gap = 16f;
            var row = UiNodes.At(part, "Slots", UiNodes.Bottom, 0f, EdgeMargin, slotCount * slotSize + (slotCount - 1) * gap, slotSize);
            UiNodes.Row(row, gap);
            var group = row.gameObject.AddComponent<CanvasGroup>();
            var slots = new List<Object>();
            for (var i = 0; i < slotCount; i++)
            {
                slots.Add(kit.Add<BeltSlot>(row, UiWidgetBuilder.BeltSlot, "Slot" + (i + 1)));
            }
            var toolName = kit.Write(UiNodes.At(part, "ToolName", UiNodes.Bottom, 0f, EdgeMargin + 130f, 600f, 32f), TextStyle.Strong, ColorRole.Text, TextAnchor.MiddleCenter);
            Fill(part, "_slots", slots, "_toolName", toolName, "_group", group);
        }

        private static void Minimap(UiKit kit, RectTransform part)
        {
            const float spanUnits = 60f;
            var frame = UiNodes.At(part, "Map", UiNodes.TopRight, SideMargin, EdgeMargin, 300f, 212f);
            var view = MapInside(kit, frame, 8f, UiWidgetBuilder.Marker, spanUnits);
            Fill(part, "_view", view);
        }

        /// <summary>Window, ground, markers and frame of a map.</summary>
        private static MapView MapInside(UiKit kit, RectTransform frame, float inset, string marker, float span)
        {
            var window = UiNodes.Fill(frame, "Window", inset, inset, inset, inset);
            kit.Paint(window, null, ColorRole.MapBack);
            window.gameObject.AddComponent<RectMask2D>();
            var content = UiNodes.At(window, "Content", UiNodes.Center, 0f, 0f, 0f, 0f);
            var ground = UiNodes.At(content, "Ground", UiNodes.Center, 0f, 0f, 0f, 0f).gameObject.AddComponent<MapGraphic>();
            ground.raycastTarget = false;
            var markers = UiNodes.At(content, "Markers", UiNodes.Center, 0f, 0f, 0f, 0f);
            kit.Paint(UiNodes.Fill(frame, "Border"), "PictureFrame", ColorRole.Clear);
            return UiFields.Set(frame.gameObject.AddComponent<MapView>(),
                "_theme", kit.Theme, "_window", window, "_content", content, "_ground", ground, "_markerParent", markers,
                "_markerPrefab", kit.Widget<MapMarker>(marker), "_playerPrefab", kit.Widget<MapMarker>(UiWidgetBuilder.PlayerMarker), "_span", span);
        }

        private static void Objective(UiKit kit, RectTransform part, float top, bool staysOpen)
        {
            var card = UiNodes.At(part, "Card", UiNodes.TopRight, staysOpen ? UiPanelDraft.Margin : SideMargin, top, staysOpen ? 520f : 300f, 100f);
            kit.Paint(card, "PanelSub_Small", ColorRole.HudBack);
            UiNodes.Column(card, 6f, 20);
            UiNodes.Hug(card, false, true);
            var objective = kit.Write(UiNodes.Item(card, "Objective"), TextStyle.Strong, ColorRole.Text);
            var hint = staysOpen ? kit.Write(UiNodes.Item(card, "Hint"), TextStyle.Small, ColorRole.TextSecondary) : null;
            Fill(part, "_card", card, "_objective", objective, "_hint", hint, "_staysOpen", staysOpen);
        }

        private static void Zone(UiKit kit, RectTransform part)
        {
            var name = kit.Write(UiNodes.At(part, "Name", UiNodes.Top, 0f, EdgeMargin, 900f, 60f), TextStyle.Title, ColorRole.Text, TextAnchor.MiddleCenter);
            Fill(part, "_name", name);
            name.gameObject.SetActive(false);
        }

        private static void Boss(UiKit kit, RectTransform part)
        {
            var root = UiNodes.At(part, "Root", UiNodes.Top, 0f, EdgeMargin + 64f, 720f, 110f);
            UiNodes.Column(root, 4f, 0, TextAnchor.UpperCenter);
            var name = kit.Write(UiNodes.Item(root, "Name"), TextStyle.Heading, ColorRole.Text, TextAnchor.MiddleCenter);
            var health = SlimBar(kit, UiNodes.Item(root, "Health", height: 20f), ColorRole.Danger);
            var hint = kit.Write(UiNodes.Item(root, "Hint"), TextStyle.Strong, ColorRole.Warning, TextAnchor.MiddleCenter);
            Fill(part, "_root", root, "_name", name, "_hint", hint, "_health", health);
            root.gameObject.SetActive(false);
        }

        private static void Pickups(UiKit kit, RectTransform part)
        {
            const int maxLines = 5;
            var column = UiNodes.At(part, "Lines", UiNodes.BottomRight, SideMargin, EdgeMargin, 460f, 320f);
            UiNodes.Column(column, 6f, 0, TextAnchor.LowerRight, false);
            Fill(part, "_lines", ToastLines(kit, column, maxLines));
        }

        private static List<Object> ToastLines(UiKit kit, Transform column, int count)
        {
            var lines = new List<Object>();
            for (var i = 0; i < count; i++)
            {
                var line = kit.Add<UiToast>(column, UiWidgetBuilder.Toast, "Line" + (i + 1));
                line.gameObject.SetActive(false);
                lines.Add(line);
            }
            return lines;
        }

        private static void Crew(UiKit kit, RectTransform part)
        {
            const int maxMates = 3;
            var column = UiNodes.At(part, "Mates", UiNodes.TopLeft, SideMargin, EdgeMargin, 240f, 160f);
            UiNodes.Column(column, 10f);
            var mates = new List<Object>();
            for (var i = 0; i < maxMates; i++)
            {
                var row = UiNodes.Item(column, "Mate" + (i + 1), height: 44f);
                var value = kit.Write(UiNodes.Fill(row, "Value", bottom: 14f), TextStyle.Small, ColorRole.Text, TextAnchor.MiddleLeft, false);
                var bar = UiNodes.At(row, "Bar", UiNodes.BottomLeft, 0f, 0f, 240f, 12f);
                kit.Paint(bar, null, ColorRole.HudBack);
                var fill = kit.PaintFill(UiNodes.Fill(bar, "Fill", 2f, 2f, 2f, 2f), null, ColorRole.Oxygen, Image.FillMethod.Horizontal);
                mates.Add(UiFields.Set(row.gameObject.AddComponent<UiGauge>(), "_fill", fill, "_value", value));
                row.gameObject.SetActive(false);
            }
            Fill(part, "_mates", mates);
        }

        private static void StationInfo(UiKit kit, RectTransform part)
        {
            // Room signs of the station pass behind the top line.
            var band = UiNodes.Fill(part, "Band");
            band.anchorMin = new Vector2(0f, 1f);
            band.offsetMin = new Vector2(0f, -100f);
            kit.Paint(band, null, ColorRole.HudBack);
            var left = UiNodes.At(part, "Left", UiNodes.TopLeft, UiPanelDraft.Margin, 28f, 900f, 56f);
            UiNodes.Row(left, 24f);
            kit.WriteKey(UiNodes.Item(left, "Station"), "ui.station.name", TextStyle.Heading, ColorRole.Text, TextAnchor.MiddleLeft, false);
            var day = kit.Write(UiNodes.Item(left, "Day"), TextStyle.Body, ColorRole.TextSecondary, TextAnchor.MiddleLeft, false);
            var right = UiNodes.At(part, "Right", UiNodes.TopRight, UiPanelDraft.Margin, 28f, 900f, 56f);
            UiNodes.Row(right, 20f, 0, TextAnchor.MiddleRight);
            var tally = kit.Write(UiNodes.Item(right, "Tally"), TextStyle.Strong, ColorRole.Text, TextAnchor.MiddleRight, false);
            KeyLabel(kit, right, "Notebook");
            KeyLabel(kit, right, "Storage");
            KeyLabel(kit, right, "Menu");
            Fill(part, "_day", day, "_tally", tally);
        }

        // Reminders, not buttons: in the station the mouse belongs to nothing on the HUD.
        private static void KeyLabel(UiKit kit, Transform parent, string id)
        {
            var row = UiNodes.Item(parent, id);
            UiNodes.Row(row, 8f);
            var key = UiWidgetBuilder.KeyCap(kit, row);
            UiFields.Set(key.gameObject.AddComponent<LocalizedText>(), "_key", KeyOf(id));
            kit.WriteKey(UiNodes.Item(row, "Name"), NameOf(id), TextStyle.Strong, ColorRole.Text, TextAnchor.MiddleLeft, false);
        }

        private static string KeyOf(string id)
        {
            return id switch
            {
                "Notebook" => "ui.key.Notebook",
                "Storage" => "ui.key.Cargo",
                _ => "ui.key.Cancel"
            };
        }

        private static string NameOf(string id)
        {
            return id switch
            {
                "Notebook" => "ui.station.notebook",
                "Storage" => "ui.station.storage",
                _ => "ui.station.menu"
            };
        }

        private static void WorldMap(UiKit kit)
        {
            var draft = UiPanelDraft.Start<WorldMapPanel>(kit, ColorRole.Background, pauses: false, takesInput: false);
            var frame = UiNodes.At(draft.Frame, "Map", UiNodes.TopLeft, UiPanelDraft.Margin, UiPanelDraft.Top, 1464f, 910f);
            var view = MapInside(kit, frame, 12f, UiWidgetBuilder.NamedMarker, 0f);
            kit.WriteKey(UiNodes.At(draft.Frame, "Title", UiNodes.TopLeft, UiPanelDraft.Margin, 26f, 900f, 60f), "ui.map.title", TextStyle.Title, ColorRole.Text, TextAnchor.MiddleLeft, false);
            var corner = UiNodes.At(draft.Frame, "HeaderRight", UiNodes.TopRight, UiPanelDraft.Margin, 28f, 700f, 56f);
            UiNodes.Row(corner, 0f, 0, TextAnchor.MiddleRight);
            var close = draft.CloseButton(corner, "ui.map.close", "ui.key.Map");
            var keys = UiNodes.At(draft.Frame, "Keys", UiNodes.BottomLeft, UiPanelDraft.Margin, 10f, 1464f, 40f);
            UiNodes.Row(keys, 10f, 0, TextAnchor.MiddleLeft);
            UiMenuBuilder.KeyHint(kit, keys, "ui.map.zoom", "ui.key.Wheel", "ui.key.Plus", "ui.key.Minus");
            UiMenuBuilder.KeyHint(kit, keys, "ui.map.drag", "ui.key.HoldLeft");
            UiMenuBuilder.KeyHint(kit, keys, "ui.map.whole", "ui.key.Zero");
            var side = draft.Box("Legend", 1540f, UiPanelDraft.Top, 322f, 910f, false);
            UiNodes.Column(side, 10f, 20);
            kit.WriteKey(UiNodes.Item(side, "Title"), "ui.map.legend", TextStyle.Heading, ColorRole.Text);
            var legend = draft.FlowList(side, "Items", UiItemBuilder.LineOnNavy);
            UiFields.Set(draft.Root.GetComponent<WorldMapPanel>(), "_config", kit.Hud, "_view", view, "_legend", legend, "_close", close,
                "_isFullScreen", true);
            draft.Save();
        }

        private static void Hints(UiKit kit)
        {
            var draft = UiPanelDraft.StartOverlay<HintPanel>(kit, PanelLayer.Overlay);
            var parts = new List<Object>();
            var part = Part<HintPart>(kit, draft, parts, "Hint");
            var ring = UiNodes.At(part, "Ring", UiNodes.Center, 0f, 0f, 150f, 150f);
            kit.Paint(ring, UiTheme.RingSprite, ColorRole.Good, true);
            var group = ring.gameObject.AddComponent<CanvasGroup>();
            var card = UiNodes.At(part, "Card", UiNodes.Bottom, 0f, 236f, 640f, 60f);
            kit.Paint(card, "NameTag", ColorRole.HudBack);
            UiNodes.Row(card, 0f, 0, TextAnchor.MiddleCenter).padding = new RectOffset(48, 48, 14, 14);
            UiNodes.Hug(card, true, true);
            var text = kit.Write(UiNodes.Item(card, "Text"), TextStyle.Strong, ColorRole.Text, TextAnchor.MiddleCenter, false);
            Fill(part, "_area", part, "_card", card, "_text", text, "_ring", group);
            card.gameObject.SetActive(false);
            ring.gameObject.SetActive(false);
            Finish(draft, parts);
        }

        private static void Toasts(UiKit kit)
        {
            const int maxToasts = 3;
            var draft = UiPanelDraft.StartOverlay<ToastPanel>(kit, PanelLayer.Overlay);
            var column = UiNodes.At(draft.Root, "Toasts", UiNodes.Top, 0f, 130f, 1000f, 220f);
            UiNodes.Column(column, 8f, 0, TextAnchor.UpperCenter, false);
            UiFields.Set(draft.Root.GetComponent<ToastPanel>(), "_config", kit.Hud, "_toasts", ToastLines(kit, column, maxToasts));
            draft.Save();
        }

        private static void DayCard(UiKit kit)
        {
            var draft = UiPanelDraft.Start<DayCardPanel>(kit, ColorRole.Clear, closesOnBack: false);
            var night = UiNodes.Fill(draft.Root, "Night");
            kit.Paint(night, null, ColorRole.Background, takesClicks: true);
            var anywhere = night.gameObject.AddComponent<Button>();
            anywhere.transition = Selectable.Transition.None;
            anywhere.navigation = new Navigation { mode = Navigation.Mode.None };
            // Bigger than any text style; scaled from outside, because the number itself is squeezed while it turns.
            var number = UiNodes.At(night, "Number", UiNodes.Center, 0f, 60f, 700f, 80f);
            number.localScale = Vector3.one * 1.7f;
            var day = kit.Write(UiNodes.Fill(number, "Day"), TextStyle.Number, ColorRole.Text, TextAnchor.MiddleCenter, false);
            var saved = kit.Write(UiNodes.At(night, "Saved", UiNodes.Center, 0f, -50f, 1200f, 44f), TextStyle.Heading, ColorRole.Text, TextAnchor.MiddleCenter, false);
            var goOn = kit.Write(UiNodes.At(night, "GoOn", UiNodes.Center, 0f, -100f, 1200f, 40f), TextStyle.Body, ColorRole.TextSecondary, TextAnchor.MiddleCenter, false);
            UiFields.Set(draft.Root.GetComponent<DayCardPanel>(),
                "_night", night.gameObject.AddComponent<CanvasGroup>(), "_day", day, "_saved", saved, "_goOn", goOn,
                "_anywhere", anywhere, "_firstSelected", anywhere);
            draft.Save();
        }

        private static void PhaseBanner(UiKit kit)
        {
            var draft = UiPanelDraft.Start<PhaseBannerPanel>(kit, ColorRole.Clear, closesOnBack: false);
            var band = UiNodes.Fill(draft.Root, "Band");
            band.anchorMin = new Vector2(0f, 0.5f);
            band.anchorMax = new Vector2(1f, 0.5f);
            band.sizeDelta = new Vector2(0f, 104f);
            kit.Paint(band, null, ColorRole.Background);
            var line = kit.Write(UiNodes.Fill(band, "Line"), TextStyle.Title, ColorRole.Text, TextAnchor.MiddleCenter, false);
            UiFields.Set(draft.Root.GetComponent<PhaseBannerPanel>(), "_line", line);
            draft.Save();
        }
    }
}

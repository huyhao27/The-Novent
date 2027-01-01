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
            // What the marks beside the flyer keep off.
            var taken = new List<Object>();
            foreach (var path in new[] { "Oxygen/Back", "Oxygen/Column", "Oxygen/Alerts", "Belt/Slots", "Minimap/Map", "Objective/Card" })
            {
                taken.Add(draft.Root.Find(path));
            }
            Fill((RectTransform)draft.Root.Find("Compass"), "_obstacles", taken);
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
            // Sizes of render/dau-ve.mjs: the arrow's picture is square and larger than the card on it.
            var marker = UiNodes.At(part, "Return", UiNodes.Center, 0f, 0f, 150f, 150f);
            var pointer = UiNodes.Fill(marker, "Pointer");
            var arrow = kit.Paint(pointer, "Return_Arrow_Orange", ColorRole.Clear);
            var icon = kit.Paint(UiNodes.At(marker, "Icon", UiNodes.Center, 0f, 0f, 92f, 92f), "Return_Gate_Orange", ColorRole.Clear);
            Fill(part, "_area", part, "_returnMarker", marker.gameObject.AddComponent<CanvasGroup>(), "_pointer", pointer,
                "_arrow", arrow, "_icon", icon);
            marker.gameObject.SetActive(false);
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
            var low = ScreenFrame(part, "LowFrame", 16f);
            DashedCorners(kit, low.transform);
            var critical = ScreenFrame(part, "CriticalFrame", 0f);
            StripedEdges(kit, critical.transform);

            // Numbers over a bright wreck need a ground.
            var back = UiNodes.At(part, "Back", UiNodes.BottomLeft, SideMargin + 104f, EdgeMargin - 14f, 270f, 236f);
            kit.Paint(back, null, ColorRole.HudBack);

            var column = UiNodes.At(part, "Column", UiNodes.BottomLeft, SideMargin, EdgeMargin, 112f, 398f);
            var frame = kit.Paint(column, "Oxygen_Frame_Enough", ColorRole.Background);
            // The window of the frame art.
            var window = UiNodes.At(column, "Fill", UiNodes.TopLeft, 24f, 39f, 40f, 320f);
            var fill = kit.PaintFill(window, "Oxygen_Fill_Enough", ColorRole.Oxygen, Image.FillMethod.Vertical);
            kit.Paint(UiNodes.At(column, "Glass", UiNodes.TopLeft, 24f, 39f, 40f, 320f), "Oxygen_Glass", ColorRole.Clear);
            var gauge = UiFields.Set(column.gameObject.AddComponent<UiGauge>(),
                "_fill", fill, "_fillSkin", window.GetComponent<ThemedImage>(), "_steps", steps);

            var flash = UiNodes.At(column, "Flash", UiNodes.TopLeft, 24f, 39f, 40f, 320f);
            kit.Paint(flash, null, ColorRole.White, true);
            var flashGroup = flash.gameObject.AddComponent<CanvasGroup>();
            flashGroup.alpha = 0f;

            var texts = UiNodes.At(part, "Texts", UiNodes.BottomLeft, SideMargin + 124f, EdgeMargin + 96f, 300f, 130f);
            UiNodes.Column(texts, 0f, 0, TextAnchor.LowerLeft);
            var number = kit.Write(UiNodes.Item(texts, "Number"), TextStyle.Number, ColorRole.Oxygen, TextAnchor.LowerLeft, false);
            var distance = kit.Write(UiNodes.Item(texts, "Distance"), TextStyle.Title, ColorRole.Text, TextAnchor.LowerLeft, false);

            var alerts = UiNodes.At(part, "Alerts", UiNodes.BottomLeft, SideMargin, EdgeMargin + 410f, 440f, 110f);
            UiNodes.Column(alerts, 10f, 0, TextAnchor.LowerLeft, false);
            var bottles = kit.Write(UiNodes.Item(alerts, "Bottles", 440f), TextStyle.Small, ColorRole.Text);
            var warning = Alert(kit, alerts, out var triangle, out var sign);
            Fill(part, "_gauge", gauge, "_frame", frame, "_number", number, "_warning", warning, "_drain", distance,
                "_bottles", bottles, "_lowFrame", low, "_criticalFrame", critical, "_warningTriangle", triangle, "_warningSign", sign, "_warningFlash", flashGroup);
        }

        // At half a tank only the sign shows; the words come with the low level.
        private static ThemedText Alert(UiKit kit, Transform parent, out CanvasGroup card, out CanvasGroup sign)
        {
            var rect = UiNodes.Item(parent, "Warning");
            kit.Paint(rect, "PanelSub_Small", ColorRole.HudBack);
            UiNodes.Row(rect, 12f, 14);
            UiNodes.Hug(rect, true, true);
            var picture = UiNodes.Item(rect, "Sign", 34f, 34f);
            kit.Paint(picture, "Badge_Warning", ColorRole.Clear);
            sign = picture.gameObject.AddComponent<CanvasGroup>();
            var text = kit.Write(UiNodes.Item(rect, "Text"), TextStyle.Button, ColorRole.Text, TextAnchor.MiddleLeft, false);
            card = rect.gameObject.AddComponent<CanvasGroup>();
            rect.gameObject.SetActive(false);
            return text;
        }

        private static CanvasGroup ScreenFrame(RectTransform part, string name, float inset)
        {
            var rect = UiNodes.Fill(part, name, inset, inset, inset, inset);
            rect.gameObject.SetActive(false);
            return rect.gameObject.AddComponent<CanvasGroup>();
        }

        private static void DashedCorners(UiKit kit, Transform parent)
        {
            const float width = 10f;
            foreach (var corner in new[] { UiNodes.TopLeft, UiNodes.TopRight, UiNodes.BottomLeft, UiNodes.BottomRight })
            {
                var node = UiNodes.At(parent, "Corner", corner, 0f, 0f, 0f, 0f);
                // Drawn for the upper left one and mirrored into the others.
                node.localScale = new Vector3(corner.x > 0.5f ? -1f : 1f, corner.y > 0.5f ? 1f : -1f, 1f);
                foreach (var isUpright in new[] { false, true })
                {
                    var line = UiNodes.At(node, isUpright ? "Down" : "Along", UiNodes.TopLeft, 0f, 0f, isUpright ? 180f : 320f, width);
                    if (isUpright)
                    {
                        line.localRotation = Quaternion.Euler(0f, 0f, -90f);
                        line.anchoredPosition = new Vector2(width, 0f);
                    }

                    kit.Paint(line, UiTheme.DashSprite, ColorRole.Warning, true);
                    line.GetComponent<Image>().type = Image.Type.Tiled;
                }
            }
        }

        private static void StripedEdges(UiKit kit, Transform parent)
        {
            const float width = 20f;
            var edges = new[] { ("Top", new Vector2(0f, 1f), Vector2.one), ("Bottom", Vector2.zero, new Vector2(1f, 0f)),
                ("Left", Vector2.zero, new Vector2(0f, 1f)), ("Right", new Vector2(1f, 0f), Vector2.one) };
            foreach (var (name, min, max) in edges)
            {
                var edge = UiNodes.Fill(parent, name);
                edge.anchorMin = min;
                edge.anchorMax = max;
                edge.pivot = (min + max) * 0.5f;
                edge.sizeDelta = min.x == max.x ? new Vector2(width, 0f) : new Vector2(0f, width);
                edge.anchoredPosition = Vector2.zero;
                kit.Paint(edge, null, ColorRole.HudBack);
                var stripes = UiNodes.Fill(edge, "Stripes");
                kit.Paint(stripes, UiTheme.StripeSprite, ColorRole.Danger, true);
                stripes.GetComponent<Image>().type = Image.Type.Tiled;
            }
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
            const float gap = 8f;
            var row = UiNodes.At(part, "Slots", UiNodes.Bottom, 0f, EdgeMargin, slotCount * slotSize + (slotCount - 1) * gap, slotSize);
            UiNodes.Row(row, gap);
            var slots = new List<Object>();
            for (var i = 0; i < slotCount; i++)
            {
                slots.Add(kit.Add<BeltSlot>(row, UiWidgetBuilder.BeltSlot, "Slot" + (i + 1)));
            }
            var toolName = kit.Write(UiNodes.At(part, "ToolName", UiNodes.Bottom, 0f, EdgeMargin + 130f, 600f, 32f), TextStyle.Strong, ColorRole.Text, TextAnchor.MiddleCenter);
            Fill(part, "_slots", slots, "_toolName", toolName);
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
            if (!staysOpen)
            {
                return;
            }
            var picture = kit.Picture(UiNodes.Item(card, "Picture", 96f, 96f));
            picture.transform.SetAsFirstSibling();
            var rows = UiNodes.Item(card, "Needs");
            UiNodes.Column(rows, 2f);
            var needs = kit.List(rows, UiItemBuilder.NeedLine);
            var how = kit.Write(UiNodes.Item(card, "How"), TextStyle.Body, ColorRole.Text);
            var button = card.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            card.GetComponent<Image>().raycastTarget = true;
            Fill(part, "_button", button, "_picture", picture, "_needs", needs, "_how", how, "_theme", kit.Theme);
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
            var left = UiNodes.At(part, "Left", UiNodes.TopLeft, 148f, 28f, 900f, 56f);
            UiNodes.Row(left, 24f);
            kit.WriteKey(UiNodes.Item(left, "Station"), "ui.station.name", TextStyle.Title, ColorRole.Text, TextAnchor.MiddleLeft, false);
            var right = UiNodes.At(part, "Right", UiNodes.TopRight, UiPanelDraft.Margin, 28f, 900f, 56f);
            UiNodes.Row(right, 20f, 0, TextAnchor.MiddleRight);
            var tally = kit.Write(UiNodes.Item(right, "Tally"), TextStyle.Strong, ColorRole.Text, TextAnchor.MiddleRight, false);
            var notebook = KeyButton(kit, right, "Notebook");
            var storage = KeyButton(kit, right, "Storage");
            var map = KeyButton(kit, right, "Map");
            var menu = KeyButton(kit, right, "Menu");
            var day = DayClock(kit, part, out var needle, out var slices);
            var banner = kit.Write(UiNodes.At(part, "PhaseBanner", UiNodes.Center, 0f, 160f, 900f, 90f), TextStyle.Number, ColorRole.Text, TextAnchor.MiddleCenter, false);
            banner.gameObject.SetActive(false);
            Fill(part, "_day", day, "_tally", tally, "_needle", needle, "_activeSlices", slices, "_phaseBanner", banner,
                "_notebook", notebook, "_storageButton", storage, "_map", map, "_menu", menu);
        }

        // Six frames of 76 u drawn at 1.6: face, three lit slices, needle, plate (tram/hud.mjs in web 164).
        private static ThemedText DayClock(UiKit kit, RectTransform part, out RectTransform needle, out List<Object> slices)
        {
            const string strip = "DayClock_Sheet";
            const int frames = 6;
            const float size = 122f;
            var clock = UiNodes.At(part, "DayClock", UiNodes.TopLeft, 13f, 3f, size, size);
            kit.PaintFrame(UiNodes.Fill(clock, "Face"), strip, 0, frames);
            slices = new List<Object>();
            for (var i = 0; i < 3; i++)
            {
                var slice = UiNodes.Fill(clock, "Slice" + (i + 1));
                kit.PaintFrame(slice, strip, i + 1, frames);
                slice.gameObject.SetActive(false);
                slices.Add(slice);
            }
            needle = UiNodes.Fill(clock, "Needle");
            kit.PaintFrame(needle, strip, 4, frames);
            kit.PaintFrame(UiNodes.At(clock, "Plate", UiNodes.TopLeft, 0f, 54f, size, size), strip, 5, frames);
            return kit.Write(UiNodes.At(clock, "Day", UiNodes.Top, 0f, 99f, size, 32f), TextStyle.Strong, ColorRole.Text, TextAnchor.MiddleCenter, false);
        }

        // Reminders, not buttons: in the station the mouse belongs to nothing on the HUD.
        // A cream button with its key, as the web's top line.
        private static Button KeyButton(UiKit kit, Transform parent, string id)
        {
            var button = kit.AddButton(parent, UiWidgetBuilder.KeyButton, id, NameOf(id));
            var cap = button.transform.Find(UiWidgetBuilder.KeyText).gameObject;
            UiFields.Set(cap.AddComponent<LocalizedText>(), "_key", KeyOf(id));
            return button;
        }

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
                "Map" => "ui.key.Map",
                _ => "ui.key.Cancel"
            };
        }

        private static string NameOf(string id)
        {
            return id switch
            {
                "Notebook" => "ui.station.notebook",
                "Storage" => "ui.station.storage",
                "Map" => "ui.map.title",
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
            var close = draft.CornerClose(draft.Frame, UiPanelDraft.Margin);
            // Time runs on under the map, so the tank stays in sight.
            var oxygen = UiNodes.At(draft.Frame, "Oxygen", UiNodes.TopLeft, 860f, 20f, 562f, 76f);
            UiNodes.Row(oxygen, 24f, 0, TextAnchor.MiddleRight);
            var warning = Alert(kit, oxygen, out var triangle, out var sign);
            var number = kit.Write(UiNodes.Item(oxygen, "Number"), TextStyle.Number, ColorRole.Oxygen, TextAnchor.MiddleRight, false);
            var tank = UiFields.Set(oxygen.gameObject.AddComponent<OxygenPart>(), "_config", kit.Hud, "_number", number,
                "_warning", warning, "_warningTriangle", triangle, "_warningSign", sign);
            var keys = UiNodes.At(draft.Frame, "Keys", UiNodes.BottomLeft, UiPanelDraft.Margin, 10f, 1464f, 40f);
            UiNodes.Row(keys, 10f, 0, TextAnchor.MiddleLeft);
            UiMenuBuilder.KeyHint(kit, keys, "ui.map.zoom", "ui.key.Wheel", "ui.key.Plus", "ui.key.Minus");
            UiMenuBuilder.KeyHint(kit, keys, "ui.map.drag", "ui.key.HoldLeft");
            UiMenuBuilder.KeyHint(kit, keys, "ui.map.whole", "ui.key.Zero");
            var side = draft.Box("Legend", 1540f, UiPanelDraft.Top, 322f, 910f, false);
            UiNodes.Column(side, 10f, 20);
            kit.WriteKey(UiNodes.Item(side, "Title"), "ui.map.legend", TextStyle.Heading, ColorRole.Text);
            var legend = draft.FlowList(side, "Items", UiItemBuilder.LineOnNavy);
            UiFields.Set(draft.Root.GetComponent<WorldMapPanel>(), "_config", kit.Hud, "_view", view, "_legend", legend, "_close", close, "_oxygen", tank,
                "_isFullScreen", true);
            draft.Save();
        }

        private static void Hints(UiKit kit)
        {
            var draft = UiPanelDraft.StartOverlay<HintPanel>(kit, PanelLayer.Overlay);
            var parts = new List<Object>();
            var part = Part<HintPart>(kit, draft, parts, "Hint");
            var ring = UiNodes.At(part, "Ring", UiNodes.Center, 0f, 0f, 150f, 150f);
            kit.Paint(ring, "MARK_Target_Teal", ColorRole.Clear);
            var needle = UiNodes.At(part, "Needle", UiNodes.Center, 0f, 0f, 90f, 90f);
            kit.Paint(needle, UiTheme.NeedleSprite, ColorRole.Accent, true);
            needle.gameObject.SetActive(false);
            var group = ring.gameObject.AddComponent<CanvasGroup>();
            var card = UiNodes.At(part, "Card", UiNodes.Bottom, 0f, 236f, 640f, 60f);
            kit.Paint(card, "NameTag", ColorRole.HudBack);
            UiNodes.Row(card, 0f, 0, TextAnchor.MiddleCenter).padding = new RectOffset(48, 48, 14, 14);
            UiNodes.Hug(card, true, true);
            var text = kit.Write(UiNodes.Item(card, "Text"), TextStyle.Strong, ColorRole.Text, TextAnchor.MiddleCenter, false);
            Fill(part, "_area", part, "_card", card, "_text", text, "_ring", group, "_targetArrow", needle);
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

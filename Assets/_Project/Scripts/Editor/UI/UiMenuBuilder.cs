using Novent.UI.Menu;
using Novent.UI.Screens;
using Novent.UI.Story;
using Novent.UI.Theme;
using Novent.UI.Widgets;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.Editor.UI
{
    /// <summary>The main menu and its sub-screens, settings, confirmation and dialogue.</summary>
    internal static class UiMenuBuilder
    {
        private const float MenuWidth = 520f;
        private const float FormTop = 220f;
        private const float DialogueDark = 0.3f;
        private const string LogoPath = UiAssets.BrandingFolder + "/Logo_TheNovent.png";

        public static void Build(UiKit kit)
        {
            MainMenu(kit);
            HowToPlay(kit);
            Worlds(kit);
            Settings(kit);
            CreateWorld(kit);
            JoinWorld(kit);
            Loading(kit);
            Confirm(kit);
            Dialogue(kit);
        }

        private static void MainMenu(UiKit kit)
        {
            var draft = UiPanelDraft.Start<MainMenuPanel>(kit, ColorRole.Background, closesOnBack: false);
            draft.Show("_picture", UiScreenBuilder.FullPicture(kit, draft));
            Logo(kit, draft.Frame);
            draft.Show("_subtitle", kit.Write(
                UiNodes.At(draft.Frame, "Intro", UiNodes.TopLeft, 96f, 176f, 900f, 40f), TextStyle.Strong, ColorRole.Text));
            var items = UiNodes.At(draft.Frame, "Items", UiNodes.TopLeft, 96f, 236f, MenuWidth, 640f);
            UiNodes.Column(items, 12f);
            draft.Show("_items", kit.List(items, UiItemBuilder.MenuButton));
            draft.Show("_note", kit.Write(
                UiNodes.At(draft.Frame, "Note", UiNodes.BottomLeft, 96f, 60f, 900f, 40f), TextStyle.Body, ColorRole.Warning));
            draft.Save();
        }

        private static void HowToPlay(UiKit kit)
        {
            var draft = UiPanelDraft.Start<HowToPlayPanel>(kit, ColorRole.Background);
            draft.Header();
            var box = draft.Box("Box", 0f, 0f, 1000f, 600f, false);
            UiNodes.Place(box, UiNodes.Center, 0f, 0f);
            UiNodes.Column(box, 16f, 40);
            UiNodes.Hug(box, false, true);
            KeyGrid(kit, draft, box);
            draft.Show("_note", kit.Write(UiNodes.Item(box, "Note"), TextStyle.Small, ColorRole.TextSecondary));
            draft.Save();
        }

        /// <summary>The keys in two columns, inside a box 1000 wide with a padding of 40.</summary>
        private static void KeyGrid(UiKit kit, UiPanelDraft draft, RectTransform column)
        {
            var lines = UiNodes.Item(column, "Lines");
            var grid = UiNodes.Grid(lines, new Vector2(454f, 46f), new Vector2(12f, 0f));
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            draft.Show("_lines", kit.List(lines, UiItemBuilder.KeyLine));
        }

        private static void Logo(UiKit kit, Transform frame)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(LogoPath);
            if (sprite == null)
            {
                kit.WriteKey(UiNodes.At(frame, "Logo", UiNodes.TopLeft, 96f, 80f, 900f, 80f), "ui.menu.title", TextStyle.Number, ColorRole.Accent);
                return;
            }
            var logo = UiNodes.At(frame, "Logo", UiNodes.TopLeft, 96f, 80f, 700f, 78f);
            var image = logo.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        private static void Worlds(UiKit kit)
        {
            const float width = 1100f;
            const float left = (UiPanelDraft.FrameWidth - width) * 0.5f;
            var draft = UiPanelDraft.Start<WorldsPanel>(kit, ColorRole.Background);
            draft.Header();
            var tabs = UiNodes.At(draft.Frame, "Tabs", UiNodes.TopLeft, left, UiPanelDraft.Top, width, 62f);
            UiNodes.Row(tabs, 4f);
            draft.Show("_tabs", kit.List(tabs, UiItemBuilder.Tab));
            var list = draft.Box("Items", left, UiPanelDraft.Top + 58f, width, 740f, false);
            draft.Show("_items", draft.ScrollList(list, UiItemBuilder.PlainRow));
            draft.Show("_emptyText", draft.EmptyText(list));
            draft.Show("_note", kit.Write(
                UiNodes.At(draft.Frame, "Note", UiNodes.BottomLeft, UiPanelDraft.Margin, 60f, 700f, 40f), TextStyle.Body, ColorRole.Warning));
            draft.Footer(hasExtra: true);
            draft.Save();
        }

        private static void Settings(UiKit kit)
        {
            var draft = UiPanelDraft.Start<SettingsPanel>(kit, ColorRole.Scrim);
            var box = draft.Box("Box", 0f, 0f, 1000f, 600f, false);
            // Hangs from the top: the pages differ in height, and the title must not jump between them.
            UiNodes.Place(box, UiNodes.Top, 0f, 110f);
            UiNodes.Column(box, 14f, 40);
            UiNodes.Hug(box, false, true);
            draft.Show("_title", kit.Write(UiNodes.Item(box, "Title"), TextStyle.Title, ColorRole.Text, TextAnchor.UpperCenter));
            var tabs = UiNodes.Item(box, "Tabs", height: 62f);
            UiNodes.Row(tabs, 4f);
            draft.Show("_tabs", kit.List(tabs, UiItemBuilder.Tab));
            draft.Show("_items", draft.FlowList(box, "Items", UiItemBuilder.SettingRow, 6f));
            KeyGrid(kit, draft, box);
            draft.Show("_detailBody", kit.Write(
                UiNodes.Item(box, "About", height: 60f), TextStyle.Body, ColorRole.TextSecondary, TextAnchor.MiddleCenter));
            var foot = UiNodes.Item(box, "Foot", height: 60f);
            UiNodes.Row(foot, 10f);
            KeyHint(kit, foot, "ui.settings.turn-page", "ui.key.PreviousPage", "ui.key.NextPage");
            KeyHint(kit, foot, "ui.settings.adjust", "ui.key.Adjust");
            UiNodes.Item(foot, "Space", grows: true);
            var reset = kit.AddAction(foot, UiWidgetBuilder.KeyButton, "Reset");
            UiFields.Set(reset.transform.Find(UiWidgetBuilder.KeyText).gameObject.AddComponent<LocalizedText>(),
                "_key", "ui.key.Reset");
            draft.Show("_extra", reset);
            draft.Show("_close", draft.CloseButton(foot));
            draft.Save();
        }

        /// <summary>Key caps and what they do, for a row at the foot of a screen.</summary>
        public static void KeyHint(UiKit kit, RectTransform row, string textKey, params string[] keyNames)
        {
            foreach (var keyName in keyNames)
            {
                var cap = UiWidgetBuilder.KeyCap(kit, row, "Key");
                UiFields.Set(cap.gameObject.AddComponent<LocalizedText>(), "_key", keyName);
            }
            kit.WriteKey(UiNodes.Item(row, "Hint"), textKey, TextStyle.Small, ColorRole.TextSecondary, TextAnchor.MiddleLeft, false);
        }

        private static void CreateWorld(UiKit kit)
        {
            var draft = UiPanelDraft.Start<CreateWorldPanel>(kit, ColorRole.Background);
            var characters = Characters(kit, draft);
            var box = Form(kit, draft, "ui.create.title", 420f);
            kit.WriteKey(UiNodes.Item(box, "NameLabel"), "ui.create.name", TextStyle.Strong, ColorRole.Text);
            var input = Input(kit, box, "Name", null, 24);
            kit.WriteKey(UiNodes.Item(box, "ModeLabel"), "ui.create.mode", TextStyle.Strong, ColorRole.Text);
            var modes = UiNodes.Item(box, "Modes", height: 62f);
            UiNodes.Row(modes, 4f);
            var list = kit.List(modes, UiItemBuilder.Tab);
            var error = FormFooter(kit, draft, "ui.create.create", out var create, out var back);
            UiFields.Set(draft.Root.GetComponent<CreateWorldPanel>(),
                "_name", input, "_modes", list, "_characters", characters, "_error", error, "_create", create, "_back", back, "_firstSelected", create);
            draft.Save();
        }

        private static void JoinWorld(UiKit kit)
        {
            var draft = UiPanelDraft.Start<JoinWorldPanel>(kit, ColorRole.Background);
            var characters = Characters(kit, draft);
            var box = Form(kit, draft, "ui.join.title", 260f);
            kit.WriteKey(UiNodes.Item(box, "TargetLabel"), "ui.join.target", TextStyle.Strong, ColorRole.Text);
            var input = Input(kit, box, "Target", "ui.join.placeholder", 64);
            var error = FormFooter(kit, draft, "ui.join.join", out var join, out var back);
            UiFields.Set(draft.Root.GetComponent<JoinWorldPanel>(),
                "_target", input, "_characters", characters, "_error", error, "_join", join, "_back", back, "_firstSelected", input);
            draft.Save();
        }

        private static void Loading(UiKit kit)
        {
            var draft = UiPanelDraft.Start<LoadingPanel>(kit, ColorRole.Background);
            var box = UiNodes.At(draft.Frame, "Box", UiNodes.Center, 0f, 0f, 900f, 320f);
            UiNodes.Column(box, 32f, 0, TextAnchor.MiddleCenter, false);
            var spinner = UiNodes.Item(box, "Spinner", 96f, 96f);
            // Three quarters of a ring, so that turning shows.
            kit.PaintFill(spinner, UiTheme.RingSprite, ColorRole.Accent, Image.FillMethod.Radial360, true).fillAmount = 0.75f;
            var message = kit.Write(UiNodes.Item(box, "Message", 900f), TextStyle.Heading, ColorRole.Text, TextAnchor.MiddleCenter);
            var cancel = draft.CloseButton(box);
            UiFields.Set(draft.Root.GetComponent<LoadingPanel>(),
                "_message", message, "_spinner", spinner, "_cancel", cancel, "_firstSelected", cancel);
            draft.Save();
        }

        private static void Confirm(UiKit kit)
        {
            var draft = UiPanelDraft.Start<ConfirmPanel>(kit, ColorRole.Scrim);
            var box = draft.Dialog(760f);
            var title = kit.Write(UiNodes.Item(box, "Title"), TextStyle.Heading, ColorRole.Ink);
            var body = kit.Write(UiNodes.Item(box, "Body"), TextStyle.Body, ColorRole.Ink);
            var row = UiNodes.Item(box, "Buttons");
            UiNodes.Row(row, 16f, 0, TextAnchor.MiddleRight);
            var cancel = draft.CloseButton(row);
            var accept = kit.Add<ThemedButton>(row, UiWidgetBuilder.Primary, "Accept");
            UiPanelDraft.Compact((RectTransform)accept.transform);
            UiFields.Set(draft.Root.GetComponent<ConfirmPanel>(),
                "_title", title, "_body", body, "_accept", accept.GetComponent<Button>(), "_acceptSkin", accept,
                "_acceptText", accept.transform.Find(UiWidgetBuilder.Label).GetComponent<ThemedText>(),
                "_cancel", cancel, "_firstSelected", cancel);
            draft.Save();
        }

        private static void Dialogue(UiKit kit)
        {
            var draft = UiPanelDraft.Start<DialoguePanel>(kit, ColorRole.Clear);
            var backdrop = draft.Root.Find("Backdrop");
            var anywhere = backdrop.gameObject.AddComponent<Button>();
            anywhere.transition = Selectable.Transition.None;
            anywhere.navigation = new Navigation { mode = Navigation.Mode.None };
            // The station stays in sight behind the speakers; only a little darker.
            backdrop.GetComponent<ThemedImage>().SetColor(ColorRole.Background);
            backdrop.gameObject.AddComponent<CanvasGroup>().alpha = DialogueDark;
            var picture = kit.Picture(UiNodes.Fill(draft.Root, "Picture"));
            picture.transform.SetSiblingIndex(draft.Frame.GetSiblingIndex());
            var cover = picture.gameObject.AddComponent<AspectRatioFitter>();
            cover.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            cover.aspectRatio = UiPanelDraft.FrameWidth / UiPanelDraft.FrameHeight;
            // The portraits end in a soft edge that must stay below the screen.
            var portrait = kit.Picture(UiNodes.At(draft.Frame, "Portrait", UiNodes.BottomLeft, 40f, -48f, 460f, 520f));
            var box = draft.Box("Box", 0f, 0f, 1380f, 250f, true);
            UiNodes.Place(box, UiNodes.BottomLeft, 440f, 48f);
            // Clicks on the box go on as well, so it must not swallow them.
            box.GetComponent<Image>().raycastTarget = false;
            var tag = UiNodes.At(box, "Speaker", UiNodes.TopLeft, 100f, -30f, 200f, 56f);
            kit.Paint(tag, "NameTag", ColorRole.Panel);
            UiNodes.Row(tag, 0f, 0, TextAnchor.MiddleCenter).padding = new RectOffset(44, 44, 8, 8);
            UiNodes.Hug(tag, true, false);
            var speaker = kit.Write(UiNodes.Item(tag, "Name"), TextStyle.Strong, ColorRole.Text, TextAnchor.MiddleCenter, false);
            var line = kit.Write(UiNodes.Fill(box, "Line", 100f, 44f, 60f, 90f), TextStyle.Dialogue, ColorRole.Ink);
            var row = UiNodes.At(box, "Buttons", UiNodes.BottomRight, 40f, 22f, 700f, 60f);
            UiNodes.Row(row, 16f, 0, TextAnchor.MiddleRight);
            var skip = kit.AddButton(row, UiWidgetBuilder.KeyButton, "Skip", "ui.dialogue.skip");
            UiFields.Set(skip.transform.Find(UiWidgetBuilder.KeyText).gameObject.AddComponent<LocalizedText>(), "_key", "ui.key.Cancel");
            var next = kit.Add<Button>(row, UiWidgetBuilder.Primary, "Next");
            var cap = UiNodes.At(next.transform, "KeyCap", UiNodes.Left, 14f, 0f, 36f, 38f);
            kit.Paint(cap, "KeyCap_Short", ColorRole.Cream);
            kit.WriteKey(UiNodes.Fill(cap, "Text", bottom: 4f), "ui.key.NextPage", TextStyle.Key, ColorRole.Ink, TextAnchor.MiddleCenter, false);
            UiPanelDraft.Compact((RectTransform)next.transform);
            UiFields.Set(draft.Root.GetComponent<DialoguePanel>(),
                "_theme", kit.Theme, "_picture", picture, "_portrait", portrait, "_speaker", speaker, "_line", line,
                "_next", next, "_nextText", next.transform.Find(UiWidgetBuilder.Label).GetComponent<ThemedText>(),
                "_skip", skip, "_anywhere", anywhere, "_firstSelected", next);
            draft.Save();
        }

        /// <summary>Two cards to the right of the form.</summary>
        private static UiItemList Characters(UiKit kit, UiPanelDraft draft)
        {
            const float gap = 28f;
            const float left = 976f;
            var width = UiItemBuilder.LargeCardSize.x * 2f + gap;
            kit.WriteKey(UiNodes.At(draft.Frame, "CharacterLabel", UiNodes.TopLeft, left, FormTop - 46f, width, 34f),
                "ui.character.label", TextStyle.Strong, ColorRole.Text);
            var cards = UiNodes.At(draft.Frame, "Characters", UiNodes.TopLeft, left, FormTop, width, UiItemBuilder.LargeCardSize.y);
            UiNodes.Grid(cards, UiItemBuilder.LargeCardSize, new Vector2(gap, 0f));
            kit.WriteKey(UiNodes.At(draft.Frame, "CharacterNote", UiNodes.TopLeft, left, FormTop + UiItemBuilder.LargeCardSize.y + 16f, width, 34f),
                "ui.character.same", TextStyle.Body, ColorRole.TextSecondary, TextAnchor.UpperCenter);
            return kit.List(cards, UiItemBuilder.LargeCard);
        }

        private static RectTransform Form(UiKit kit, UiPanelDraft draft, string titleKey, float height)
        {
            kit.WriteKey(UiNodes.At(draft.Frame, "Title", UiNodes.TopLeft, UiPanelDraft.Margin, 26f, 1100f, 60f), titleKey, TextStyle.Title, ColorRole.Text, TextAnchor.MiddleLeft, false);
            var box = draft.Box("Box", UiPanelDraft.Margin, FormTop, 860f, height, false);
            UiNodes.Column(box, 16f, 36);
            return box;
        }

        private static ThemedText FormFooter(UiKit kit, UiPanelDraft draft, string acceptKey, out Button accept, out Button back)
        {
            var left = UiNodes.At(draft.Frame, "FooterLeft", UiNodes.BottomLeft, UiPanelDraft.Margin, 44f, 400f, 56f);
            UiNodes.Row(left, 0f);
            back = draft.CloseButton(left);
            var row = UiNodes.At(draft.Frame, "Footer", UiNodes.BottomRight, UiPanelDraft.Margin, 44f, 1200f, 72f);
            UiNodes.Row(row, 20f, 0, TextAnchor.MiddleRight);
            var error = kit.Write(UiNodes.Item(row, "Error"), TextStyle.Body, ColorRole.Warning, TextAnchor.MiddleRight, false);
            accept = kit.AddButton(row, UiWidgetBuilder.Primary, "Accept", acceptKey);
            return error;
        }

        private static TMP_InputField Input(UiKit kit, Transform parent, string name, string placeholderKey, int maxLength)
        {
            var root = UiNodes.Item(parent, name, height: 64f);
            var frame = kit.Paint(root, null, ColorRole.Background, takesClicks: true);
            var area = UiNodes.Fill(root, "Area", 18f, 8f, 18f, 8f);
            area.gameObject.AddComponent<RectMask2D>();
            var text = kit.Write(UiNodes.Fill(area, "Text"), TextStyle.Strong, ColorRole.Text, TextAnchor.MiddleLeft, false);
            var label = text.GetComponent<TextMeshProUGUI>();
            label.overflowMode = TextOverflowModes.Overflow;
            var input = root.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = area;
            input.textComponent = label;
            input.targetGraphic = frame.GetComponent<Image>();
            input.transition = Selectable.Transition.None;
            input.characterLimit = maxLength;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.customCaretColor = true;
            input.caretColor = kit.Theme.Color(ColorRole.Accent);
            input.selectionColor = kit.Theme.Color(ColorRole.Border);
            input.fontAsset = label.font;
            input.pointSize = label.fontSize;
            if (placeholderKey != null)
            {
                var hint = kit.WriteKey(UiNodes.Fill(area, "Placeholder"), placeholderKey, TextStyle.Body, ColorRole.Locked, TextAnchor.MiddleLeft, false);
                input.placeholder = hint.GetComponent<TextMeshProUGUI>();
            }
            return input;
        }
    }
}

using Novent.Core.Requests;
using Novent.Core;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Trade;
using Novent.UI.Port;
using Novent.UI.Screens;
using Novent.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Trade
{
    public sealed class TradeReportPanel : ScreenPanel
    {
        private const float BubbleWidth = 160f;

        private RawImage _bubble;

        protected override ScreenPresenter CreatePresenter(UiText text)
        {
            return new TradeReportPresenter(text, this, Services.Get<ITrade>(), Services.Get<IStorage>(),
                Services.Get<IRequestChannel>());
        }

        // Until Linh translates, Tikko offers the oxygen in a picture (G51b, web 164).
        protected override void Render(ScreenModel model)
        {
            base.Render(model);
            var isTranslated = Services.TryGet<IStory>(out var story) && story.HasReached(GameIds.MilestoneLinh);
            var button = GetComponent<ScreenView>().SecondButton;
            var sheet = model.Secondary != null && !isTranslated && button != null
                ? UiIcons.Find(null, TraderBubbles.SheetId)
                : null;
            if (sheet != null && _bubble == null)
            {
                _bubble = new GameObject("OxygenBubble", typeof(RectTransform)).AddComponent<RawImage>();
                _bubble.raycastTarget = false;
                _bubble.texture = sheet.texture;
                var rows = TraderBubbles.Count;
                _bubble.uvRect = new Rect(0f, 1f - ((int)TraderBubble.Oxygen + 1f) / rows, 1f, 1f / rows);
                var rect = _bubble.rectTransform;
                rect.SetParent(button, false);
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
                rect.pivot = new Vector2(0.5f, 0f);
                rect.sizeDelta = new Vector2(
                    BubbleWidth, BubbleWidth * sheet.texture.height / rows / sheet.texture.width);
            }
            if (_bubble != null)
            {
                _bubble.enabled = sheet != null;
            }
        }
    }
}

using System;
using Novent.Core;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Story;
using Novent.UI.Hud;
using Novent.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Port
{
    /// <summary>One card per dock.</summary>
    public sealed class DocksPart : PortPart
    {
        [SerializeField] private DockCard[] _cards = Array.Empty<DockCard>();

        [Tooltip("Pictures a trader speaks in until Linh is there, one per dock.")]
        [SerializeField] private RawImage[] _bubbles = Array.Empty<RawImage>();

        [Tooltip("From a dock ring to the middle of its ship, in u; as ShipOffset of the port views.")]
        [SerializeField] private float _shipDistance = 2.1f;

        // From the ship to the upper left corner of a bubble: its tail ends beside the ship (oBong in web 164).
        private static readonly Vector2 s_bubbleOffset = new(-100f, 127f);

        private int _servicePay;
        private float _drawingSeconds;
        private bool _isTranslated;
        private RectTransform _area;

        protected override void OnBegin()
        {
            base.OnBegin();
            _area = (RectTransform)transform;
            _servicePay = (int)Services.Get<IContentDatabase>().Number("RewardProfile", "c1", "ServiceBaseReward");
            _drawingSeconds = (float)Services.Get<IContentDatabase>().Number("TempPort", "c1", "TutorialPictureBubble");
            _isTranslated = Services.TryGet<IStory>(out var story) && story.HasReached(GameIds.MilestoneLinh);
            var sheet = UiIcons.Find(null, TraderBubbles.SheetId);
            foreach (var bubble in _bubbles)
            {
                bubble.texture = sheet != null ? sheet.texture : null;
                SetActive(bubble, false);
            }
            foreach (var card in _cards)
            {
                card.Forget();
                card.PlaceIn(_area);
            }
        }

        protected override void Animate(ITradeSession session, float deltaTime)
        {
            for (var i = 0; i < _cards.Length; i++)
            {
                var dock = i < session.Docks.Count ? session.Docks[i] : null;
                var point = Vector2.zero;
                var isShown = PortReader.HasDockCard(dock?.Ship) && Trade.Layout != null
                    && ScreenAnchor.TryProject(_area, Trade.Layout.Dock(i), 0f, out point);
                SetActive(_cards[i], isShown);
                if (isShown)
                {
                    _cards[i].Show(dock, Text, _servicePay);
                    _cards[i].Place(_area.rect, point, dock.Index);
                }
                if (i < _bubbles.Length)
                {
                    ShowBubble(_bubbles[i], session.Stage, dock);
                }
            }
        }

        private void ShowBubble(RawImage bubble, TradeStage stage, ITradeDock dock)
        {
            var point = Vector2.zero;
            var isShown = !_isTranslated && bubble.texture != null && dock?.Ship != null && Trade.Layout != null;
            if (isShown)
            {
                var ship = Trade.Layout.Dock(dock.Index) + DockSide.Of(Trade.Layout, dock.Index).Outward * _shipDistance;
                isShown = ScreenAnchor.TryProject(_area, ship, 1f, out point);
            }
            SetActive(bubble, isShown);
            if (isShown)
            {
                var row = (int)TraderBubbles.Of(stage, dock.Ship, _drawingSeconds);
                bubble.uvRect = new Rect(0f, 1f - (row + 1f) / TraderBubbles.Count, 1f, 1f / TraderBubbles.Count);
                bubble.rectTransform.anchoredPosition = point + s_bubbleOffset;
            }
        }
    }
}

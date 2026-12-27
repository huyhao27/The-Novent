using Novent.Core;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Trade;
using Novent.UI.Theme;
using Novent.UI.Trade;
using Novent.UI.Widgets;
using UnityEngine;

namespace Novent.UI.Port
{
    /// <summary>What the player carries, that it is the wrong thing for this dock, and what to do next.</summary>
    public sealed class PortHandPart : PortPart
    {
        [SerializeField] private UiToast _hand;
        [SerializeField] private UiToast _advice;

        private IInteractions _interactions;

        protected override void OnBegin()
        {
            base.OnBegin();
            _interactions = Services.Get<IInteractions>();
        }

        protected override void Rebuild(ITradeSession session)
        {
            var hand = LocalHand(session);
            if (hand == null)
            {
                _hand.Hide();
            }
            else
            {
                _hand.Show(Text.Get("ui.port.hand", Text.Name(hand)), ProductKey.IdOf(hand), null, ColorRole.Text);
            }
            var actor = _interactions.Actor;
            var wrong = actor == null ? null : PortReader.WrongOrder(session, Trade.Layout, actor.Position, hand);
            if (wrong != null)
            {
                _advice.Show(Text.Get("ui.port.wrong-product", Text.Name(wrong.ProductKey)), null, "Badge_Warning", ColorRole.Warning);
                return;
            }
            var advice = PortReader.AdviceOf(session, hand, Trade.Layout, actor?.Position);
            if (advice.IsEmpty)
            {
                _advice.Hide();
            }
            else
            {
                _advice.Show(Text.Get(advice), null, null, ColorRole.Text);
            }
        }
    }
}

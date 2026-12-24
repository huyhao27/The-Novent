using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Trade;
using Novent.UI.Hud;

namespace Novent.UI.Port
{
    /// <summary>A block of the port HUD. Lists are rebuilt a few times a second, bars every frame.</summary>
    public abstract class PortPart : HudPart
    {
        private readonly List<string> _hands = new();
        private INetSession _session;
        private float _untilRebuild;

        protected ITrade Trade { get; private set; }

        protected override void OnBegin()
        {
            Trade = Services.Get<ITrade>();
            _session = Services.Get<INetSession>();
            _untilRebuild = 0f;
        }

        public sealed override void Refresh(float deltaTime)
        {
            var session = Trade.Session;
            if (session == null)
            {
                return;
            }
            _untilRebuild -= deltaTime;
            if (_untilRebuild <= 0f)
            {
                _untilRebuild = Settings.PortRefreshSeconds;
                Rebuild(session);
            }
            Animate(session, deltaTime);
        }

        protected virtual void Rebuild(ITradeSession session)
        {
        }

        protected virtual void Animate(ITradeSession session, float deltaTime)
        {
        }

        protected string LocalHand(ITradeSession session)
        {
            return session.Hand(_session.LocalPlayer);
        }

        /// <summary>What everyone carries.</summary>
        protected IReadOnlyList<string> Hands(ITradeSession session)
        {
            _hands.Clear();
            foreach (var player in _session.Players)
            {
                _hands.Add(session.Hand(player));
            }
            return _hands;
        }
    }
}

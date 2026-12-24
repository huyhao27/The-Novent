using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>Ships waiting for a free dock, small and off to the side.</summary>
    public sealed class QueueView
    {
        private static readonly Vector2 s_fallbackFootprint = new(1.2f, 2.4f);

        private readonly ISpriteView[] _ships;
        private readonly string[] _shownTypes;
        private readonly NumberLabel _count;

        public QueueView(PortKit kit, IPortLayout layout)
        {
            var settings = kit.Settings;
            _ships = new ISpriteView[settings.QueueShown];
            _shownTypes = new string[settings.QueueShown];
            var start = layout.Floor.center + settings.QueueStart;
            for (var i = 0; i < _ships.Length; i++)
            {
                _ships[i] = kit.CreateSprite(s_fallbackFootprint, 0.7f);
                _ships[i].SetScale(settings.QueueScale);
                _ships[i].SetPosition(start + settings.QueueStep * i);
                _ships[i].SetVisible(false);
            }
            _count = new NumberLabel(kit.CreateLabel(start + settings.QueueStep * ((_ships.Length - 1) * 0.5f),
                settings.SmallMachineTextHeight), kit.Texts);
            _count.Hide();
        }

        public void Refresh(ITradeSession session)
        {
            for (var i = 0; i < _ships.Length; i++)
            {
                var typeId = i < session.Queue.Count ? session.Queue[i].TypeId : null;
                if (typeId == _shownTypes[i])
                {
                    continue;
                }
                _shownTypes[i] = typeId;
                _ships[i].SetVisible(typeId != null);
                if (typeId != null)
                {
                    _ships[i].Show(DockView.ShipIdPrefix + typeId, DockView.TurnedState);
                }
            }
            if (session.Queue.Count > 0)
            {
                _count.Show("tradeviews.queue", session.Queue.Count);
            }
            else
            {
                _count.Hide();
            }
        }
    }
}

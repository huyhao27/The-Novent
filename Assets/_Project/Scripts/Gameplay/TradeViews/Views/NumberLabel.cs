using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.StationViews;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>A line with one number in it. The sentence is only built again when the number or the line changes.</summary>
    public sealed class NumberLabel
    {
        private readonly IWorldLabel _label;
        private readonly IGameText _texts;
        private string _key;
        private int _number;

        public NumberLabel(IWorldLabel label, IGameText texts)
        {
            _label = label;
            _texts = texts;
        }

        public void Show(string key, int number)
        {
            _label.SetVisible(true);
            if (key == _key && number == _number)
            {
                return;
            }
            _key = key;
            _number = number;
            _label.SetText(_texts.Get(key, number));
        }

        public void SetColor(Color color)
        {
            _label.SetColor(color);
        }

        public void Hide()
        {
            _label.SetVisible(false);
        }
    }
}

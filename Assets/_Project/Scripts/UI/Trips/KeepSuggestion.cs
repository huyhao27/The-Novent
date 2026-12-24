using System;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Expedition;
using Novent.UI.Screens;

namespace Novent.UI.Trips
{
    /// <summary>
    /// Which single thing is worth keeping after running out of Oxy: a live specimen beats
    /// everything, a dead one beats nothing, items go by what the shop asks for them.
    /// </summary>
    public sealed class KeepSuggestion
    {
        private const int LiveSpecimen = 1000;
        private const int UnknownItem = 2;
        private const int DeadSpecimen = 1;

        private readonly IContentDatabase _content;

        public KeepSuggestion(IContentDatabase content)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
        }

        /// <summary>List id of the best choice; null when there is nothing to keep.</summary>
        public string Best(TripResult result)
        {
            string best = null;
            var bestValue = 0;
            foreach (var specimen in result.Specimens)
            {
                Offer(ItemIds.OfSpecimen(specimen.Id), specimen.IsLive ? LiveSpecimen + specimen.Stars : DeadSpecimen, ref best, ref bestValue);
            }
            foreach (var item in result.Items)
            {
                // Quest items are never lost, so the game refuses them as the choice.
                if (_content.Items.TryGet(item.ItemId, out var definition) && definition.IsQuestItem)
                {
                    continue;
                }
                Offer(ItemIds.OfItem(item.ItemId), PriceOf(item.ItemId), ref best, ref bestValue);
            }
            return best;
        }

        private static void Offer(string id, int value, ref string best, ref int bestValue)
        {
            if (value > bestValue)
            {
                best = id;
                bestValue = value;
            }
        }

        private int PriceOf(string itemId)
        {
            foreach (var entry in _content.ShopEntries.All)
            {
                if (entry.ItemId == itemId)
                {
                    return Math.Max(DeadSpecimen, entry.Price / Math.Max(1, entry.Quantity));
                }
            }
            return UnknownItem;
        }
    }
}

using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Shop;

namespace Novent.Tests.UI.Fakes
{
    internal sealed class FakeShop : IShop
    {
        public readonly List<ShopEntryDef> OfferList = new();
        public readonly HashSet<string> SoldOut = new();
        public Verdict BuyVerdict = Verdict.Ok;

        public IReadOnlyList<ShopEntryDef> Offers => OfferList;

        public int Remaining(string entryId)
        {
            return SoldOut.Contains(entryId) ? 0 : -1;
        }

        public Verdict CheckBuy(string entryId)
        {
            return BuyVerdict;
        }
    }
}

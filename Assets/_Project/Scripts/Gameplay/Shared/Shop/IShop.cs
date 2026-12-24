using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;

namespace Novent.Gameplay.Shared.Shop
{
    /// <summary>What Linh can order. Stock is shared and restocks each day.</summary>
    public interface IShop
    {
        /// <summary>Entries on sale now.</summary>
        IReadOnlyList<ShopEntryDef> Offers { get; }

        /// <summary>Left to buy today; -1 = no limit.</summary>
        int Remaining(string entryId);

        Verdict CheckBuy(string entryId);
    }
}

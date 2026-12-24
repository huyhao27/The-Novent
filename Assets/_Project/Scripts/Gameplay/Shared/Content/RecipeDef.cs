using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;

namespace Novent.Gameplay.Shared.Content
{
    /// <summary>What the recipe is for. Matches Ingredient.csv column Use.</summary>
    public sealed class RecipeDef
    {
        public RecipeDef(string id, string use, string outputId, IReadOnlyList<ItemAmount> inputs)
        {
            Id = id;
            Use = use;
            OutputId = outputId;
            Inputs = inputs;
        }

        public string Id { get; }

        /// <summary>Refine, Craft, Quest, Tool (made in the workshop), Repair, Engine, Trade, Upgrade.</summary>
        public string Use { get; }

        /// <summary>Null for repairs and upgrades. Always one unit.</summary>
        public string OutputId { get; }

        public IReadOnlyList<ItemAmount> Inputs { get; }

        public bool IsWorkshopRecipe => Use is "Refine" or "Craft" or "Quest" or "Tool";
    }
}

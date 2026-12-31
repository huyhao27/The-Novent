using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Shared.Workshop
{
    /// <summary>Refining, crafting and tool making.</summary>
    public interface IWorkshop
    {
        bool IsRecipeUnlocked(string recipeId) => !VipOrder.IsSpecialRecipe(recipeId);

        Verdict CheckCraft(string recipeId, int count, bool canRefineMissing);

        MaterialPlan PlanCraft(string recipeId, int count, bool canRefineMissing);

        /// <summary>Most the crew can make now.</summary>
        int MaxCraftable(string recipeId, bool canRefineMissing);
    }
}

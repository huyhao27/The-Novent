using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>Published on every machine.</summary>
    public readonly struct ItemCraftedEvent
    {
        public ItemCraftedEvent(string recipeId, string outputId, int count, PlayerId? crafter = null)
        {
            RecipeId = recipeId;
            OutputId = outputId;
            Count = count;
            Crafter = crafter;
        }

        public string RecipeId { get; }

        public string OutputId { get; }

        public int Count { get; }

        public PlayerId? Crafter { get; }
    }
}

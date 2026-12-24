namespace Novent.Gameplay.Shared.Events
{
    /// <summary>Published on every machine.</summary>
    public readonly struct ItemCraftedEvent
    {
        public ItemCraftedEvent(string recipeId, string outputId, int count)
        {
            RecipeId = recipeId;
            OutputId = outputId;
            Count = count;
        }

        public string RecipeId { get; }

        public string OutputId { get; }

        public int Count { get; }
    }
}

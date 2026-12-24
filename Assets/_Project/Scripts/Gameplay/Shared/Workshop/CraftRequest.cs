using System;

namespace Novent.Gameplay.Shared.Workshop
{
    [Serializable]
    public struct CraftRequest
    {
        public string RecipeId;
        public int Count;
        public bool CanRefineMissing;
    }
}

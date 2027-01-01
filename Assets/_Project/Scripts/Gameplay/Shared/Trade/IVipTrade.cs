using Novent.Gameplay.Shared.Storage;

namespace Novent.Gameplay.Shared.Trade
{
    public interface IVipTrade
    {
        string PendingSceneId { get; }
        string VisitingGuestId { get; }
        string VisitLineId { get; }
        int ElonkoFlightLaps { get; }
        bool HasTrumboSign { get; }

        bool IsRecipeUnlocked(string recipeId);
        MaterialPlan PlanCraft(string recipeId);
        bool TryCraft(string recipeId);

        bool TryQueueBeforeSleep();
        bool TryFinishScene(string sceneId, bool isCrewRead = false);
        void MainSceneFinished(bool keepPending = false);
    }
}

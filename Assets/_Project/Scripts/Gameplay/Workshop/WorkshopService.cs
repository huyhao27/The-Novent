using System;
using Novent.Core;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Shared.Workshop;

namespace Novent.Gameplay.Workshop
{
    /// <summary>Refining, crafting and tool making in one go: everything comes from storage and goes back there.</summary>
    public sealed class WorkshopService : IWorkshop, IDisposable
    {
        /// <summary>Largest batch, the most the count field shows.</summary>
        public const int MaxBatch = 99;

        private readonly IContentDatabase _content;
        private readonly IRequestChannel _requests;
        private readonly IStorageAuthority _storage;
        private readonly IMaterialPlanner _planner;
        private readonly IStation _station;
        private readonly IStationAccess _access;
        private readonly IEquipmentAuthority _equipment;

        public Func<IVipTrade> VipTrade { private get; set; }

        public bool IsRecipeUnlocked(string recipeId)
        {
            return !VipOrder.IsSpecialRecipe(recipeId) || VipTrade?.Invoke()?.IsRecipeUnlocked(recipeId) == true;
        }

        public WorkshopService(
            IContentDatabase content,
            IRequestChannel requests,
            IStorageAuthority storage,
            IMaterialPlanner planner,
            IStation station,
            IStationAccess access,
            IEquipmentAuthority equipment)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _requests = requests ?? throw new ArgumentNullException(nameof(requests));
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _planner = planner ?? throw new ArgumentNullException(nameof(planner));
            _station = station ?? throw new ArgumentNullException(nameof(station));
            _access = access ?? throw new ArgumentNullException(nameof(access));
            _equipment = equipment ?? throw new ArgumentNullException(nameof(equipment));
            _requests.Register<CraftRequest>(HandleCraft);
        }

        public Verdict CheckCraft(string recipeId, int count, bool canRefineMissing)
        {
            var player = Services.TryGet<INetSession>(out var session) ? session.LocalPlayer : PlayerId.Local;
            return CheckCraft(player, recipeId, count, canRefineMissing, _access.CheckInside(), out _);
        }

        private Verdict CheckCraft(PlayerId player, string recipeId, int count, bool canRefineMissing,
            Verdict access, out MaterialPlan plan)
        {
            plan = null;
            if (!access.IsOk)
            {
                return access;
            }
            if (!TryGetRecipe(recipeId, out var recipe))
            {
                return Verdict.No("workshop.not-craftable");
            }
            if (!_station.IsWorking(GameIds.RoomWorkshop))
            {
                return Verdict.No("workshop.broken");
            }
            if (count < 1)
            {
                return Verdict.No("workshop.count-too-low");
            }
            if (count > MaxBatch)
            {
                return Verdict.No("workshop.count-too-high", MaxBatch);
            }
            if (VipOrder.IsSpecialRecipe(recipeId))
            {
                return count != 1 ? Verdict.No("workshop.one-special-order")
                    : VipTrade().PlanCraft(recipeId).IsAffordable ? Verdict.Ok : Verdict.No("storage.not-enough");
            }
            if (_content.Equipment.TryGet(recipe.OutputId, out var tool))
            {
                if (_equipment.Owns(player, tool.Id))
                {
                    return Verdict.No("workshop.already-owned");
                }
                if (!KnowsHowToMake(tool))
                {
                    return Verdict.No("workshop.need-blueprint");
                }
                if (count != 1)
                {
                    return Verdict.No("workshop.one-tool-only");
                }
            }
            plan = _planner.Plan(recipe.Inputs, count, canRefineMissing);
            return plan.IsAffordable
                ? Verdict.Ok
                : Verdict.No("storage.not-enough");
        }

        public MaterialPlan PlanCraft(string recipeId, int count, bool canRefineMissing)
        {
            if (VipOrder.IsSpecialRecipe(recipeId) && TryGetRecipe(recipeId, out _))
            {
                return VipTrade().PlanCraft(recipeId);
            }
            var inputs = TryGetRecipe(recipeId, out var recipe) ? recipe.Inputs : Array.Empty<ItemAmount>();
            return _planner.Plan(inputs, Math.Clamp(count, 0, MaxBatch), canRefineMissing);
        }

        public int MaxCraftable(string recipeId, bool canRefineMissing)
        {
            if (!TryGetRecipe(recipeId, out var recipe))
            {
                return 0;
            }
            if (VipOrder.IsSpecialRecipe(recipeId))
            {
                return VipTrade().PlanCraft(recipeId).IsAffordable ? 1 : 0;
            }
            var most = MaxBatch;
            if (_content.Equipment.TryGet(recipe.OutputId, out var tool))
            {
                most = _equipment.Owns(tool.Id) || !KnowsHowToMake(tool) ? 0 : 1;
            }
            var least = 0;
            while (least < most)
            {
                var middle = (least + most + 1) / 2;
                if (_planner.Plan(recipe.Inputs, middle, canRefineMissing).IsAffordable)
                {
                    least = middle;
                }
                else
                {
                    most = middle - 1;
                }
            }
            return least;
        }

        public void Dispose()
        {
            _requests.Unregister<CraftRequest>(HandleCraft);
        }

        private bool TryGetRecipe(string recipeId, out RecipeDef recipe)
        {
            recipe = null;
            return recipeId != null && _content.Recipes.TryGet(recipeId, out recipe)
                && recipe.IsWorkshopRecipe && recipe.OutputId != null
                && IsRecipeUnlocked(recipeId);
        }

        private bool KnowsHowToMake(EquipmentDef tool)
        {
            return tool.BlueprintId == null || _storage.Count(tool.BlueprintId) > 0;
        }

        private void HandleCraft(PlayerId sender, CraftRequest request)
        {
            var verdict = CheckCraft(sender, request.RecipeId, request.Count, request.CanRefineMissing,
                _access.CheckInside(sender, GameIds.RoomWorkshop), out var plan);
            if (!StationDenial.IsAllowed(sender, verdict))
            {
                return;
            }
            var recipe = _content.Recipes.Get(request.RecipeId);
            if (VipOrder.IsSpecialRecipe(recipe.Id))
            {
                if (!VipTrade().TryCraft(recipe.Id))
                {
                    StationDenial.IsAllowed(sender, Verdict.No("storage.not-enough"));
                    return;
                }
            }
            else
            {
                var isTool = _content.Equipment.TryGet(recipe.OutputId, out _);
                var output = isTool ? default : new ItemAmount(recipe.OutputId, request.Count);
                Action grant = isTool ? () => _equipment.Grant(sender, recipe.OutputId) : null;
                if (!_storage.TryExchange(plan.Taken, 0, output, commit: grant))
                {
                    StationDenial.IsAllowed(sender, Verdict.No("storage.not-enough"));
                    return;
                }
            }
            EventBus<ItemCraftedEvent>.Publish(new ItemCraftedEvent(recipe.Id, recipe.OutputId, request.Count, sender));
            EventBus<CheckpointReachedEvent>.Publish(new CheckpointReachedEvent());
        }
    }
}

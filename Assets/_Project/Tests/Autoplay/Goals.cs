using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;

namespace Novent.Tests.Gameplay.Autoplay
{
    /// <summary>What to build next in chapter 1, in the order the story opens it, counted in raw materials.</summary>
    internal sealed class Goals
    {
        private const string SalvageUpgrade = "UPG-SVC-1";
        private const string KeyRecipe = "RCP-205";
        private const string RifleUpgrade = "UPG-RIF-1";
        private const int PlannedAhead = 3;

        private readonly AutoplayGame _game;
        private readonly Dictionary<string, RecipeDef> _refining = new();

        public Goals(AutoplayGame game)
        {
            _game = game;
            foreach (var recipe in game.Content.Recipes.All)
            {
                if (recipe.Use == "Refine")
                {
                    _refining[recipe.OutputId] = recipe;
                }
            }
        }

        /// <summary>Recipe and upgrade IDs still ahead, soonest first.</summary>
        public List<string> Ahead()
        {
            var list = new List<string>();
            AddRoom(list, GameIds.RoomMooring);
            AddRoom(list, GameIds.RoomWorkshop);
            AddTool(list, KeyRecipe, GameIds.PowerKey);
            AddRoom(list, GameIds.RoomComms);
            AddRoom(list, GameIds.RoomPort);
            if (_game.Storage.Count("BPR-112") > 0)
            {
                AddTool(list, RifleUpgrade, GameIds.PlasmaRifle);
            }
            if (_game.Station.IsWorking(GameIds.RoomComms) && _game.Station.IsWorking(GameIds.RoomPort))
            {
                AddTool(list, SalvageUpgrade, "TOL-606");
            }
            AddRoom(list, GameIds.RoomEngine);
            return list;
        }

        /// <summary>Raw materials the next goals still need beyond what is stored.</summary>
        public Dictionary<string, int> Missing()
        {
            var stock = RawStock();
            var missing = new Dictionary<string, int>();
            var ahead = Ahead();
            for (var i = 0; i < ahead.Count && i < PlannedAhead; i++)
            {
                foreach (var need in Raw(ahead[i]))
                {
                    stock.TryGetValue(need.Key, out var have);
                    stock[need.Key] = have - need.Value;
                    if (have < need.Value)
                    {
                        missing.TryGetValue(need.Key, out var before);
                        missing[need.Key] = before + need.Value - System.Math.Max(0, have);
                    }
                }
            }
            return missing;
        }

        /// <summary>Units of a raw material that no goal needs.</summary>
        public int Surplus(string itemId)
        {
            var left = _game.Storage.Count(itemId);
            foreach (var goalId in Ahead())
            {
                if (Raw(goalId).TryGetValue(itemId, out var need))
                {
                    left -= need;
                }
            }
            return left;
        }

        private Dictionary<string, int> RawStock()
        {
            var stock = new Dictionary<string, int>();
            foreach (var item in _game.Storage.Items)
            {
                Expand(item.Key, item.Value, stock);
            }
            return stock;
        }

        private Dictionary<string, int> Raw(string goalId)
        {
            var total = new Dictionary<string, int>();
            var recipeId = _game.Content.Upgrades.TryGet(goalId, out var upgrade) ? upgrade.CostRecipeId : goalId;
            foreach (var input in _game.Content.Recipes.Get(recipeId).Inputs)
            {
                if (input.ItemId != GameIds.Valve && input.ItemId != GameIds.BossCore)
                {
                    Expand(input.ItemId, input.Quantity, total);
                }
            }
            return total;
        }

        private void Expand(string itemId, int count, Dictionary<string, int> into)
        {
            if (!_refining.TryGetValue(itemId, out var recipe))
            {
                into.TryGetValue(itemId, out var before);
                into[itemId] = before + count;
                return;
            }
            foreach (var input in recipe.Inputs)
            {
                Expand(input.ItemId, input.Quantity * count, into);
            }
        }

        private void AddRoom(List<string> list, string roomId)
        {
            if (!_game.Station.IsWorking(roomId))
            {
                list.Add(_game.Content.Rooms.Get(roomId).RepairRecipeId);
            }
        }

        private void AddTool(List<string> list, string goalId, string toolId)
        {
            if (!_game.Equipment.Owns(toolId))
            {
                list.Add(goalId);
            }
        }
    }
}

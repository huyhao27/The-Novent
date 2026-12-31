using Novent.Core;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.DevTools;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.StationViews;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Trade;
using UnityEngine;

namespace Novent.Gameplay.TradeViews.Dev
{
    /// <summary>
    /// Lets Play be pressed in the port scene itself: a new world, the rooms repaired, the evening set and
    /// a sample menu opened. Does nothing when the scene was reached by playing.
    /// </summary>
    // Before PortStage reads the session in its Start.
    [DefaultExecutionOrder(-50)]
    public sealed class PortDevStart : MonoBehaviour
    {
        [SerializeField] private string _worldName = "Dev Port";
        [Tooltip("The one-order tutorial session instead of a normal evening.")]
        [SerializeField] private bool _isTutorial;
        [Tooltip("Menu of a normal evening; the materials are given for free.")]
        [SerializeField] private MenuLine[] _menu =
        {
            new() { ProductKey = "CGO-101", Quantity = 6 }, new() { ProductKey = "CGO-115", Quantity = 6 }
        };
        [Tooltip("The only menu the tutorial accepts.")]
        [SerializeField] private MenuLine[] _tutorialMenu = { new() { ProductKey = "CGO-101", Quantity = 1 } };

        private void Start()
        {
            // Always a new world: leaving Play mid-session would otherwise start with an abandoned one.
            if (!DevWorld.TryStart(_worldName, true))
            {
                return;
            }
            Cheat(DevCheat.ReachMilestone, _isTutorial ? GameIds.MilestoneFirstCall : GameIds.MilestoneFirstOrder);
            Cheat(DevCheat.RepairRoom, GameIds.RoomMooring);
            Cheat(DevCheat.RepairRoom, GameIds.RoomComms);
            Cheat(DevCheat.RepairRoom, GameIds.RoomPort);
            var day = Services.Get<IDayCycleAuthority>();
            day.Set(day.Day, DayPhase.Evening);

            var menu = _isTutorial ? _tutorialMenu : _menu;
            GiveMaterials(menu);
            Services.Get<IRequestChannel>().Send(new OpenTradeRequest { Menu = menu });

            var trade = Services.Get<ITrade>();
            if (trade.Session == null)
            {
                Debug.LogError($"The sample session did not open: {trade.CheckOpen().Reason} {trade.PlanMenu(menu).Verdict.Reason}", this);
            }
        }

        private static void GiveMaterials(MenuLine[] menu)
        {
            var content = Services.Get<IContentDatabase>();
            var storage = Services.Get<IStorageAuthority>();
            foreach (var line in menu)
            {
                var product = content.TradeProducts.Get(PortReadings.ProductIdOf(line.ProductKey));
                foreach (var input in content.Recipes.Get(product.RecipeId).Inputs)
                {
                    storage.Add(input.ItemId, input.Quantity * line.Quantity);
                }
            }
        }

        private static void Cheat(DevCheat cheat, string id)
        {
            EventBus<DevCheatEvent>.Publish(new DevCheatEvent(PlayerId.Local,
                new DevCheatRequest { Cheat = cheat, ItemId = id, Amount = 1 }));
        }
    }
}

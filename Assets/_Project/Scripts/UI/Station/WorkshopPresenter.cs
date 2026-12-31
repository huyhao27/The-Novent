using System;
using System.Collections.Generic;
using Novent.Core.Requests;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Shared.Visuals;
using Novent.Gameplay.Shared.Workshop;
using Novent.UI.Screens;
using Novent.UI.Theme;

namespace Novent.UI.Station
{
    /// <summary>Refine, craft, make tools and upgrade, with what is missing and why.</summary>
    public sealed class WorkshopPresenter : ScreenPresenter
    {
        private const string Refine = "refine";
        private const string Craft = "craft";
        private const string Tools = "tools";
        private const string Upgrades = "upgrades";
        private const string NotEnough = "storage.not-enough";
        private const string NeedTally = "storage.need-tally";

        private static readonly string[] s_tabs = { Refine, Craft, Tools, Upgrades };

        private readonly IWorkshop _workshop;
        private readonly IEquipment _equipment;
        private readonly IStorage _storage;
        private readonly IMaterialPlanner _planner;
        private readonly IContentDatabase _content;
        private readonly IRequestChannel _requests;
        private readonly ItemPicker _picker = new();
        private string _tab = Refine;
        private int _count = 1;

        public WorkshopPresenter(
            UiText text,
            IScreenHost host,
            IWorkshop workshop,
            IEquipment equipment,
            IStorage storage,
            IMaterialPlanner planner,
            IContentDatabase content,
            IRequestChannel requests)
            : base(text, host)
        {
            _workshop = workshop;
            _equipment = equipment;
            _storage = storage;
            _planner = planner;
            _content = content;
            _requests = requests;
        }

        public override void Reset()
        {
            SelectTab(Refine);
        }

        public override void SelectTab(string id)
        {
            _tab = id;
            _count = 1;
            _picker.Clear();
        }

        public override void Select(string id)
        {
            if (_picker.Select(id))
            {
                _count = 1;
            }
        }

        public override void Step(int delta)
        {
            _count += delta;
        }

        public override ScreenModel Build()
        {
            var model = new ScreenModel
            {
                Title = Text.Get("ui.workshop.title"),
                Tally = Text.Tally(_storage.Tally),
                EmptyText = Text.Get("ui.workshop.empty")
            };
            foreach (var tab in s_tabs)
            {
                model.Tabs.Add(new ItemModel { Id = tab, Title = Text.Get("ui.workshop.tab." + tab), IsSelected = tab == _tab });
            }
            if (_tab == Upgrades)
            {
                BuildUpgrades(model);
            }
            else
            {
                BuildRecipes(model);
            }
            return model;
        }

        private void BuildRecipes(ScreenModel model)
        {
            foreach (var recipe in _content.Recipes.All)
            {
                if (TabOf(recipe) == _tab && _workshop.IsRecipeUnlocked(recipe.Id))
                {
                    model.Items.Add(RecipeRow(recipe));
                }
            }
            var selected = _picker.Mark(model.Items);
            if (selected != null)
            {
                DescribeRecipe(model, _content.Recipes.Get(selected.Id));
            }
        }

        private static string TabOf(RecipeDef recipe)
        {
            return recipe.Use switch
            {
                "Refine" => Refine,
                "Craft" => Craft,
                "Quest" or "Tool" => Tools,
                _ => null
            };
        }

        private ItemModel RecipeRow(RecipeDef recipe)
        {
            var row = new ItemModel { Id = recipe.Id, IconId = IconOf(recipe.OutputId), Title = Text.Name(recipe.OutputId) };
            if (_equipment.Owns(recipe.OutputId))
            {
                row.Value = Text.Get("ui.workshop.owned");
                row.Mark = ItemMark.Enough;
                return row;
            }
            var now = _workshop.CheckCraft(recipe.Id, 1, false);
            var refined = now.IsOk ? now : _workshop.CheckCraft(recipe.Id, 1, true);
            if (now.IsOk)
            {
                row.Value = Text.Get("ui.enough");
                row.Mark = ItemMark.Enough;
            }
            else if (refined.IsOk)
            {
                row.Value = Text.Get("ui.workshop.enough-refined");
                row.Mark = ItemMark.Warning;
            }
            else if (refined.Reason.Key == NotEnough)
            {
                row.Value = Text.Get("ui.missing");
                row.Mark = ItemMark.Missing;
            }
            else
            {
                row.Subtitle = Text.Reason(refined);
                row.Mark = ItemMark.Locked;
            }
            return row;
        }

        private void DescribeRecipe(ScreenModel model, RecipeDef recipe)
        {
            var isTool = _tab == Tools;
            var max = isTool ? 1 : Math.Max(1, _workshop.MaxCraftable(recipe.Id, true));
            _count = Math.Clamp(_count, 1, max);

            model.DetailIconId = IconOf(recipe.OutputId);
            model.DetailTitle = Text.Name(recipe.OutputId);
            model.DetailBody = isTool ? null : Text.Get("ui.storage.have", _storage.Count(recipe.OutputId));
            if (isTool && _equipment.Owns(recipe.OutputId))
            {
                model.DetailBody = Text.Get("ui.workshop.owned");
                return;
            }

            var canRefine = _workshop.CheckCraft(recipe.Id, _count, true).IsOk;
            var verdict = _workshop.CheckCraft(recipe.Id, _count, false);
            model.LinesTitle = Text.Get("ui.materials");
            if (VipOrder.IsSpecialRecipe(recipe.Id))
            {
                AddSpecialOrderMaterials(model.Lines, recipe);
            }
            else
            {
                MaterialLines.Add(model.Lines, Text, _storage, recipe.Inputs, _count, canRefine);
            }
            if (!isTool)
            {
                model.Stepper = new StepperModel
                {
                    Label = Text.Get("ui.quantity"),
                    Value = Text.Get("ui.count", _count),
                    CanDecrease = _count > 1,
                    CanIncrease = _count < max
                };
            }
            model.Primary = new ActionModel
            {
                Text = Text.Get("ui.workshop.craft"),
                IsEnabled = verdict.IsOk,
                Reason = !verdict.IsOk && canRefine ? Text.Get("ui.workshop.enough-refined") : Text.Reason(verdict),
                Pressed = () => Send(recipe, false)
            };
            if (canRefine && !verdict.IsOk)
            {
                model.Secondary = new ActionModel
                {
                    Text = Text.Get("ui.workshop.craft-missing"),
                    Pressed = () => AskToRefine(recipe)
                };
            }
        }

        private void AddSpecialOrderMaterials(List<ItemModel> lines, RecipeDef recipe)
        {
            foreach (var input in recipe.Inputs)
            {
                var isSpecimen = input.ItemId.StartsWith("DL-", StringComparison.Ordinal);
                var have = isSpecimen ? 0 : _storage.Count(input.ItemId);
                if (isSpecimen)
                {
                    foreach (var specimen in _storage.Specimens)
                    {
                        if (specimen.SpeciesId == input.ItemId && VipOrder.AcceptsQuality(recipe.Id, specimen.IsLive ? specimen.Stars : 0))
                        {
                            have++;
                        }
                    }
                }
                var title = Text.Name(input.ItemId);
                if (isSpecimen && recipe.Id == VipOrder.Sign)
                {
                    title = Text.Get("ui.workshop.special-live-three", title);
                }
                lines.Add(new ItemModel
                {
                    Id = input.ItemId, IconId = input.ItemId, Title = title,
                    Value = Text.HaveNeed(have, input.Quantity),
                    Mark = have >= input.Quantity ? ItemMark.Enough : ItemMark.Missing
                });
            }
        }

        private void AskToRefine(RecipeDef recipe)
        {
            var plan = _workshop.PlanCraft(recipe.Id, _count, true);
            var count = _count;
            Host.Confirm(new ConfirmModel
            {
                Title = Text.Get("ui.workshop.refine-title", Text.Name(recipe.OutputId)),
                Body = Text.Get("ui.workshop.refine-first", MaterialLines.List(Text, plan.Refined)) + "\n"
                    + Text.Get("ui.workshop.refine-cost", MaterialLines.List(Text, plan.Taken)),
                AcceptText = Text.Get("ui.workshop.craft"),
                Accepted = () =>
                {
                    _requests.Send(new CraftRequest { RecipeId = recipe.Id, Count = count, CanRefineMissing = true });
                    Host.Refresh();
                }
            });
        }

        private void Send(RecipeDef recipe, bool canRefine)
        {
            _requests.Send(new CraftRequest { RecipeId = recipe.Id, Count = _count, CanRefineMissing = canRefine });
        }

        private void BuildUpgrades(ScreenModel model)
        {
            var targets = new List<string>();
            foreach (var upgrade in _content.Upgrades.All)
            {
                if (!targets.Contains(upgrade.TargetId))
                {
                    targets.Add(upgrade.TargetId);
                    model.Items.Add(UpgradeRow(upgrade.TargetId));
                }
            }
            var selected = _picker.Mark(model.Items);
            if (selected != null)
            {
                DescribeUpgrade(model, selected.Id);
            }
        }

        private ItemModel UpgradeRow(string targetId)
        {
            var row = new ItemModel { Id = targetId, IconId = IconOf(targetId), Title = TargetName(targetId) };
            var next = NextUpgrade(targetId);
            if (next == null)
            {
                row.Value = Text.Get(UnavailableLabel(targetId));
                row.Mark = IsTool(targetId) && !_equipment.Owns(targetId) ? ItemMark.Locked : ItemMark.None;
                return row;
            }
            row.Subtitle = next.Effect;
            var verdict = _equipment.CheckUpgrade(next.Id);
            if (verdict.IsOk)
            {
                row.Value = Text.Get("ui.enough");
                row.Mark = ItemMark.Enough;
            }
            else if (CanRefine(next, verdict))
            {
                row.Value = Text.Get("ui.workshop.enough-refined");
                row.Mark = ItemMark.Warning;
            }
            else if (verdict.Reason.Key is NotEnough or NeedTally)
            {
                row.Value = Text.Get("ui.missing");
                row.Mark = ItemMark.Missing;
            }
            else
            {
                row.Subtitle = Text.Reason(verdict);
                row.Mark = ItemMark.Locked;
            }
            return row;
        }

        private void DescribeUpgrade(ScreenModel model, string targetId)
        {
            model.DetailIconId = IconOf(targetId);
            model.DetailTitle = TargetName(targetId);
            var next = NextUpgrade(targetId);
            if (next == null)
            {
                model.DetailBody = Text.Get(UnavailableLabel(targetId));
                return;
            }
            model.DetailBody = next.Effect;
            model.DetailNextIconId = HeldToolArt.UpgradedOf(targetId, next.ToLevel);
            model.LinesTitle = Text.Get("ui.materials");
            MaterialLines.Add(model.Lines, Text, _storage, _content.Recipes.Get(next.CostRecipeId).Inputs, 1, false);
            model.Lines.Add(new ItemModel
            {
                Id = "tally",
                Title = Text.Get("ui.price"),
                Value = Text.HaveNeed(_storage.Tally, next.Price),
                Mark = _storage.Tally >= next.Price ? ItemMark.Enough : ItemMark.Missing
            });
            var verdict = _equipment.CheckUpgrade(next.Id);
            var canRefine = CanRefine(next, verdict);
            var action = next.IsToolPurchase ? "ui.workshop.buy-tool" : "ui.workshop.upgrade";
            model.Primary = new ActionModel
            {
                Text = Text.Get(action),
                IsEnabled = verdict.IsOk,
                Reason = canRefine ? Text.Get("ui.workshop.enough-refined") : Text.Reason(verdict),
                IsShortOfTally = !verdict.IsOk && verdict.Reason.Key == NeedTally,
                Pressed = () => Upgrade(next, false)
            };
            if (canRefine)
            {
                model.Secondary = new ActionModel
                {
                    Text = Text.Get("ui.workshop.craft-missing"),
                    Pressed = () => AskToRefine(next, action)
                };
            }
        }

        private bool CanRefine(UpgradeDef upgrade, Verdict verdict)
        {
            return !verdict.IsOk && verdict.Reason.Key == NotEnough && _equipment.CheckUpgrade(upgrade.Id, true).IsOk;
        }

        private void AskToRefine(UpgradeDef upgrade, string action)
        {
            if (!CanRefine(upgrade, _equipment.CheckUpgrade(upgrade.Id)))
            {
                Host.Refresh();
                return;
            }
            var plan = _planner.Plan(_content.Recipes.Get(upgrade.CostRecipeId).Inputs, 1, true);
            Host.Confirm(new ConfirmModel
            {
                Title = Text.Get(upgrade.IsToolPurchase ? "ui.workshop.refine-buy-title" : "ui.workshop.refine-upgrade-title",
                    TargetName(upgrade.TargetId)),
                Body = Text.Get("ui.workshop.refine-first", MaterialLines.List(Text, plan.Refined)) + "\n"
                    + Text.Get("ui.workshop.refine-cost", MaterialLines.List(Text, plan.Taken)) + "\n"
                    + Text.Tally(upgrade.Price),
                AcceptText = Text.Get(action),
                Accepted = () =>
                {
                    Upgrade(upgrade, true);
                    Host.Refresh();
                }
            });
        }

        private void Upgrade(UpgradeDef upgrade, bool canRefineMissing)
        {
            _requests.Send(new UpgradeRequest { UpgradeId = upgrade.Id, CanRefineMissing = canRefineMissing });
            if (_equipment.LevelOf(upgrade.TargetId) >= upgrade.ToLevel)
            {
                var notice = upgrade.IsToolPurchase ? "ui.workshop.tool-bought" : "ui.workshop.upgraded";
                Host.Notify(new TextRef(notice, TargetName(upgrade.TargetId)));
            }
        }

        private UpgradeDef NextUpgrade(string targetId)
        {
            var level = _equipment.LevelOf(targetId);
            foreach (var upgrade in _content.Upgrades.All)
            {
                if (upgrade.TargetId == targetId && upgrade.FromLevel == level)
                {
                    return upgrade;
                }
            }
            return null;
        }

        private string IconOf(string id)
        {
            return UiIcons.OfTool(id, _equipment.LevelOf(id));
        }

        private string UnavailableLabel(string targetId)
        {
            return IsTool(targetId) && !_equipment.Owns(targetId) ? "ui.workshop.not-owned" : "ui.workshop.max-level";
        }

        private string TargetName(string targetId)
        {
            return IsTool(targetId) ? Text.Name(targetId) : Text.Get("ui.suit." + targetId);
        }

        private static bool IsTool(string targetId)
        {
            return targetId.StartsWith(GameIds.ToolPrefix, StringComparison.Ordinal);
        }
    }
}

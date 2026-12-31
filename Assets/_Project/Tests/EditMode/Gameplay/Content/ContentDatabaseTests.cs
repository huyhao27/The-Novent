using System;
using System.Collections.Generic;
using NUnit.Framework;
using Novent.Gameplay.Content;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Equipment;

namespace Novent.Tests.Gameplay.Content
{
    public class ContentDatabaseTests
    {
        private static ContentDatabase Database() => new(ProjectContent.Read("Tables", "*.csv"));

        private static GameText Texts() => new(ProjectContent.Read("Text", "*.csv"));

        private static bool IsThing(ContentDatabase database, string id)
        {
            return database.Items.TryGet(id, out _) || database.Equipment.TryGet(id, out _)
                || database.TradeProducts.TryGet(id, out _) || database.Creatures.TryGet(id, out _);
        }

        [Test]
        public void Load_ProjectTables_JoinsCreaturesLootAndRecipes()
        {
            var database = Database();

            var eel = database.Creatures.Get("DL-G05");
            Assert.That(eel.Attacks.Count, Is.EqualTo(2));
            Assert.That(eel.Attacks[0].Reaction, Is.Not.Null);
            Assert.That(database.LootTables.Get("LT-104").Groups[0].Entries.Count, Is.EqualTo(4));
            Assert.That(database.Recipes.Get("RCP-101").OutputId, Is.EqualTo("COM-101"));
            Assert.That(database.Recipes.Get("RCP-601").OutputId, Is.EqualTo("CGO-101"));
            Assert.That(database.Recipes.Get("RPR-KH04").OutputId, Is.Null);
            Assert.That(database.Weapon(GameIds.PlasmaTether, 2).Range, Is.EqualTo(8f));
            Assert.That(database.Mining(GameIds.PlasmaTether, 1), Is.Null);
            Assert.That(database.Number("CargoStats", "cargo_lv0", "CapacityKg"), Is.EqualTo(30f));
            Assert.That(database.Word("BossPhase", "BS-1-P1-N2", "FollowUpAttackSetID"), Is.EqualTo("scrapmaw_p1_follow_1"));
            Assert.That(database.TryNumber("BossPart", "BS-1-NEO", "PartHP", out _), Is.False);
            Assert.That(database.TryNumber("BossPart", "BS-1-LOI", "VulnerableDurationA", out _), Is.False);
            Assert.That(database.TryNumber("BossPart", "BS-1-LOI", "VulnerableDurationB", out _), Is.False);
        }

        [Test]
        public void Load_ScrapmawPatterns_ReadsLineBrakeAndBackstep()
        {
            var attacks = Database().Attacks;
            var stab = attacks.Get("scrapmaw_stab");
            Assert.That(stab.Type, Is.EqualTo("Line"));
            Assert.That(stab.Width, Is.EqualTo(1.6f));
            Assert.That(attacks.Get("scrapmaw_charge_long").WallStopGap, Is.EqualTo(1.5f));
            var ram = attacks.Get("scrapmaw_charge_wall");
            Assert.That(ram.WallStopGap, Is.Zero);
            Assert.That(ram.BackstepRun, Is.EqualTo(4f));
            Assert.That(ram.BackstepSpeed, Is.EqualTo(5f));
        }

        [Test]
        public void Load_ProjectTables_RecipeItemsAndOutputsExist()
        {
            var database = Database();

            foreach (var recipe in database.Recipes.All)
            {
                foreach (var input in recipe.Inputs)
                {
                    Assert.That(IsThing(database, input.ItemId), $"{recipe.Id} needs {input.ItemId}");
                }
                if (recipe.OutputId != null)
                {
                    Assert.That(IsThing(database, recipe.OutputId), $"{recipe.Id} makes {recipe.OutputId}");
                }
                Assert.That(recipe.OutputId != null || recipe.Use is "Repair" or "Engine" or "Upgrade",
                    $"{recipe.Id} makes nothing");
            }
        }

        [Test]
        public void Load_ProjectTables_LootShopAndSpawnReferencesExist()
        {
            var database = Database();

            foreach (var table in database.LootTables.All)
            {
                foreach (var group in table.Groups)
                {
                    foreach (var entry in group.Entries)
                    {
                        Assert.That(database.Items.TryGet(entry.ItemId, out _), $"{group.Id}: {entry.ItemId}");
                    }
                }
            }
            foreach (var entry in database.ShopEntries.All)
            {
                Assert.That(database.Items.TryGet(entry.ItemId, out _), $"{entry.Id}: {entry.ItemId}");
            }
            foreach (var entry in database.SpawnEntries.All)
            {
                var exists = entry.ContentType == "ResourceNode"
                    ? database.ResourceNodes.TryGet(entry.ContentId, out _)
                    : database.Creatures.TryGet(entry.ContentId, out _);
                Assert.That(exists, $"{entry.Id}: {entry.ContentId}");
            }
        }

        [Test]
        public void Load_ProjectTables_UpgradesRoomsAndStoryReferencesExist()
        {
            var database = Database();
            var suitParts = new[] { SuitPart.Oxygen, SuitPart.Cargo, SuitPart.Thruster, SuitPart.Suit };

            foreach (var upgrade in database.Upgrades.All)
            {
                Assert.That(database.Recipes.TryGet(upgrade.CostRecipeId, out _), upgrade.Id);
                Assert.That(database.Equipment.TryGet(upgrade.TargetId, out _)
                    || Array.IndexOf(suitParts, upgrade.TargetId) >= 0, upgrade.Id);
            }
            foreach (var room in database.Rooms.All)
            {
                Assert.That(database.Recipes.TryGet(room.RepairRecipeId, out _), room.Id);
                Assert.That(room.RequiredMilestoneId == null
                    || database.Milestones.TryGet(room.RequiredMilestoneId, out _), room.Id);
            }
            var scenes = new HashSet<string>();
            foreach (var line in database.Dialogue)
            {
                scenes.Add(line.SceneId);
            }
            foreach (var milestone in database.Milestones.All)
            {
                Assert.That(milestone.SceneId == null || scenes.Contains(milestone.SceneId), milestone.Id);
            }
        }

        [Test]
        public void Load_ProjectTexts_EveryShownIdHasAKey()
        {
            var database = Database();
            var texts = Texts();
            var keys = new List<string> { "creature." + GameIds.Boss };
            foreach (var item in database.Items.All) keys.Add("item." + item.Id);
            foreach (var product in database.TradeProducts.All) keys.Add("item." + product.Id);
            foreach (var tool in database.Equipment.All)
            {
                keys.Add("tool." + tool.Id);
                if (tool.BlueprintId != null) keys.Add("item." + tool.BlueprintId);
            }
            foreach (var creature in database.Creatures.All) keys.Add("creature." + creature.Id);
            foreach (var room in database.Rooms.All)
            {
                keys.Add("room." + room.Id);
                if (room.LockedReasonKey != null) keys.Add(room.LockedReasonKey);
                if (room.UnlocksKey != null) keys.Add(room.UnlocksKey);
            }
            foreach (var milestone in database.Milestones.All) keys.Add("milestone." + milestone.Id);
            foreach (var line in database.Dialogue)
            {
                keys.Add("line." + line.LineId);
                keys.Add("speaker." + line.SpeakerId);
            }

            Assert.That(keys.FindAll(key => !texts.Has(key)), Is.Empty);
        }

        [Test]
        public void Load_UnknownReference_NamesTableRowAndColumn()
        {
            var tables = ProjectContent.Read("Tables", "*.csv");
            tables["AttackPattern"] = tables["AttackPattern"].Replace(",light,", ",nope,");

            var error = Assert.Throws<InvalidOperationException>(() => new ContentDatabase(tables));

            Assert.That(error.Message,
                Does.Contain("AttackPattern").And.Contain("krill_charge").And.Contain("HitReactionProfileID"));
        }

        [Test]
        public void Get_UnknownId_Throws()
        {
            Assert.Throws<KeyNotFoundException>(() => Database().Items.Get("RES-999"));
        }
    }
}

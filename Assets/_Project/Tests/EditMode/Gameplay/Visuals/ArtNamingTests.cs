using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using Novent.Gameplay.Visuals.Art;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Visuals
{
    public sealed class ArtNamingTests
    {
        private static List<ArtRow> s_rows;
        private static Dictionary<(string, string, ArtRole), string> s_bindings;

        [OneTimeSetUp]
        public void LoadShippedManifest()
        {
            var folder = Path.Combine(Path.GetDirectoryName(ThisFile()), "../../../../Art/Placeholder");
            s_rows = ArtManifest.Parse(File.ReadAllText(Path.Combine(folder, "AssetManifest.csv")));
            s_bindings = new Dictionary<(string, string, ArtRole), string>();
            foreach (var binding in ArtNaming.Bind(s_rows))
            {
                s_bindings.Add((binding.Id, binding.State, binding.Role), binding.Row.Stem);
            }
            foreach (var row in s_rows)
            {
                if (!row.Path.Contains("Reference") && !row.Path.Contains("ConceptSheets") && !row.Path.Contains("UIScreens")
                    && !row.Path.Contains("_Shared"))
                {
                    Assert.That(File.Exists(Path.Combine(folder, row.Path)), Is.True, row.Path);
                }
            }
        }

        [TestCase("RES-101", "icon", "RES-101_HullShard_Icon")]
        [TestCase("RES-101", "world", "RES-101_HullShard_Icon")]
        [TestCase("SLV-102", "world", "SLV-102_IronVein_World")]
        [TestCase("SLV-102", "crack2", "SLV-102_IronVein_World_Crack2")]
        [TestCase("SLV-102", "used", "SLV-102_IronVein_World_Broken")]
        [TestCase("SLV-102", "default", "SLV-102_IronVein_World")]
        [TestCase("TOL-601", "held", "TOL-601_PlasmaTether_Held")]
        [TestCase("TOL-601", "default", "TOL-601_PlasmaTether_Icon")]
        [TestCase("DL-G01", "Calm", "DL-G01_Driftmoth_Drift")]
        [TestCase("DL-G01", "Fleeing", "DL-G01_Driftmoth_Flee")]
        [TestCase("DL-G01", "Telegraphing", "DL-G01_Driftmoth_Alert")]
        [TestCase("DL-G05", "Attacking", "DL-G05_ArcEel_Attack")]
        [TestCase("DL-G05", "Attack2", "DL-G05_ArcEel_Attack2")]
        [TestCase("BS-1", "default", "BS-1_Scrapmaw_Phase1")]
        [TestCase("BS-1", "Phase2_Attack_Left", "BS-1_Scrapmaw_Phase2_Attack_Left")]
        [TestCase("BS-1/AnchorS", "cracked", "BS-1_Scrapmaw_AnchorS_Cracked")]
        [TestCase("BS-1:NEO-N", "broken", "BS-1_Scrapmaw_AnchorN_Broken")]
        [TestCase("ingrid_tap_trung", "default", "CHR_Ingrid_Portrait_Focused")]
        [TestCase("BS-1/Core", "default", "BS-1_Scrapmaw_Core")]
        [TestCase("H01", "default", "ENV-28_DriftingDebris_A")]
        [TestCase("H03", "NXNZ", "ENV-31_VentJetNozzle_NXNZ_A")]
        [TestCase("Beacon", "on", "ENV-26_RecallBeacon_On_A")]
        [TestCase("Beacon", "default", "ENV-26_RecallBeacon_A")]
        [TestCase("OxygenCache", "used", "ENV-27_OxygenCache_Used_A")]
        [TestCase("KH05", "repaired", "KH05_Workshop_Repaired")]
        [TestCase("KH05", "default", "KH05_Workshop_Broken")]
        [TestCase("ENG1", "broken", "KH13_MainEngine_Broken")]
        [TestCase("Portrait/Ingrid", "Annoyed", "CHR_Ingrid_Portrait_Annoyed")]
        [TestCase("Linh", "talk", "CHR_Linh_Talk")]
        [TestCase("POD-LINH", "default", "POD_Linh")]
        [TestCase("UI_ButtonPrimary", "pressed", "UI_ButtonPrimary_Pressed")]
        [TestCase("UI_PanelMain", "default", "UI_PanelMain")]
        [TestCase("PORT_Fabricator", "hot", "PORT_Fabricator_Hot")]
        public void Bind_ShippedManifest_MapsGameIds(string id, string state, string stem)
        {
            Assert.That(s_bindings.TryGetValue((id, state, ArtRole.Sprite), out var found), Is.True, id + " " + state);
            Assert.That(found, Is.EqualTo(stem));
        }

        [TestCase("Wreck", "B", ArtRole.TopTexture, "VL_Wreck_Top_B")]
        [TestCase("Wreck", "default", ArtRole.SideTexture, "VL_Wreck_Side_A")]
        [TestCase("Hull", "C", ArtRole.SideTexture, "ENV-03_CradleHull_Side_C")]
        [TestCase("KeelFloor", "default", ArtRole.TopTexture, "VL_Keel_Floor")]
        [TestCase("PortWall", "default", ArtRole.SideTexture, "PORT_Wall_Side")]
        public void Bind_ShippedManifest_MapsSolidTextures(string id, string state, ArtRole role, string stem)
        {
            Assert.That(s_bindings.TryGetValue((id, state, role), out var found), Is.True, id + " " + state);
            Assert.That(found, Is.EqualTo(stem));
        }

        [Test]
        public void Bind_AsteroidArt_HasSixVariants()
        {
            foreach (var variant in new[] { "A", "B", "C", "D", "E", "F", "default" })
            {
                Assert.That(s_bindings.ContainsKey(("Asteroid", variant, ArtRole.Sprite)), Is.True, variant);
            }
        }

        [Test]
        public void Bind_DialogueTable_EveryPortraitExceptStationVoiceHasArt()
        {
            var table = CsvTable.Parse(File.ReadAllText(Path.Combine(
                Path.GetDirectoryName(ThisFile()), "../../../../Content/Tables/Dialogue.csv")));
            for (var i = 0; i < table.Count; i++)
            {
                var id = table.Get(i, "PortraitID");
                // Ember, the player, speaks without a portrait.
                if (id != "ember" && id != "")
                {
                    Assert.That(s_bindings.ContainsKey((id, "default", ArtRole.Sprite)), Is.True, id);
                }
            }
        }

        [Test]
        public void ImportRules_ByRow_SeparateTexturesFromSprites()
        {
            var top = s_rows.Find(row => row.Stem == "ENV-03_CradleHull_Top_A");
            var decal = s_rows.Find(row => row.Stem == "VL_Decal_Hole");
            var icon = s_rows.Find(row => row.Stem == "RES-101_HullShard_Icon");
            var asteroid = s_rows.Find(row => row.Stem == "ENV-07_Asteroid_A");

            Assert.That(ArtImportRules.Repeats(top), Is.True);
            Assert.That(ArtImportRules.PixelsPerUnit(top), Is.EqualTo(216f));
            Assert.That(ArtImportRules.IsTexture(decal) && !ArtImportRules.Repeats(decal), Is.True);
            Assert.That(ArtImportRules.IsScreenArt(icon), Is.True);
            Assert.That(ArtImportRules.PixelsPerUnit(icon), Is.EqualTo(256f));
            Assert.That(ArtImportRules.IsTexture(asteroid) || ArtImportRules.IsScreenArt(asteroid), Is.False);
            Assert.That(asteroid.Footprint.x, Is.EqualTo(6f));
        }

        [Test]
        public void Parse_QuotedCellsAndRoomPolygon_AreRead()
        {
            var rows = ArtManifest.Parse("File,Kind,Width,Height,Footprint,RoomPosition\n"
                + "Art/X/a.png,room,10,20,\"[[1, 2], [4, 2], [4, 7]]\",\"[1, 2]\"\n");

            Assert.That(rows[0].Path, Is.EqualTo("X/a.png"));
            Assert.That(rows[0].Footprint.x, Is.EqualTo(3f));
            Assert.That(rows[0].Footprint.y, Is.EqualTo(5f));
            Assert.That(rows[0].RoomPosition.y, Is.EqualTo(2f));
        }

        private static string ThisFile([CallerFilePath] string path = null)
        {
            return path;
        }
    }
}

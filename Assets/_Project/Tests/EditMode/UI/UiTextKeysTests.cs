using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Novent.Gameplay.Content;
using Novent.Gameplay.Shared.Interaction;
using Novent.Tests.UI.Fakes;
using Novent.UI.Hints;
using Novent.UI.Map;
using Novent.UI.Menu;
using Novent.UI.Port;
using Novent.UI.Screens;
using NUnit.Framework;

namespace Novent.Tests.UI
{
    /// <summary>The game shows the bare key when a text is missing, which nobody notices until they open that screen.</summary>
    public class UiTextKeysTests
    {
        private static readonly Regex s_literal = new("\"(ui\\.[A-Za-z0-9_.-]*[A-Za-z0-9_-])\"");
        private static readonly Regex s_prefix = new("\"(ui\\.[A-Za-z0-9_.-]*\\.)\"");

        private GameText _text;

        [SetUp]
        public void SetUp()
        {
            _text = ShippedContent.Text();
        }

        [Test]
        public void Code_EveryLiteralKey_HasText()
        {
            var missing = new SortedSet<string>();
            foreach (var key in Scan(s_literal))
            {
                if (!_text.Has(key))
                {
                    missing.Add(key);
                }
            }

            Assert.That(missing, Is.Empty, "Add these to Content/Text/ui.csv");
        }

        [Test]
        public void Code_EveryKeyInUiCsv_IsUsed()
        {
            var literals = Scan(s_literal);
            var prefixes = Scan(s_prefix);
            var unused = new List<string>();
            foreach (var row in CsvTable.Parse("ui", ShippedContent.TextFiles()["ui"]))
            {
                var key = row.Id;
                var isBuilt = false;
                foreach (var prefix in prefixes)
                {
                    isBuilt |= key.StartsWith(prefix, StringComparison.Ordinal);
                }
                if (!isBuilt && !literals.Contains(key))
                {
                    unused.Add(key);
                }
            }

            Assert.That(unused, Is.Empty, "Nothing shows these texts any more");
        }

        [TestCase(typeof(MachineState), "ui.port.machine.")]
        [TestCase(typeof(PlayMode), "ui.play-mode.")]
        [TestCase(typeof(PictureQuality), "ui.quality.")]
        [TestCase(typeof(InteractionButton), "ui.key.")]
        public void EnumKeys_EveryValue_HasText(Type type, string prefix)
        {
            foreach (var name in Enum.GetNames(type))
            {
                Assert.That(_text.Has(prefix + name), Is.True, prefix + name);
            }
        }

        [Test]
        public void LegendKeys_EverySignOnTheMap_HasText()
        {
            foreach (MapSign sign in Enum.GetValues(typeof(MapSign)))
            {
                // Places carry their own name on the map and have no legend line.
                if (sign != MapSign.Place)
                {
                    Assert.That(_text.Has("ui.map.legend." + sign), Is.True, sign.ToString());
                }
            }
        }

        [Test]
        public void HintKeys_EveryStep_HasText()
        {
            var isHolding = new HintFacts { IsHoldingDrill = true };
            var isNotHolding = new HintFacts();
            foreach (var step in HintSteps.All)
            {
                Assert.That(_text.Has("ui.hint." + (step.TextId?.Invoke(isHolding) ?? step.Id)), Is.True, step.Id);
                Assert.That(_text.Has("ui.hint." + (step.TextId?.Invoke(isNotHolding) ?? step.Id)), Is.True, step.Id);
            }
        }

        [TestCase("ui.chapter.", "trips days trades rank")]
        [TestCase("ui.character.", "viet niamh")]
        [TestCase("ui.evening.", "trade night sleep")]
        [TestCase("ui.help.", "fly fly.body tools tools.body home home.body")]
        [TestCase("ui.keys.", "0 0.action")]
        [TestCase("ui.menu.", "continue new worlds join how settings quit")]
        [TestCase("ui.notebook.tab.", "goals creatures recipes help")]
        [TestCase("ui.pause.", "resume notebook settings abandon to-menu")]
        [TestCase("tradeviews.dock.", "unrepaired stuck")]
        [TestCase("ui.port.service.", "recharge hull diagnosis offered accepted leaks sealed missed wrong")]
        [TestCase("ui.port.ship.", "TA01 TA02 unknown")]
        [TestCase("ui.settings.", "full-screen brightness quality scale volume music effects warnings voice hold hints motion flicker page.picture page.sound page.controls page.support")]
        [TestCase("ui.storage.group.", "all materials parts live dead supplies")]
        [TestCase("ui.suit.", "Oxygen Cargo Thruster Suit")]
        [TestCase("ui.workshop.tab.", "refine craft tools upgrades")]
        public void BuiltKeys_EveryIdTheScreensUse_HasText(string prefix, string ids)
        {
            foreach (var id in ids.Split(' '))
            {
                Assert.That(_text.Has(prefix + id), Is.True, prefix + id);
            }
        }

        [TestCase("ui.port.dock.", "ship jammed empty docking undocking")]
        [TestCase("tradeviews.dock.", "empty docking leaving taken")]
        public void DockKeys_RemovedLabels_HaveNoText(string prefix, string ids)
        {
            foreach (var id in ids.Split(' '))
            {
                Assert.That(_text.Has(prefix + id), Is.False, prefix + id);
            }
        }

        [TestCase("ItemDefinition")]
        [TestCase("CreatureDefinition")]
        [TestCase("TradeProduct")]
        public void Name_EveryIdInTheTable_IsNotTheBareKey(string table)
        {
            var names = new UiText(_text);
            foreach (var row in ShippedContent.Tables().Rows(table))
            {
                Assert.That(names.Name(row.Id), Does.Not.Contain(row.Id));
            }
        }

        [Test]
        public void Dialogue_EveryLineAndSpeaker_HasText()
        {
            foreach (var line in ShippedContent.Tables().Dialogue)
            {
                Assert.That(_text.Has("line." + line.LineId), Is.True, line.LineId);
                Assert.That(_text.Has("speaker." + line.SpeakerId), Is.True, line.SpeakerId);
            }
        }

        [Test]
        public void PromptKeys_EveryKindOfInteraction_HasText()
        {
            foreach (var field in typeof(InteractionKinds).GetFields())
            {
                var kind = (string)field.GetValue(null);
                Assert.That(_text.Has("prompt." + kind) || _text.Has("ui.prompt." + kind), Is.True, kind);
            }
        }

        private static HashSet<string> Scan(Regex pattern)
        {
            var keys = new HashSet<string>();
            foreach (var folder in new[] { "UI", Path.Combine("Editor", "UI") })
            {
                foreach (var path in Directory.GetFiles(Path.Combine(ScriptsFolder(), folder), "*.cs", SearchOption.AllDirectories))
                {
                    foreach (Match match in pattern.Matches(File.ReadAllText(path)))
                    {
                        keys.Add(match.Groups[1].Value);
                    }
                }
            }
            return keys;
        }

        private static string ScriptsFolder([CallerFilePath] string source = "")
        {
            return Path.GetFullPath(Path.Combine(Path.GetDirectoryName(source), "..", "..", "..", "Scripts"));
        }
    }
}

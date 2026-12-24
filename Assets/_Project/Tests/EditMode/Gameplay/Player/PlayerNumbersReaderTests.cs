using System.Collections.Generic;
using System.Reflection;
using Novent.Gameplay.Content;
using Novent.Gameplay.Player;
using Novent.Tests.Gameplay.Content;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Player
{
    public sealed class PlayerNumbersReaderTests
    {
        [Test]
        public void Read_ProjectContent_MatchesTheDefaultsTestsRunWith()
        {
            var defaults = new PlayerNumbers();

            var numbers = new PlayerNumbersReader(Database(), Map()).Read();

            foreach (var field in typeof(PlayerNumbers).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                Assert.That(field.GetValue(numbers), Is.EqualTo(field.GetValue(defaults)), field.Name);
            }
        }

        [Test]
        public void Read_NumberInBothSources_TakesTheTable()
        {
            var tables = ProjectContent.Read("Tables", "*.csv");
            tables["ThamSoDon"] = tables["ThamSoDon"].Replace(
                "OxygenProfile,oxy_lv0,BaseConsumption,1,", "OxygenProfile,oxy_lv0,BaseConsumption,3,");

            var numbers = new PlayerNumbersReader(new ContentDatabase(tables), Map()).Read();

            Assert.That(numbers.OxygenPerSecond, Is.EqualTo(3f));
        }

        [Test]
        public void Read_NumberMissingEverywhere_ThrowsItsName()
        {
            var map = Map().Replace("\"RopeLength\"", "\"Renamed\"");

            Assert.That(
                () => new PlayerNumbersReader(Database(), map).Read(),
                Throws.TypeOf<KeyNotFoundException>().With.Message.Contains("TowProfile.RopeLength"));
        }

        private static ContentDatabase Database()
        {
            return new ContentDatabase(ProjectContent.Read("Tables", "*.csv"));
        }

        private static string Map()
        {
            return ProjectContent.Read("Maps", "*.json")[PlayerNumbersReader.MapFile];
        }
    }
}

using System.Reflection;
using Novent.Gameplay.Hazards;
using Novent.Tests.Gameplay.Content;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Hazards
{
    public sealed class HazardProfileReaderTests
    {
        [Test]
        public void Read_ProjectMap_GivesTheThreeHazardsWithProposedNumbersFilledIn()
        {
            var json = ProjectContent.Read("Maps", "*.json")[HazardProfileReader.MapFile];
            var expected = TestHazards.All;

            var profiles = new HazardProfileReader(json).Read();

            Assert.That(profiles.Keys, Is.EquivalentTo(expected.Keys));
            foreach (var id in expected.Keys)
            {
                foreach (var property in typeof(HazardProfile).GetProperties(BindingFlags.Public | BindingFlags.Instance))
                {
                    Assert.That(
                        property.GetValue(profiles[id]), Is.EqualTo(property.GetValue(expected[id])), $"{id}.{property.Name}");
                }
            }
        }
    }
}

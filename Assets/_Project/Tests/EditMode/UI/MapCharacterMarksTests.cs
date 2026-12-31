using Novent.Gameplay.Shared.Visuals;
using Novent.UI.Map;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.UI
{
    public sealed class MapCharacterMarksTests
    {
        [TestCase(VisualIds.CharacterViet, "UI_Map_Self_Viet", 0xF2, 0x6B, 0x1D)]
        [TestCase(VisualIds.CharacterNiamh, "UI_Map_Self_Niamh", 0xD6, 0x30, 0x9B)]
        [TestCase(VisualIds.CharacterJonas, "UI_Map_Self_Jonas", 0x1F, 0xB5, 0xD6)]
        [TestCase(VisualIds.CharacterMei, "UI_Map_Self_Mei", 0xD8, 0xE2, 0x1F)]
        public void Icon_Character_UsesWebArtworkAndColor(string id, string icon, byte r, byte g, byte b)
        {
            Assert.That(MapCharacterMarks.Icon(id), Is.EqualTo(icon));
            Assert.That(CharacterRoster.AccentOf(id), Is.EqualTo(new Color32(r, g, b, 255)));
        }
    }
}

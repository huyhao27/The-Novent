using System.Collections.Generic;
using Novent.Gameplay.Shared.Visuals;
using Novent.Tests.UI.Fakes;
using Novent.UI.Menu;
using Novent.UI.Screens;
using NUnit.Framework;

namespace Novent.Tests.UI
{
    public sealed class CreateWorldPanelTests
    {
        [TestCase(0, VisualIds.CharacterViet, "Việt", 3, "MENU_Poster_Viet", 70)]
        [TestCase(1, VisualIds.CharacterNiamh, "Niamh", 4, "MENU_Poster_Niamh", 521)]
        [TestCase(2, VisualIds.CharacterJonas, "Jonas", 32, "MENU_Poster_Jonas", 972)]
        [TestCase(3, VisualIds.CharacterMei, "Mei", 4, "MENU_Poster_Mei", 1423)]
        public void Card_HasTheWebOrderPosterAndSelectedOffset(int index, string id, string name, int corners, string poster, float x)
        {
            var text = new UiText(ShippedContent.Text());
            var cards = new List<ItemModel>();
            CharacterCards.Add(cards, text, id);
            var bounds = CreateWorldPanel.CardBounds(index, false);

            Assert.That(cards.Count, Is.EqualTo(4));
            Assert.That(cards[index].Id, Is.EqualTo(id));
            Assert.That(cards[index].IsSelected, Is.True);
            Assert.That(cards.FindAll(card => card.IsSelected).Count, Is.EqualTo(1));
            Assert.That(CharacterCards.Title(text, index), Is.EqualTo(name));
            Assert.That(CharacterCards.Sign(index).Corners, Is.EqualTo(corners));
            Assert.That(CharacterCards.Poster(index), Is.EqualTo(poster));
            Assert.That(bounds.x, Is.EqualTo(x));
            Assert.That(bounds.width, Is.EqualTo(427));
            Assert.That(bounds.height, Is.EqualTo(640));
            Assert.That(CreateWorldPanel.CardBounds(index, true).y, Is.EqualTo(bounds.y - 14));
            Assert.That(text.Get("ui.character.same"), Is.EqualTo("Bốn người bay và làm việc như nhau."));
        }
    }
}

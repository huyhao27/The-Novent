using System;
using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Visuals;
using NUnit.Framework;

namespace Novent.Tests.UI
{
    public sealed class CharacterRosterTests
    {
        [TestCase(0, VisualIds.CharacterViet)]
        [TestCase(1, VisualIds.CharacterNiamh)]
        [TestCase(2, VisualIds.CharacterJonas)]
        [TestCase(3, VisualIds.CharacterMei)]
        public void OfPlayer_HostAssignmentWinsOverTheLocalPreference(int wireValue, string id)
        {
            var session = new Session();
            var choice = new Preference();

            Assert.That(CharacterRoster.IndexOf(id), Is.EqualTo(wireValue));
            session.Assigned = CharacterRoster.At(wireValue);
            Assert.That(CharacterRoster.OfPlayer(session, choice, PlayerId.Local), Is.EqualTo(id));
            Assert.That(CharacterRoster.OfPlayer(session, choice, new PlayerId(1)), Is.EqualTo(id));
        }

        [Test]
        public void OfPlayer_BeforeAnAssignmentArrives_UsesLocalPreferenceOnlyForSelf()
        {
            var session = new Session();
            var choice = new Preference();

            Assert.That(CharacterRoster.OfPlayer(session, choice, PlayerId.Local), Is.EqualTo(VisualIds.CharacterMei));
            Assert.That(CharacterRoster.OfPlayer(session, choice, new PlayerId(1)), Is.EqualTo(VisualIds.CharacterViet));
            session.Assigned = VisualIds.CharacterJonas;
            Assert.That(CharacterRoster.OfPlayer(session, choice, new PlayerId(1)), Is.EqualTo(VisualIds.CharacterJonas));
        }

        private sealed class Preference : ICharacterChoice
        {
            public string LocalCharacterId => VisualIds.CharacterMei;
        }

        private sealed class Session : INetSession, ICharacterAssignments
        {
            public string Assigned;
            public bool IsHost => false;
            public PlayerId LocalPlayer => PlayerId.Local;
            public IReadOnlyList<PlayerId> Players => Array.Empty<PlayerId>();
            public int WorldSeed => 164;
            public event Action<PlayerId> PlayerJoined { add { } remove { } }
            public event Action<PlayerId> PlayerLeft { add { } remove { } }

            public bool TryGetCharacter(PlayerId player, out string id)
            {
                id = Assigned;
                return id != null;
            }
        }
    }
}

using Novent.Core.Session;
using Novent.Tests.UI.Fakes;
using Novent.UI.Menu;
using NUnit.Framework;

namespace Novent.Tests.UI
{
    public class MenuRulesTests
    {
        [Test]
        public void JoinTarget_Letters_AreARoomCode()
        {
            Assert.That(JoinTarget.TryRead(" k7m2qx ", out var target), Is.True);
            Assert.That(target.IsAddress, Is.False);
            Assert.That(target.Code, Is.EqualTo("K7M2QX"));
        }

        [TestCase("192.168.1.5", "192.168.1.5", ISessionLauncher.DefaultPort)]
        [TestCase("192.168.1.5:9000", "192.168.1.5", 9000)]
        [TestCase("localhost", "localhost", ISessionLauncher.DefaultPort)]
        public void JoinTarget_Address_ReadsHostAndPort(string input, string address, int port)
        {
            Assert.That(JoinTarget.TryRead(input, out var target), Is.True);
            Assert.That(target.Address, Is.EqualTo(address));
            Assert.That((int)target.Port, Is.EqualTo(port));
        }

        [TestCase("")]
        [TestCase("  ")]
        [TestCase("host:port")]
        [TestCase(":7777")]
        [TestCase("1.2.3.4:99999")]
        public void JoinTarget_Broken_IsRefused(string input)
        {
            Assert.That(JoinTarget.TryRead(input, out _), Is.False);
        }

        [Test]
        public void WorldName_EmptyOrTaken_SaysWhy()
        {
            var worlds = new FakeWorlds("Ember");

            Assert.That(WorldNameRules.Check(worlds, " ").Reason.Key, Is.EqualTo("ui.create.no-name"));
            Assert.That(WorldNameRules.Check(worlds, "ember ").Reason.Key, Is.EqualTo("ui.create.name-used"));
            Assert.That(WorldNameRules.Check(worlds, "Lantern").IsOk, Is.True);
        }

        [Test]
        public void WorldName_Suggestion_IsTheFirstFreeOne()
        {
            Assert.That(WorldNameRules.Suggest(new FakeWorlds("Ember", "Ember 2"), "Ember"), Is.EqualTo("Ember 3"));
        }
    }
}

using System;
using System.Collections.Generic;
using NUnit.Framework;
using Novent.Gameplay.Content;
using Novent.Gameplay.Shared.Common;

namespace Novent.Tests.Gameplay.Content
{
    public class GameTextTests
    {
        private static GameText Texts(string csv) => new(new Dictionary<string, string> { { "a", csv } });

        [Test]
        public void Get_NestedTextRef_ResolvesBothLines()
        {
            var texts = Texts("Key,Text\nneed,Need {0}\nthing,a drill");

            Assert.That(texts.Get(new TextRef("need", new TextRef("thing"))), Is.EqualTo("Need a drill"));
        }

        [Test]
        public void Get_MissingKey_ReturnsTheKey()
        {
            Assert.That(Texts("Key,Text").Get("no.key"), Is.EqualTo("no.key"));
        }

        [Test]
        public void Get_WebParameters_PreservesSourceAndFormatsInFirstUseOrder()
        {
            var texts = Texts("Key,Text\nclock,Còn {m}:{s} ({m})");

            Assert.That(texts.Get("clock"), Is.EqualTo("Còn {m}:{s} ({m})"));
            Assert.That(texts.Get("clock", 1, "04"), Is.EqualTo("Còn 1:04 (1)"));
        }

        [Test]
        public void Constructor_SameKeyTwoWordings_Throws()
        {
            var files = new Dictionary<string, string> { { "a", "Key,Text\nk,one" }, { "b", "Key,Text\nk,two" } };

            Assert.Throws<InvalidOperationException>(() => new GameText(files));
        }
    }
}

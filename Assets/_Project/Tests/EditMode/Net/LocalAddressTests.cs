using Novent.Net;
using NUnit.Framework;

namespace Novent.Tests.Net
{
    public class LocalAddressTests
    {
        [TestCase("192.168.1.20", "192.168.1.20")]
        [TestCase("  10.0.0.5 ", "10.0.0.5")]
        [TestCase("localhost", "127.0.0.1")]
        [TestCase("LocalHost", "127.0.0.1")]
        public void NormalizeJoinAddress_Valid_ReturnsIPv4(string typed, string expected)
        {
            Assert.That(LocalAddress.NormalizeJoinAddress(typed), Is.EqualTo(expected));
        }

        [TestCase("1")]
        [TestCase("abc")]
        [TestCase("::1")]
        [TestCase("")]
        [TestCase(null)]
        public void NormalizeJoinAddress_Invalid_ReturnsNull(string typed)
        {
            Assert.That(LocalAddress.NormalizeJoinAddress(typed), Is.Null);
        }

        [Test]
        public void FindLanIPv4_ReturnsParsableAddress()
        {
            Assert.That(LocalAddress.NormalizeJoinAddress(LocalAddress.FindLanIPv4()), Is.Not.Null);
        }
    }
}

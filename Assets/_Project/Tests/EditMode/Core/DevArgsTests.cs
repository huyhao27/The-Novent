using Novent.Core.Session;
using NUnit.Framework;

namespace Novent.Tests.Core
{
    public sealed class DevArgsTests
    {
        [Test]
        public void Parse_AllSwitches_AmongUnitysOwn()
        {
            var args = DevArgs.Parse(new[]
            {
                "Novent.exe", "-screen-width", "800", "-novent-join", "127.0.0.1", "7778",
                "-novent-profile", "khach", "-novent-saves", "F:/tmp/khach", "-novent-host", "Chu"
            });

            Assert.That(args.JoinAddress, Is.EqualTo("127.0.0.1"));
            Assert.That(args.JoinPort, Is.EqualTo((ushort)7778));
            Assert.That(args.Profile, Is.EqualTo("khach"));
            Assert.That(args.SavesFolder, Is.EqualTo("F:/tmp/khach"));
            Assert.That(args.HostWorld, Is.EqualTo("Chu"));
            Assert.That(args.IsAny, Is.True);
        }

        [Test]
        public void Parse_JoinWithoutPortOrValue_KeepsTheDefaults()
        {
            var args = DevArgs.Parse(new[] { "-novent-join", "10.0.0.2", "-novent-profile" });

            Assert.That(args.JoinPort, Is.EqualTo(ISessionLauncher.DefaultPort));
            Assert.That(args.Profile, Is.Null);
            Assert.That(DevArgs.Parse(new[] { "Novent.exe" }).IsAny, Is.False);
        }
    }
}

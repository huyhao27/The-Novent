using System.IO;
using System.Text;
using Novent.Gameplay.Gear;
using Novent.Gameplay.Gear.Cargo;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Storage;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Gear
{
    public class CargoSyncTests
    {
        [Test]
        public void Drop_PickedOnTheHost_IsGoneForTheClient()
        {
            var host = new GroundDrops(GearRig.Content, new GearSettings());
            var guest = new GroundDrops(GearRig.Content, new GearSettings());
            host.Add("belt", new UnityEngine.Vector2(1f, 2f), new ItemAmount("RES-101", 3));
            Send(host, guest);
            Assert.That(guest.All[0].Item.Quantity, Is.EqualTo(3));

            host.Remove(host.All[0]);
            Send(host, guest);

            Assert.That(guest.All, Is.Empty);
        }

        private static void Send(GroundDrops from, GroundDrops to)
        {
            var bytes = new MemoryStream();
            using (var writer = new BinaryWriter(bytes, Encoding.UTF8, true))
            {
                from.Write(writer);
            }

            bytes.Position = 0;
            to.Read(new BinaryReader(bytes));
        }

        [Test]
        public void Write_ThenRead_GivesTheSameSpecimen()
        {
            var specimen = new Specimen
            {
                Id = "1/S:0", SpeciesId = "DL-G01", WeightGrams = 1230, IsLive = true, Stars = 3
            };
            var bytes = new MemoryStream();
            using (var writer = new BinaryWriter(bytes, Encoding.UTF8, true))
            {
                CargoHold.Write(writer, specimen);
            }

            bytes.Position = 0;

            Assert.That(CargoHold.ReadSpecimen(new BinaryReader(bytes)), Is.EqualTo(specimen));
        }
    }
}

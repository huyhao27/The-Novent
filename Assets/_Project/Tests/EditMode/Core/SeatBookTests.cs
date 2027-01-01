using Novent.Core.Session;
using NUnit.Framework;

namespace Novent.Tests.Core
{
    public sealed class SeatBookTests
    {
        private readonly struct Taken
        {
            public Taken(bool isIn, PlayerId id, int seat)
            {
                IsIn = isIn;
                Id = id;
                Seat = seat;
            }

            public bool IsIn { get; }
            public PlayerId Id { get; }
            public int Seat { get; }
        }

        private static Taken Join(SeatBook book, string profile, double now)
        {
            var isIn = book.TryJoin(profile, now, out var id, out var seat);
            return new Taken(isIn, id, seat);
        }

        [Test]
        public void Join_InOrder_GivesSeatsAndIdsUntilFull()
        {
            var book = new SeatBook(2);

            var host = Join(book, "a", 0);
            var guest = Join(book, "b", 1);

            Assert.That((host.Id, host.Seat), Is.EqualTo((PlayerId.Local, 1)));
            Assert.That((guest.Id, guest.Seat), Is.EqualTo((new PlayerId(1), 2)));
            Assert.That(Join(book, "c", 2).IsIn, Is.False);
        }

        [Test]
        public void Return_InTime_TakesTheSameSeatBack()
        {
            var book = new SeatBook(2);
            Join(book, "a", 0);
            var guest = Join(book, "b", 0);
            book.Leave("b", 10);

            Assert.That(Join(book, "c", 11).IsIn, Is.False, "the seat is held");
            var back = Join(book, "b", 10 + SeatBook.HoldSeconds);

            Assert.That((back.Id, back.Seat), Is.EqualTo((guest.Id, guest.Seat)));
        }

        [Test]
        public void Return_TooLate_FreesTheSeatButNeverTheId()
        {
            var book = new SeatBook(2);
            Join(book, "a", 0);
            var guest = Join(book, "b", 0);
            book.Leave("b", 10);

            var other = Join(book, "c", 11 + SeatBook.HoldSeconds);

            Assert.That(other.Seat, Is.EqualTo(guest.Seat));
            Assert.That(other.Id, Is.Not.EqualTo(guest.Id), "nobody inherits another player's things");
            Assert.That(Join(book, "b", 30).IsIn, Is.False);
        }
    }
}

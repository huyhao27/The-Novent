using System;
using System.Collections.Generic;

namespace Novent.Core.Session
{
    /// <summary>
    /// The host's book of the room, by machine profile rather than connection id. A profile keeps
    /// its PlayerId for the whole session, so what the game holds for a player is theirs again when
    /// they come back; its seat waits HoldSeconds after a drop and is then free for someone else.
    /// </summary>
    public sealed class SeatBook
    {
        public const double HoldSeconds = 15d;

        private sealed class Member
        {
            public PlayerId Id;
            public int Seat;
            public double? LeftAt;
        }

        private readonly Dictionary<string, Member> _members = new();
        private readonly int _capacity;
        private ulong _nextId;

        public SeatBook(int capacity)
        {
            _capacity = Math.Max(1, capacity);
        }

        /// <summary>False when every seat is taken or still held for someone.</summary>
        /// <param name="now">Seconds on a clock that only goes forward.</param>
        public bool TryJoin(string profile, double now, out PlayerId id, out int seat)
        {
            foreach (var other in _members.Values)
            {
                if (other.LeftAt is { } left && now - left > HoldSeconds)
                {
                    other.Seat = 0;
                }
            }
            _members.TryGetValue(profile, out var member);
            var free = member is { Seat: > 0 } ? member.Seat : FirstFree();
            if (free == 0)
            {
                id = default;
                seat = 0;
                return false;
            }
            if (member == null)
            {
                _members[profile] = member = new Member { Id = new PlayerId(_nextId++) };
            }
            member.Seat = free;
            member.LeftAt = null;
            id = member.Id;
            seat = free;
            return true;
        }

        public void Leave(string profile, double now)
        {
            if (_members.TryGetValue(profile, out var member))
            {
                member.LeftAt = now;
            }
        }

        private int FirstFree()
        {
            for (var seat = 1; seat <= _capacity; seat++)
            {
                var isTaken = false;
                foreach (var member in _members.Values)
                {
                    isTaken |= member.Seat == seat;
                }
                if (!isTaken)
                {
                    return seat;
                }
            }
            return 0;
        }
    }
}

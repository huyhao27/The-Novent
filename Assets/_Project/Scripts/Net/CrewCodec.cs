using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Player;
using Unity.Netcode;
using UnityEngine;

namespace Novent.Net
{
    /// <summary>The bytes of the crew messages.</summary>
    public static class CrewCodec
    {
        public static void Write(ref FastBufferWriter writer, in CrewSample s)
        {
            var flags = (byte)((s.IsFlying ? 1 : 0) | (s.IsAiming ? 2 : 0) | (s.CanInteract ? 4 : 0)
                | (s.IsDashing ? 8 : 0) | (s.IsInvulnerable ? 16 : 0)
                | (s.IsDrilling ? 32 : 0) | (s.HasDrillBitten ? 64 : 0) | (s.IsRecalling ? 128 : 0));
            writer.WriteValueSafe(s.Player);
            writer.WriteValueSafe(s.TripIndex);
            writer.WriteValueSafe(s.Character);
            writer.WriteValueSafe(flags);
            writer.WriteValueSafe((byte)s.State);
            writer.WriteValueSafe(s.ToolLevel);
            writer.WriteValueSafe(s.Position);
            writer.WriteValueSafe(s.Velocity);
            writer.WriteValueSafe(s.Facing);
            writer.WriteValueSafe(s.Aim);
            writer.WriteValueSafe(s.Oxygen);
            writer.WriteValueSafe(s.MaxOxygen);
            writer.WriteValueSafe(s.StepRate);
            writer.WriteValueSafe(s.Place ?? "", true);
            writer.WriteValueSafe(s.Tool ?? "", true);
            writer.WriteValueSafe(s.TowedPod ?? "", true);
            writer.WriteValueSafe(s.StationRoom ?? "", true);
            writer.WriteValueSafe(s.RecallProgress);
            writer.WriteValueSafe(s.RecallCancellations);
        }

        public static CrewSample Read(ref FastBufferReader reader)
        {
            var s = new CrewSample();
            reader.ReadValueSafe(out s.Player);
            reader.ReadValueSafe(out s.TripIndex);
            reader.ReadValueSafe(out s.Character);
            reader.ReadValueSafe(out byte flags);
            reader.ReadValueSafe(out byte state);
            reader.ReadValueSafe(out s.ToolLevel);
            reader.ReadValueSafe(out Vector2 position);
            reader.ReadValueSafe(out Vector2 velocity);
            reader.ReadValueSafe(out Vector2 facing);
            reader.ReadValueSafe(out Vector2 aim);
            reader.ReadValueSafe(out s.Oxygen);
            reader.ReadValueSafe(out s.MaxOxygen);
            reader.ReadValueSafe(out s.StepRate);
            reader.ReadValueSafe(out s.Place, true);
            reader.ReadValueSafe(out s.Tool, true);
            reader.ReadValueSafe(out s.TowedPod, true);
            reader.ReadValueSafe(out s.StationRoom, true);
            reader.ReadValueSafe(out s.RecallProgress);
            reader.ReadValueSafe(out s.RecallCancellations);
            s.Position = position;
            s.Velocity = velocity;
            s.Facing = facing;
            s.Aim = aim;
            s.IsFlying = (flags & 1) != 0;
            s.IsAiming = (flags & 2) != 0;
            s.CanInteract = (flags & 4) != 0;
            s.IsDashing = (flags & 8) != 0;
            s.IsInvulnerable = (flags & 16) != 0;
            s.IsDrilling = (flags & 32) != 0;
            s.HasDrillBitten = (flags & 64) != 0;
            s.IsRecalling = (flags & 128) != 0;
            s.State = (FlyerState)state;
            return s;
        }

        public static void Write(ref FastBufferWriter writer, in TripHeader trip)
        {
            writer.WriteValueSafe(trip.IsRunning);
            writer.WriteValueSafe(trip.IsCrewTrip);
            writer.WriteValueSafe(trip.SoloPilot);
            WritePlayers(ref writer, trip.SuffocatedPlayers);
            writer.WriteValueSafe(trip.TripIndex);
            writer.WriteValueSafe(trip.Seed);
            writer.WriteValueSafe(trip.Phase);
            writer.WriteValueSafe(trip.DepartureCrewCount);
            writer.WriteValueSafe(trip.Elapsed);
            writer.WriteValueSafe(trip.IsFirstMap);
            writer.WriteValueSafe(trip.EndedTripIndex);
            writer.WriteValueSafe(trip.Outcome);
            writer.WriteValueSafe(trip.SceneId ?? "", true);
        }

        private static void WritePlayers(ref FastBufferWriter writer, ulong[] players)
        {
            writer.WriteValueSafe((byte)(players?.Length ?? 0));
            for (var i = 0; players != null && i < players.Length; i++)
            {
                writer.WriteValueSafe(players[i]);
            }
        }

        private static ulong[] ReadPlayers(ref FastBufferReader reader)
        {
            reader.ReadValueSafe(out byte count);
            if (count == 0)
            {
                return null;
            }

            var players = new ulong[count];
            for (var i = 0; i < count; i++)
            {
                reader.ReadValueSafe(out players[i]);
            }
            return players;
        }

        public static TripHeader ReadTrip(ref FastBufferReader reader)
        {
            var trip = new TripHeader();
            reader.ReadValueSafe(out trip.IsRunning);
            reader.ReadValueSafe(out trip.IsCrewTrip);
            reader.ReadValueSafe(out trip.SoloPilot);
            trip.SuffocatedPlayers = ReadPlayers(ref reader);
            reader.ReadValueSafe(out trip.TripIndex);
            reader.ReadValueSafe(out trip.Seed);
            reader.ReadValueSafe(out trip.Phase);
            reader.ReadValueSafe(out trip.DepartureCrewCount);
            reader.ReadValueSafe(out trip.Elapsed);
            reader.ReadValueSafe(out trip.IsFirstMap);
            reader.ReadValueSafe(out trip.EndedTripIndex);
            reader.ReadValueSafe(out trip.Outcome);
            reader.ReadValueSafe(out trip.SceneId, true);
            return trip;
        }
    }
}

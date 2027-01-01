using System.Collections.Generic;
using System.IO;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>A creature or boss part the host simulates, as a client last heard of it.</summary>
    public sealed class CreatureMirror : ICreature
    {
        private const byte PursuitBit = 0x80;

        private readonly RemoteTrack _track = new();

        public CreatureMirror(string id)
        {
            Id = id;
        }

        public string Id { get; }
        public string SpeciesId { get; private set; }
        public string SceneId { get; private set; }
        public Vector2 Position => _track.Position;
        public Vector2 PreviousPosition => _track.PreviousPosition;
        public Vector2 Facing { get; private set; }
        public float HitRadius { get; private set; }
        public Vector2? HitSegmentEnd { get; private set; }
        public float Hp { get; private set; }
        public float MaxHp { get; private set; }
        public int WeightGrams { get; private set; }
        public CreatureMood Mood { get; private set; }
        public bool IsPursuing { get; private set; }
        public float StasisRemaining { get; private set; }
        public bool IsTargetable { get; private set; }
        public AttackView? Attack { get; private set; }

        public void Step(float deltaTime) => _track.Step(deltaTime);

        public static void Write(BinaryWriter writer, ICreature creature, float stepSeconds)
        {
            writer.Write(creature.Id);
            writer.Write(creature.SpeciesId);
            writer.Write(creature.SceneId);
            writer.Write(creature.Position);
            writer.Write(stepSeconds > 0f ? (creature.Position - creature.PreviousPosition) / stepSeconds : Vector2.zero);
            writer.Write(creature.Facing);
            writer.Write(creature.HitRadius);
            writer.Write(creature.HitSegmentEnd.HasValue);
            writer.Write(creature.HitSegmentEnd ?? default);
            writer.Write(creature.Hp);
            writer.Write(creature.MaxHp);
            writer.Write(creature.WeightGrams);
            writer.Write((byte)((byte)creature.Mood | (creature.IsPursuing ? PursuitBit : 0)));
            writer.Write(creature.StasisRemaining);
            writer.Write(creature.IsTargetable);
            WriteAttack(writer, creature.Attack);
        }

        /// <summary>Everything after the id.</summary>
        public void Read(BinaryReader reader)
        {
            SpeciesId = reader.ReadString();
            SceneId = reader.ReadString();
            var position = reader.ReadVector2();
            _track.Hear(position, reader.ReadVector2());
            Facing = reader.ReadVector2();
            HitRadius = reader.ReadSingle();
            var hasSegment = reader.ReadBoolean();
            var segmentEnd = reader.ReadVector2();
            HitSegmentEnd = hasSegment ? segmentEnd : null;
            Hp = reader.ReadSingle();
            MaxHp = reader.ReadSingle();
            WeightGrams = reader.ReadInt32();
            var mood = reader.ReadByte();
            Mood = (CreatureMood)(mood & ~PursuitBit);
            IsPursuing = (mood & PursuitBit) != 0;
            StasisRemaining = reader.ReadSingle();
            IsTargetable = reader.ReadBoolean();
            Attack = ReadAttack(reader);
        }

        public static void WriteAttack(BinaryWriter writer, AttackView? attack)
        {
            writer.Write(attack.HasValue);
            if (attack is not { } view)
            {
                return;
            }

            writer.Write(view.Type);
            writer.Write(view.Origin);
            writer.Write(view.Direction);
            writer.Write(view.Length);
            writer.Write(view.Width);
            writer.Write(view.Radius);
            writer.Write(view.Angle);
            writer.Write(view.Progress);
            writer.Write(view.IsActive);
        }

        public static AttackView? ReadAttack(BinaryReader reader)
        {
            if (!reader.ReadBoolean())
            {
                return null;
            }

            return new AttackView(reader.ReadString(), reader.ReadVector2(), reader.ReadVector2(),
                reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(),
                reader.ReadSingle(), reader.ReadBoolean());
        }
    }

    public sealed class BossMirror : IBoss
    {
        public string Id { get; private set; }
        public Vector2 Position { get; private set; }
        public bool IsFighting { get; private set; }
        public int Phase { get; private set; }
        public int AnchorsLeft { get; private set; }
        public bool IsCoreOpen { get; private set; }
        public float CoreOpenRemaining { get; private set; }
        public bool IsStunned { get; private set; }
        public Vector2 RoomCorePosition { get; private set; }
        public float BodyRadius { get; private set; }
        public float AnchorBreakRestRemaining { get; private set; }
        public int CoreCracks { get; private set; }
        public bool IsRebounding { get; private set; }
        public BossImpact? LastImpact { get; private set; }
        public float RoomCoreRange { get; private set; }
        public bool IsRoomCoreReady { get; private set; }
        public AttackView? RoomCoreAttack { get; private set; }

        public static void Write(BinaryWriter writer, IBoss boss)
        {
            writer.Write(boss.Id);
            writer.Write(boss.Position);
            writer.Write(boss.IsFighting);
            writer.Write(boss.Phase);
            writer.Write(boss.AnchorsLeft);
            writer.Write(boss.IsCoreOpen);
            writer.Write(boss.CoreOpenRemaining);
            writer.Write(boss.IsStunned);
            writer.Write(boss.RoomCorePosition);
            writer.Write(boss.BodyRadius);
            writer.Write(boss.AnchorBreakRestRemaining);
            writer.Write(boss.CoreCracks);
            writer.Write(boss.IsRebounding);
            var impact = boss.LastImpact;
            writer.Write(impact.HasValue);
            writer.Write(impact?.Sequence ?? 0);
            writer.Write(impact?.Point ?? default);
            writer.Write(impact?.Direction ?? default);
            writer.Write(impact?.IsPillar ?? false);
            writer.Write(boss.RoomCoreRange);
            writer.Write(boss.IsRoomCoreReady);
            CreatureMirror.WriteAttack(writer, boss.RoomCoreAttack);
        }

        public void Read(BinaryReader reader)
        {
            Id = reader.ReadString();
            Position = reader.ReadVector2();
            IsFighting = reader.ReadBoolean();
            Phase = reader.ReadInt32();
            AnchorsLeft = reader.ReadInt32();
            IsCoreOpen = reader.ReadBoolean();
            CoreOpenRemaining = reader.ReadSingle();
            IsStunned = reader.ReadBoolean();
            RoomCorePosition = reader.ReadVector2();
            BodyRadius = reader.ReadSingle();
            AnchorBreakRestRemaining = reader.ReadSingle();
            CoreCracks = reader.ReadInt32();
            IsRebounding = reader.ReadBoolean();
            var hasImpact = reader.ReadBoolean();
            var impact = new BossImpact(
                reader.ReadInt32(), reader.ReadVector2(), reader.ReadVector2(), reader.ReadBoolean());
            LastImpact = hasImpact ? impact : null;
            RoomCoreRange = reader.ReadSingle();
            IsRoomCoreReady = reader.ReadBoolean();
            RoomCoreAttack = CreatureMirror.ReadAttack(reader);
        }
    }
}

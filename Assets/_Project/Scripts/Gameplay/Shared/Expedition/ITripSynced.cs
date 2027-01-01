using System.IO;
using UnityEngine;

namespace Novent.Gameplay.Shared.Expedition
{
    /// <summary>
    /// A part of the running trip that the host owns. The network layer takes its bytes on the host,
    /// sends them when they change and hands them to the same part on every client, late joiners included.
    /// </summary>
    public interface ITripSynced
    {
        /// <summary>Names the part on the wire.</summary>
        string SyncKey { get; }

        /// <summary>Host: everything a client needs, not just what changed.</summary>
        void WriteSync(BinaryWriter writer);

        /// <summary>Client: makes the local part match.</summary>
        void ReadSync(BinaryReader reader);
    }

    public static class SyncExtensions
    {
        public static void Write(this BinaryWriter writer, Vector2 value)
        {
            writer.Write(value.x);
            writer.Write(value.y);
        }

        public static Vector2 ReadVector2(this BinaryReader reader)
        {
            return new Vector2(reader.ReadSingle(), reader.ReadSingle());
        }
    }
}

using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Deepfall.Net
{
    /// <summary>The names of the messages co-op players send each other (5.2).</summary>
    public static class CoopMessage
    {
        /// <summary>Host to all: the group sets out on an expedition.</summary>
        public const string SetOut = "df.setout";

        /// <summary>Host to all: the host took the stairs; follow to the next floor.</summary>
        public const string Descend = "df.descend";

        /// <summary>Host to all: the host extracted; those on the pad go home with them.</summary>
        public const string Extracted = "df.extracted";

        /// <summary>Host to all: the host's run ended (died or gave up); everyone goes home with their gear.</summary>
        public const string RunOver = "df.runover";

        /// <summary>Host to all: the danger rose.</summary>
        public const string Danger = "df.danger";

        /// <summary>Host to all: an enemy appeared after the floor was built.</summary>
        public const string Spawn = "df.spawn";

        /// <summary>Host to all, many times a second: where the enemies are and what they are doing.</summary>
        public const string Enemies = "df.enemies";

        /// <summary>A player to the host: I struck this enemy (5.3).</summary>
        public const string Strike = "df.strike";

        /// <summary>Host to one player: an enemy struck you.</summary>
        public const string Hit = "df.hit";

        /// <summary>Anyone: a door opened, closed, was battered or broke.</summary>
        public const string Door = "df.door";

        /// <summary>Anyone: a cracked wall was broken through.</summary>
        public const string Wall = "df.wall";

        /// <summary>Host to all: an ambush (or the boss's chamber) sealed or cleared.</summary>
        public const string Ambush = "df.ambush";

        /// <summary>Host to all: something an enemy did that everyone should see (a gunshot, thrown incense).</summary>
        public const string Effect = "df.effect";

        public static readonly string[] All = { SetOut, Descend, Extracted, RunOver, Danger, Spawn, Enemies, Strike, Hit, Door, Wall, Ambush, Effect };
    }

    /// <summary>What an enemy is doing, as the host sends it many times a second.</summary>
    public struct EnemySnapshot
    {
        public ushort Id;
        public Vector3 Position;
        public float Yaw;
        public byte State;
        public byte Attack;
        public byte Phase;
        public float Progress;
        public float Health;
        public byte Flags;

        public const byte Enraged = 1;
        public const byte LyingDormant = 2;
        public const byte Loaded = 4;
        public const byte Open = 8;

        public bool Has(byte flag) => (Flags & flag) != 0;
    }

    /// <summary>Kinds of things an enemy did that are shown to everyone.</summary>
    public enum EnemyEffect : byte
    {
        Shot = 1,
        Incense = 2,
    }

    /// <summary>
    /// Writing and reading co-op messages (5.2). Kept apart from the networking so it can be tested on its own: each
    /// message is plain bytes, and positions and health are packed small so many enemies fit in one packet.
    /// </summary>
    public static class CoopCodec
    {
        /// <summary>Enemies per packet, so each stays small enough to send unreliably.</summary>
        public const int EnemiesPerPacket = 32;

        public static byte[] Write(System.Action<BinaryWriter> write)
        {
            using var stream = new MemoryStream();
            using (var writer = new BinaryWriter(stream, Encoding.UTF8))
            {
                write(writer);
            }

            return stream.ToArray();
        }

        public static BinaryReader Read(byte[] data) => new BinaryReader(new MemoryStream(data), Encoding.UTF8);

        public static void WriteVector(this BinaryWriter writer, Vector3 value)
        {
            writer.Write(value.x);
            writer.Write(value.y);
            writer.Write(value.z);
        }

        public static Vector3 ReadVector(this BinaryReader reader) => new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());

        /// <summary>Packs up to <see cref="EnemiesPerPacket"/> snapshots from <paramref name="start"/>.</summary>
        public static byte[] WriteEnemies(IReadOnlyList<EnemySnapshot> snapshots, int start, int count)
        {
            return Write(writer =>
            {
                writer.Write((byte)count);
                for (int i = start; i < start + count; i++)
                {
                    EnemySnapshot s = snapshots[i];
                    writer.Write(s.Id);
                    writer.WriteVector(s.Position);
                    writer.Write(PackAngle(s.Yaw));
                    writer.Write(s.State);
                    writer.Write(s.Attack);
                    writer.Write(s.Phase);
                    writer.Write(PackUnit(s.Progress));
                    writer.Write((ushort)Mathf.RoundToInt(Mathf.Clamp01(s.Health) * ushort.MaxValue));
                    writer.Write(s.Flags);
                }
            });
        }

        public static List<EnemySnapshot> ReadEnemies(byte[] data)
        {
            var list = new List<EnemySnapshot>();
            using BinaryReader reader = Read(data);
            int count = reader.ReadByte();
            for (int i = 0; i < count; i++)
            {
                list.Add(new EnemySnapshot
                {
                    Id = reader.ReadUInt16(),
                    Position = reader.ReadVector(),
                    Yaw = reader.ReadUInt16() * 360f / 65536f,
                    State = reader.ReadByte(),
                    Attack = reader.ReadByte(),
                    Phase = reader.ReadByte(),
                    Progress = reader.ReadByte() / 255f,
                    Health = reader.ReadUInt16() / (float)ushort.MaxValue,
                    Flags = reader.ReadByte(),
                });
            }

            return list;
        }

        private static ushort PackAngle(float degrees)
        {
            float wrapped = Mathf.Repeat(degrees, 360f);
            return (ushort)(Mathf.RoundToInt(wrapped / 360f * 65536f) & 0xFFFF);
        }

        private static byte PackUnit(float value) => (byte)Mathf.RoundToInt(Mathf.Clamp01(value) * 255f);
    }
}

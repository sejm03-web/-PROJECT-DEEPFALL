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

        /// <summary>Host to all: the group extracted; everyone goes home.</summary>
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

        /// <summary>A player to the host: let me search this container (5.4).</summary>
        public const string LootOpen = "df.loot.open";

        /// <summary>Host to one player: it's yours to search, and this is what is in it.</summary>
        public const string LootGrant = "df.loot.grant";

        /// <summary>Host to one player: someone else is searching it.</summary>
        public const string LootBusy = "df.loot.busy";

        /// <summary>The searcher to the host, and the host to all: what is in a container now.</summary>
        public const string LootState = "df.loot.state";

        /// <summary>A player to the host: I closed it.</summary>
        public const string LootClose = "df.loot.close";

        /// <summary>Anyone: an item landed on the floor (dropped, or a thrown weapon came to rest).</summary>
        public const string ItemNew = "df.item.new";

        /// <summary>A player to the host: let me pick this up.</summary>
        public const string ItemTake = "df.item.take";

        /// <summary>Host to one player: it's yours, and this is it.</summary>
        public const string ItemGrant = "df.item.grant";

        /// <summary>Host to all: someone picked this up.</summary>
        public const string ItemGone = "df.item.gone";

        /// <summary>A player who died, to the host and on to all: my body, and the gear on it.</summary>
        public const string Body = "df.body";

        /// <summary>Anyone: help this downed player up.</summary>
        public const string Revive = "df.revive";

        /// <summary>Host to all (0.5.7): an enemy was hurt, so every player sees the damage number.</summary>
        public const string Hurt = "df.hurt";

        /// <summary>To the host, which passes it on (0.5.7): a player's swing, shot, reload or throw, for the others to hear.</summary>
        public const string Sound = "df.sound";

        /// <summary>A joined player to the host: I fired or took a step, here and this loud, for the enemies to hear (0.17.14).</summary>
        public const string Noise = "df.noise";

        /// <summary>To the host, which passes it on (0.5.7): a player marked a spot for the others.</summary>
        public const string Ping = "df.ping";

        /// <summary>Anyone (0.6.6): began or stopped helping this downed player up.</summary>
        public const string Reviving = "df.reviving";

        /// <summary>A joined player to the host (0.6.6): start or stop extracting, or take the stairs (a <see cref="LeaveAsk"/>).</summary>
        public const string LeaveAsked = "df.leave.ask";

        /// <summary>Host to all (0.6.6): the group began or stopped extracting, and why.</summary>
        public const string Extracting = "df.extracting";

        /// <summary>To the host, which passes it on (0.7.2): a player threw something, lit a fire or rang the bell.</summary>
        public const string Throw = "df.throw";

        /// <summary>To the host, which passes it on (0.8.4): a plate went down, or a floor, grate or portcullis moved.</summary>
        public const string Trap = "df.trap";

        /// <summary>To the host, which passes it on (0.8.9): a log fire was lit, warmed someone, or is spent.</summary>
        public const string Fire = "df.fire";

        /// <summary>A player to the host, and the host to all (0.8.11): the rooms of this floor that have been found.</summary>
        public const string Map = "df.map";

        /// <summary>A player to the host (0.9.1): I opened this Mimic. Host to all: it bit this player.</summary>
        public const string Mimic = "df.mimic";

        /// <summary>Host to all (0.10.3): its stations' levels, which everyone sees.</summary>
        public const string Hideout = "df.hideout";

        /// <summary>Someone held in the dungeon has been freed (0.11.2): asked of the host, who tells everyone.</summary>
        public const string Freed = "df.freed";

        /// <summary>A joined player has used the dark shrine (0.11.3): asked of the host, who raises the danger for all.</summary>
        public const string Shrine = "df.shrine";

        /// <summary>Sparring (0.11.7): asked of the host, who tells everyone how the bout stands.</summary>
        public const string Spar = "df.spar";

        /// <summary>Rock, paper, scissors (0.14.10): asked of the host, who tells everyone what was shown and who won.</summary>
        public const string Hands = "df.hands";

        public static readonly string[] All =
        {
            SetOut, Descend, Extracted, RunOver, Danger, Spawn, Enemies, Strike, Hit, Door, Wall, Ambush, Effect,
            LootOpen, LootGrant, LootBusy, LootState, LootClose, ItemNew, ItemTake, ItemGrant, ItemGone, Body, Revive,
            Hurt, Sound, Noise, Ping, Reviving, LeaveAsked, Extracting, Throw, Trap, Fire, Map, Mimic, Hideout, Freed, Shrine, Spar, Hands,
        };
    }

    /// <summary>What a joined player asks of the host about leaving the floor.</summary>
    public enum LeaveAsk : byte
    {
        Extract = 0,
        Stop = 1,
        Stairs = 2,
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

        /// <summary>The host's clock when it was sent, in milliseconds (it wraps round): the same for a whole packet (0.15.5).</summary>
        public ushort Sent;

        public const byte Enraged = 1;
        public const byte LyingDormant = 2;
        public const byte Loaded = 4;
        public const byte Open = 8;
        public const byte Bleeding = 16;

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

        public static void WriteGear(this BinaryWriter writer, Deepfall.Player.FigureGear gear)
        {
            foreach (byte part in new[] { gear.Head, gear.Chest, gear.Hands, gear.Legs, gear.Boots, gear.Weapon, gear.Model, gear.Grade })
            {
                writer.Write(part);
            }

            writer.Write(gear.Grades);
            writer.Write(gear.Damage);
        }

        public static Deepfall.Player.FigureGear ReadGear(this BinaryReader reader) => new Deepfall.Player.FigureGear
        {
            Head = reader.ReadByte(), Chest = reader.ReadByte(), Hands = reader.ReadByte(), Legs = reader.ReadByte(), Boots = reader.ReadByte(),
            Weapon = reader.ReadByte(), Model = reader.ReadByte(), Grade = reader.ReadByte(), Grades = reader.ReadUInt16(), Damage = reader.ReadUInt16(),
        };

        public static Vector3 ReadVector(this BinaryReader reader) => new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());

        /// <summary>Packs up to <see cref="EnemiesPerPacket"/> snapshots from <paramref name="start"/>.</summary>
        public static byte[] WriteEnemies(IReadOnlyList<EnemySnapshot> snapshots, int start, int count, ushort sent = 0)
        {
            return Write(writer =>
            {
                writer.Write((byte)count);
                writer.Write(sent);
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
            ushort sent = reader.ReadUInt16();
            for (int i = 0; i < count; i++)
            {
                list.Add(new EnemySnapshot
                {
                    Sent = sent,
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

        /// <summary>Writes items as they are saved: what, how many, where in a grid, and their condition.</summary>
        public static void WriteItems(this BinaryWriter writer, IReadOnlyList<Deepfall.Persistence.SavedItem> items)
        {
            writer.Write((ushort)items.Count);
            foreach (Deepfall.Persistence.SavedItem item in items)
            {
                writer.WriteItem(item);
            }
        }

        public static List<Deepfall.Persistence.SavedItem> ReadItems(this BinaryReader reader)
        {
            int count = reader.ReadUInt16();
            var items = new List<Deepfall.Persistence.SavedItem>(count);
            for (int i = 0; i < count; i++)
            {
                items.Add(reader.ReadItem());
            }

            return items;
        }

        public static void WriteItem(this BinaryWriter writer, Deepfall.Persistence.SavedItem item)
        {
            writer.Write(item.id ?? string.Empty);
            writer.Write((ushort)Mathf.Clamp(item.count, 0, ushort.MaxValue));
            writer.Write((byte)Mathf.Clamp(item.x, 0, 255));
            writer.Write((byte)Mathf.Clamp(item.y, 0, 255));
            writer.Write(item.rotated);
            writer.Write(item.loaded);
            writer.Write((byte)Mathf.Clamp(item.extraRounds, 0, 255));
            writer.Write(item.condition);
            writer.Write((byte)Mathf.Clamp(item.reinforced, 0, 255));
            writer.Write((byte)Mathf.Clamp(item.grade, 0, 255));
        }

        public static Deepfall.Persistence.SavedItem ReadItem(this BinaryReader reader)
        {
            return new Deepfall.Persistence.SavedItem
            {
                id = reader.ReadString(),
                count = reader.ReadUInt16(),
                x = reader.ReadByte(),
                y = reader.ReadByte(),
                rotated = reader.ReadBoolean(),
                loaded = reader.ReadBoolean(),
                extraRounds = reader.ReadByte(),
                condition = reader.ReadSingle(),
                reinforced = reader.ReadByte(),
                grade = reader.ReadByte(),
            };
        }

        private static ushort PackAngle(float degrees)
        {
            float wrapped = Mathf.Repeat(degrees, 360f);
            return (ushort)(Mathf.RoundToInt(wrapped / 360f * 65536f) & 0xFFFF);
        }

        private static byte PackUnit(float value) => (byte)Mathf.RoundToInt(Mathf.Clamp01(value) * 255f);
    }
}

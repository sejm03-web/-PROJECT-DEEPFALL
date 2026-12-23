using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.Dungeon
{
    /// <summary>
    /// What the group knows of a floor (0.8.11): the rooms somebody has been in, and the open doorways leading on from
    /// them. Measured in cells of the layout, so it can be tested without a scene.
    /// </summary>
    public sealed class FloorMap
    {
        private readonly HashSet<int> _found = new HashSet<int>();

        public FloorMap(DungeonLayout layout) => Layout = layout;

        public DungeonLayout Layout { get; }

        /// <summary>Goes up whenever another room is found, so a drawing knows when to start again.</summary>
        public int Version { get; private set; }

        public int FoundCount => _found.Count;

        public bool IsFound(PlacedRoom room) => room != null && _found.Contains(room.Index);

        /// <summary>The room at a spot, given in cells; null outside them all.</summary>
        public PlacedRoom RoomAt(Vector2 cells) => Layout.RoomAt(Vector2Int.FloorToInt(cells));

        /// <summary>Marks a room without anybody having been there (the Surveyor's Lantern).</summary>
        public void Find(PlacedRoom room)
        {
            if (_found.Add(room.Index))
            {
                Version++;
            }
        }

        /// <summary>Somebody is standing here. True if that is a new room.</summary>
        public bool Visit(Vector2 cells)
        {
            PlacedRoom room = RoomAt(cells);
            if (room == null || !_found.Add(room.Index))
            {
                return false;
            }

            Version++;
            return true;
        }

        /// <summary>The rooms found, one bit each in the layout's order. No floor has near sixty-four.</summary>
        public ulong Found
        {
            get
            {
                ulong bits = 0;
                foreach (int index in _found)
                {
                    bits |= 1UL << index;
                }

                return bits;
            }
        }

        /// <summary>Adds the rooms friends have found.</summary>
        public void Merge(ulong bits)
        {
            for (int i = 0; i < Layout.Rooms.Count; i++)
            {
                if ((bits & (1UL << i)) != 0 && _found.Add(i))
                {
                    Version++;
                }
            }
        }

        /// <summary>The middle of a room's doorway, in cells.</summary>
        public static Vector2 DoorwayAt(PlacedRoom room, int socket)
        {
            Vector2Int side = room.Blueprint.Sockets[socket].side.Offset();
            return room.SocketCell(socket) + new Vector2(0.5f, 0.5f) + (Vector2)side * 0.5f;
        }

        /// <summary>A doorway to draw: where it is, which way it leads on, and whether what lies beyond has been found.</summary>
        public readonly struct Way
        {
            public Way(Vector2 at, Vector2Int onward, bool known)
            {
                At = at;
                Onward = onward;
                Known = known;
            }

            public Vector2 At { get; }
            public Vector2Int Onward { get; }
            public bool Known { get; }
        }

        /// <summary>The doorways of the rooms found. One hiding a secret room says nothing until that room is found.</summary>
        public List<Way> Ways()
        {
            var ways = new List<Way>();
            foreach (RoomLink link in Layout.Links)
            {
                bool a = IsFound(link.A), b = IsFound(link.B);
                if (!a && !b)
                {
                    continue;
                }

                PlacedRoom beyond = a ? link.B : link.A;
                if (!(a && b) && beyond.Blueprint.Category == RoomCategory.Secret)
                {
                    continue;
                }

                PlacedRoom from = a ? link.A : link.B;
                int socket = a ? link.SocketA : link.SocketB;
                ways.Add(new Way(DoorwayAt(from, socket), from.Blueprint.Sockets[socket].side.Offset(), a && b));
            }

            return ways;
        }

        /// <summary>The space the found rooms take, in cells.</summary>
        public Rect Extent()
        {
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            foreach (PlacedRoom room in Layout.Rooms)
            {
                if (IsFound(room))
                {
                    min = Vector2.Min(min, room.Origin);
                    max = Vector2.Max(max, room.Origin + new Vector2(room.Blueprint.Width, room.Blueprint.Depth));
                }
            }

            return _found.Count == 0 ? new Rect(0f, 0f, 1f, 1f) : Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}

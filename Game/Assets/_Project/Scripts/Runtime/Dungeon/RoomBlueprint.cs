using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.Dungeon
{
    /// <summary>The kinds of room from GDD section 8 that exist so far. More slot in later.</summary>
    public enum RoomCategory
    {
        Start,
        Exit,
        Combat,
        Corridor,
        Treasure,
        /// <summary>Pressure plates, darts, spikes and a swinging blade.</summary>
        Trap,
        /// <summary>Enemies lie in wait and the doorways close until they are dead.</summary>
        Ambush,
        /// <summary>A hidden vault behind a breakable wall, off a side room.</summary>
        Secret,
        /// <summary>An elite's chamber: an optional dead end at higher danger.</summary>
        Elite,
        /// <summary>A boss's chamber, in place of the exit chamber on the right floors. The way out is behind the boss.</summary>
        Boss,
    }

    /// <summary>Compass sides of a grid cell. North is +Z, east is +X.</summary>
    public enum Direction
    {
        North,
        East,
        South,
        West,
    }

    public static class DirectionUtil
    {
        public static Vector2Int Offset(this Direction direction)
        {
            switch (direction)
            {
                case Direction.North: return new Vector2Int(0, 1);
                case Direction.East: return new Vector2Int(1, 0);
                case Direction.South: return new Vector2Int(0, -1);
                default: return new Vector2Int(-1, 0);
            }
        }

        public static Direction Opposite(this Direction direction) => (Direction)(((int)direction + 2) % 4);
    }

    /// <summary>A possible doorway: on the given side of one of the room's cells.</summary>
    [Serializable]
    public struct SocketInfo
    {
        public Vector2Int cell;
        public Direction side;

        public SocketInfo(Vector2Int cell, Direction side)
        {
            this.cell = cell;
            this.side = side;
        }
    }

    /// <summary>
    /// The shape of a room as the layout generator sees it: its category, how many grid cells it
    /// covers, where its possible doorways are, and how often to pick it. Free of Unity objects so
    /// layouts can be generated and tested without building anything.
    /// </summary>
    public sealed class RoomBlueprint
    {
        public RoomBlueprint(string name, RoomCategory category, int width, int depth, IReadOnlyList<SocketInfo> sockets,
            float weight = 1f, int maxConnections = 4, object source = null)
        {
            Name = name;
            Category = category;
            Width = Mathf.Max(1, width);
            Depth = Mathf.Max(1, depth);
            Sockets = sockets;
            Weight = weight;
            MaxConnections = Mathf.Max(1, maxConnections);
            Source = source;
        }

        public string Name { get; }
        public RoomCategory Category { get; }
        /// <summary>Cells along X.</summary>
        public int Width { get; }
        /// <summary>Cells along Z.</summary>
        public int Depth { get; }
        /// <summary>How many cells it covers.</summary>
        public int Cells => Width * Depth;
        /// <summary>A hall, rather than a room or a passage (0.8.12).</summary>
        public bool IsLarge => Cells >= 3;
        public IReadOnlyList<SocketInfo> Sockets { get; }
        public float Weight { get; }
        /// <summary>Most doorways this room can have in use. 1 makes a dead end.</summary>
        public int MaxConnections { get; }
        /// <summary>What to build for this room (its template). Not used by the generator.</summary>
        public object Source { get; }

        /// <summary>Quarter turns clockwise (seen from above) from how the room was made (0.8.5).</summary>
        public int Turns { get; private set; }

        private RoomBlueprint[] _turned;

        /// <summary>This room turned clockwise by some quarter turns. Its doorways keep their numbers.</summary>
        public RoomBlueprint Turned(int turns)
        {
            _turned ??= new RoomBlueprint[4];
            turns = (turns % 4 + 4) % 4;
            if (turns == 0)
            {
                return this;
            }

            if (_turned[turns] == null)
            {
                RoomBlueprint before = Turned(turns - 1);
                var sockets = new List<SocketInfo>(before.Sockets.Count);
                foreach (SocketInfo socket in before.Sockets)
                {
                    sockets.Add(new SocketInfo(new Vector2Int(socket.cell.y, before.Width - 1 - socket.cell.x), (Direction)(((int)socket.side + 1) % 4)));
                }

                _turned[turns] = new RoomBlueprint(Name, Category, before.Depth, before.Width, sockets, Weight, MaxConnections, Source) { Turns = turns };
            }

            return _turned[turns];
        }

        /// <summary>Where the room's own corner ends up, in cells from the south-west corner of the space it takes.</summary>
        public Vector2Int TurnedCorner => Turns == 1 ? new Vector2Int(0, Depth) : Turns == 2 ? new Vector2Int(Width, Depth) : Turns == 3 ? new Vector2Int(Width, 0) : Vector2Int.zero;

        /// <summary>A socket must sit on the outside edge of the room, facing out.</summary>
        public bool IsValidSocket(SocketInfo socket)
        {
            Vector2Int c = socket.cell;
            if (c.x < 0 || c.y < 0 || c.x >= Width || c.y >= Depth)
            {
                return false;
            }

            switch (socket.side)
            {
                case Direction.North: return c.y == Depth - 1;
                case Direction.South: return c.y == 0;
                case Direction.East: return c.x == Width - 1;
                default: return c.x == 0;
            }
        }

        /// <summary>Every edge socket of a rectangular room: one per side of each outside cell.</summary>
        public static List<SocketInfo> AllEdgeSockets(int width, int depth)
        {
            var sockets = new List<SocketInfo>();
            for (int x = 0; x < width; x++)
            {
                sockets.Add(new SocketInfo(new Vector2Int(x, depth - 1), Direction.North));
                sockets.Add(new SocketInfo(new Vector2Int(x, 0), Direction.South));
            }

            for (int z = 0; z < depth; z++)
            {
                sockets.Add(new SocketInfo(new Vector2Int(width - 1, z), Direction.East));
                sockets.Add(new SocketInfo(new Vector2Int(0, z), Direction.West));
            }

            return sockets;
        }
    }
}

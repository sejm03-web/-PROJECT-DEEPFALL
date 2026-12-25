using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.Dungeon
{
    /// <summary>A room placed on the dungeon grid.</summary>
    public sealed class PlacedRoom
    {
        private readonly List<RoomLink> _links = new List<RoomLink>();
        private readonly HashSet<int> _usedSockets = new HashSet<int>();

        internal PlacedRoom(int index, RoomBlueprint blueprint, Vector2Int origin)
        {
            Index = index;
            Blueprint = blueprint;
            Origin = origin;
        }

        public int Index { get; }
        public RoomBlueprint Blueprint { get; }
        /// <summary>Grid cell of the room's south-west corner.</summary>
        public Vector2Int Origin { get; }
        public IReadOnlyList<RoomLink> Links => _links;
        public bool HasCapacity => _links.Count < Blueprint.MaxConnections;

        public bool IsSocketUsed(int socket) => _usedSockets.Contains(socket);

        /// <summary>The grid cell (in dungeon space) that a socket sits in.</summary>
        public Vector2Int SocketCell(int socket) => Origin + Blueprint.Sockets[socket].cell;

        /// <summary>The cell a socket leads into.</summary>
        public Vector2Int SocketTarget(int socket) => SocketCell(socket) + Blueprint.Sockets[socket].side.Offset();

        public IEnumerable<Vector2Int> Cells()
        {
            for (int x = 0; x < Blueprint.Width; x++)
            {
                for (int z = 0; z < Blueprint.Depth; z++)
                {
                    yield return Origin + new Vector2Int(x, z);
                }
            }
        }

        internal void AddLink(RoomLink link, int socket)
        {
            _links.Add(link);
            _usedSockets.Add(socket);
        }
    }

    /// <summary>A doorway joining two rooms: a socket of each, facing each other across a cell edge.</summary>
    public readonly struct RoomLink
    {
        public RoomLink(PlacedRoom a, int socketA, PlacedRoom b, int socketB)
        {
            A = a;
            SocketA = socketA;
            B = b;
            SocketB = socketB;
        }

        public PlacedRoom A { get; }
        public int SocketA { get; }
        public PlacedRoom B { get; }
        public int SocketB { get; }

        public PlacedRoom Other(PlacedRoom room) => room == A ? B : A;
    }

    /// <summary>Rooms placed on a grid and the doorways between them. Produced by <see cref="DungeonGenerator"/>.</summary>
    public sealed class DungeonLayout
    {
        private readonly List<PlacedRoom> _rooms = new List<PlacedRoom>();
        private readonly List<RoomLink> _links = new List<RoomLink>();
        private readonly Dictionary<Vector2Int, PlacedRoom> _cells = new Dictionary<Vector2Int, PlacedRoom>();
        private readonly List<PlacedRoom> _mainPath = new List<PlacedRoom>();

        public int Seed { get; internal set; }
        public IReadOnlyList<PlacedRoom> Rooms => _rooms;
        public IReadOnlyList<RoomLink> Links => _links;
        /// <summary>Start to exit, in order.</summary>
        public IReadOnlyList<PlacedRoom> MainPath => _mainPath;
        public PlacedRoom Start => _mainPath.Count > 0 ? _mainPath[0] : null;
        public PlacedRoom Exit { get; internal set; }

        /// <summary>How many doorways lie between two rooms, by the shortest way; a very large number if there is no way.</summary>
        public int RoomsApart(PlacedRoom from, PlacedRoom to)
        {
            var steps = new Dictionary<PlacedRoom, int> { [from] = 0 };
            var next = new Queue<PlacedRoom>();
            next.Enqueue(from);
            while (next.Count > 0)
            {
                PlacedRoom room = next.Dequeue();
                if (room == to)
                {
                    return steps[room];
                }

                foreach (RoomLink link in room.Links)
                {
                    PlacedRoom beyond = link.Other(room);
                    if (!steps.ContainsKey(beyond))
                    {
                        steps[beyond] = steps[room] + 1;
                        next.Enqueue(beyond);
                    }
                }
            }

            return int.MaxValue;
        }

        public PlacedRoom RoomAt(Vector2Int cell) => _cells.TryGetValue(cell, out PlacedRoom room) ? room : null;

        public bool Fits(RoomBlueprint blueprint, Vector2Int origin)
        {
            for (int x = 0; x < blueprint.Width; x++)
            {
                for (int z = 0; z < blueprint.Depth; z++)
                {
                    if (_cells.ContainsKey(origin + new Vector2Int(x, z)))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        internal PlacedRoom Place(RoomBlueprint blueprint, Vector2Int origin)
        {
            var room = new PlacedRoom(_rooms.Count, blueprint, origin);
            _rooms.Add(room);
            foreach (Vector2Int cell in room.Cells())
            {
                _cells[cell] = room;
            }

            return room;
        }

        internal void Connect(PlacedRoom a, int socketA, PlacedRoom b, int socketB)
        {
            var link = new RoomLink(a, socketA, b, socketB);
            _links.Add(link);
            a.AddLink(link, socketA);
            b.AddLink(link, socketB);
        }

        internal void AddToMainPath(PlacedRoom room) => _mainPath.Add(room);

        public bool IsOnMainPath(PlacedRoom room) => _mainPath.Contains(room);

        /// <summary>Rooms in order of how many doorways away from the start they are.</summary>
        public Dictionary<PlacedRoom, int> DistancesFromStart()
        {
            var distances = new Dictionary<PlacedRoom, int>();
            if (Start == null)
            {
                return distances;
            }

            var queue = new Queue<PlacedRoom>();
            distances[Start] = 0;
            queue.Enqueue(Start);
            while (queue.Count > 0)
            {
                PlacedRoom room = queue.Dequeue();
                foreach (RoomLink link in room.Links)
                {
                    PlacedRoom other = link.Other(room);
                    if (!distances.ContainsKey(other))
                    {
                        distances[other] = distances[room] + 1;
                        queue.Enqueue(other);
                    }
                }
            }

            return distances;
        }

        /// <summary>Checks every rule a playable layout must follow. Returns null if valid, otherwise what is wrong.</summary>
        public string Validate()
        {
            if (Start == null || Start.Blueprint.Category != RoomCategory.Start)
            {
                return "no start room";
            }

            if (Exit == null || (Exit.Blueprint.Category != RoomCategory.Exit && Exit.Blueprint.Category != RoomCategory.Boss))
            {
                return "no exit room";
            }

            foreach (PlacedRoom room in _rooms)
            {
                if (room.Blueprint.Category == RoomCategory.Boss && room != Exit)
                {
                    return "a boss room isn't at the end of the route";
                }
            }

            var seen = new HashSet<Vector2Int>();
            foreach (PlacedRoom room in _rooms)
            {
                foreach (Vector2Int cell in room.Cells())
                {
                    if (!seen.Add(cell))
                    {
                        return $"rooms overlap at {cell}";
                    }
                }

                if (room.Links.Count > room.Blueprint.MaxConnections)
                {
                    return $"{room.Blueprint.Name} has too many doorways";
                }
            }

            foreach (RoomLink link in _links)
            {
                SocketInfo a = link.A.Blueprint.Sockets[link.SocketA];
                SocketInfo b = link.B.Blueprint.Sockets[link.SocketB];
                if (b.side != a.side.Opposite() || link.A.SocketTarget(link.SocketA) != link.B.SocketCell(link.SocketB))
                {
                    return $"doorway between {link.A.Blueprint.Name} and {link.B.Blueprint.Name} doesn't line up";
                }
            }

            int traps = 0;
            int ambushes = 0;
            int secrets = 0;
            int elites = 0;
            foreach (PlacedRoom room in _rooms)
            {
                switch (room.Blueprint.Category)
                {
                    case RoomCategory.Trap: traps++; break;
                    case RoomCategory.Ambush: ambushes++; break;
                    case RoomCategory.Secret:
                    case RoomCategory.Elite:
                        if (room.Blueprint.Category == RoomCategory.Secret)
                        {
                            secrets++;
                        }
                        else
                        {
                            elites++;
                        }

                        if (IsOnMainPath(room))
                        {
                            return $"a {room.Blueprint.Category} room is on the main route";
                        }

                        if (room.Links.Count != 1)
                        {
                            return $"a {room.Blueprint.Category} room isn't a dead end";
                        }

                        PlacedRoom host = room.Links[0].Other(room);
                        if (host.Blueprint.Category != RoomCategory.Combat && host.Blueprint.Category != RoomCategory.Corridor && host.Blueprint.Category != RoomCategory.Treasure)
                        {
                            return $"a {room.Blueprint.Category} room hangs off a {host.Blueprint.Category} room";
                        }

                        break;
                }
            }

            // A second trap room is allowed since 0.8.5.
            if (traps > 2 || ambushes > 1 || secrets > 1 || elites > 1)
            {
                return "more than two trap rooms, or one ambush, secret or elite room";
            }

            Dictionary<PlacedRoom, int> distances = DistancesFromStart();
            if (distances.Count != _rooms.Count)
            {
                return "some rooms can't be reached from the start";
            }

            return null;
        }
    }
}

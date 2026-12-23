using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.Dungeon
{
    /// <summary>How big and branchy a generated dungeon is.</summary>
    [Serializable]
    public sealed class DungeonSettings
    {
        [Tooltip("Rooms between the start and the exit, along the main route.")]
        [Min(1)] public int minMainRooms = 5;
        [Min(1)] public int maxMainRooms = 8;
        [Tooltip("Side branches off the main route. Each ends in a treasure room where there is space.")]
        [Min(0)] public int minBranches = 2;
        [Min(0)] public int maxBranches = 4;
        [Tooltip("Rooms in each side branch, including the treasure room at its end.")]
        [Min(1)] public int maxBranchLength = 2;
        [Tooltip("Chance of opening a doorway between neighbouring rooms that aren't joined yet, making loops.")]
        [Range(0f, 1f)] public float loopChance = 0.5f;
        [Tooltip("Chance of a trap room on the main route.")]
        [Range(0f, 1f)] public float trapRoomChance = 0.75f;
        [Tooltip("Chance of a second trap room, of a different design where there is one.")]
        [Range(0f, 1f)] public float secondTrapRoomChance = 0.3f;
        [Tooltip("Chance of an ambush room on the main route.")]
        [Range(0f, 1f)] public float ambushRoomChance = 0.5f;
        [Tooltip("Chance of a secret room hidden off a side room.")]
        [Range(0f, 1f)] public float secretRoomChance = 0.5f;
        [Tooltip("Chance of an elite chamber off the route. The dungeon sets this from the starting danger.")]
        [Range(0f, 1f)] public float eliteRoomChance;
        [Tooltip("A boss floor: the boss chamber takes the exit chamber's place. The dungeon sets this from the floor.")]
        public bool bossFloor;
        [Tooltip("Rooms may be turned a quarter, a half or three quarters round.")]
        public bool turnRooms = true;
        [Tooltip("Designs already on this floor are picked far less often.")]
        public bool avoidRepeats = true;
        [Tooltip("Each floor draws a set of designs, always with small rooms, and large rooms don't follow one another.")]
        public bool mixSizes = true;
    }

    /// <summary>
    /// Assembles a dungeon layout from room blueprints: a main route from a start room to an exit
    /// room, side branches ending in treasure rooms, and a few extra doorways for loops. Rooms never
    /// overlap and every doorway lines up, so every room can be reached. The same seed always gives
    /// the same layout.
    /// </summary>
    public static class DungeonGenerator
    {
        private const int MaxAttempts = 200;

        public static DungeonLayout Generate(IReadOnlyList<RoomBlueprint> blueprints, DungeonSettings settings, int seed)
        {
            var random = new System.Random(seed);
            for (int attempt = 0; attempt < MaxAttempts; attempt++)
            {
                DungeonLayout layout = TryGenerate(blueprints, settings, random);
                if (layout != null)
                {
                    layout.Seed = seed;
                    return layout;
                }
            }

            throw new InvalidOperationException($"Couldn't generate a dungeon for seed {seed}: check the room templates.");
        }

        private static DungeonLayout TryGenerate(IReadOnlyList<RoomBlueprint> blueprints, DungeonSettings settings, System.Random random)
        {
            var layout = new DungeonLayout();
            List<RoomBlueprint> starts = Of(blueprints, RoomCategory.Start);
            List<RoomBlueprint> exits = Of(blueprints, RoomCategory.Exit);
            List<RoomBlueprint> bosses = Of(blueprints, RoomCategory.Boss);
            if (settings.bossFloor && bosses.Count > 0)
            {
                exits = bosses;
            }
            List<RoomBlueprint> every = Of(blueprints, RoomCategory.Combat, RoomCategory.Corridor);
            List<RoomBlueprint> middles = settings.mixSizes ? DrawSet(every, random) : every;
            List<RoomBlueprint> treasures = Of(blueprints, RoomCategory.Treasure);
            List<RoomBlueprint> traps = Of(blueprints, RoomCategory.Trap);
            List<RoomBlueprint> ambushes = Of(blueprints, RoomCategory.Ambush);
            List<RoomBlueprint> secrets = Of(blueprints, RoomCategory.Secret);
            List<RoomBlueprint> elites = Of(blueprints, RoomCategory.Elite);
            if (starts.Count == 0 || exits.Count == 0 || middles.Count == 0)
            {
                throw new InvalidOperationException("A dungeon needs start, exit and combat or corridor rooms.");
            }

            // Main route.
            PlacedRoom current = layout.Place(WeightedOrder(starts, random, null)[0], Vector2Int.zero);
            layout.AddToMainPath(current);
            int mainRooms = random.Next(settings.minMainRooms, Mathf.Max(settings.minMainRooms, settings.maxMainRooms) + 1);
            // A trap room and an ambush room, each in its own place along the route.
            int trapAt = traps.Count > 0 && random.NextDouble() < settings.trapRoomChance ? random.Next(mainRooms) : -1;
            int ambushAt = ambushes.Count > 0 && random.NextDouble() < settings.ambushRoomChance ? random.Next(mainRooms) : -1;
            if (ambushAt == trapAt && ambushAt >= 0)
            {
                ambushAt = mainRooms > 1 ? (ambushAt + 1) % mainRooms : -1;
            }

            // A second one, never next to the first or in the ambush's place. Always rolled, so nothing after it shifts.
            bool again = random.NextDouble() < settings.secondTrapRoomChance;
            int secondTrapAt = random.Next(mainRooms);
            if (!again || trapAt < 0 || secondTrapAt == ambushAt || Math.Abs(secondTrapAt - trapAt) < 2)
            {
                secondTrapAt = -1;
            }

            for (int i = 0; i < mainRooms; i++)
            {
                List<RoomBlueprint> special = i == trapAt || i == secondTrapAt ? traps : i == ambushAt ? ambushes : null;
                PlacedRoom next = special != null ? Attach(layout, current, special, settings, random) : null;
                current = next ?? AttachMiddle(layout, current, middles, every, settings, random);
                if (current == null)
                {
                    return null;
                }

                layout.AddToMainPath(current);
            }

            PlacedRoom exit = Attach(layout, current, exits, settings, random);
            if (exit == null)
            {
                return null;
            }

            layout.AddToMainPath(exit);
            layout.Exit = exit;

            // Side branches from the middle of the route. A branch that runs out of space just stops short.
            int branches = random.Next(settings.minBranches, Mathf.Max(settings.minBranches, settings.maxBranches) + 1);
            for (int b = 0; b < branches; b++)
            {
                var candidates = new List<PlacedRoom>();
                for (int i = 1; i < layout.MainPath.Count - 1; i++)
                {
                    candidates.Add(layout.MainPath[i]);
                }

                Shuffle(candidates, random);
                int length = random.Next(1, settings.maxBranchLength + 1);
                foreach (PlacedRoom from in candidates)
                {
                    if (BuildBranch(layout, from, length, middles, every, treasures, settings, random))
                    {
                        break;
                    }
                }
            }

            AddLoops(layout, settings.loopChance, random);

            if (elites.Count > 0 && random.NextDouble() < settings.eliteRoomChance)
            {
                PlaceDeadEnd(layout, elites, settings, random);
            }

            if (secrets.Count > 0 && random.NextDouble() < settings.secretRoomChance)
            {
                PlaceDeadEnd(layout, secrets, settings, random);
            }

            return layout;
        }

        /// <summary>
        /// The designs one floor is made from (0.8.12): two or three large halls, one or two long rooms, and up to four
        /// small ones, at least one of them a fight. Two floors of the same place are made of different things.
        /// </summary>
        private static List<RoomBlueprint> DrawSet(List<RoomBlueprint> every, System.Random random)
        {
            int large = 2 + random.Next(2), medium = 1 + random.Next(2);
            var set = new List<RoomBlueprint>();
            void Draw(Predicate<RoomBlueprint> kind, int count)
            {
                List<RoomBlueprint> order = WeightedOrder(every.FindAll(kind), random, null);
                set.AddRange(order.GetRange(0, Math.Min(count, order.Count)));
            }

            Draw(b => b.IsLarge, large);
            Draw(b => !b.IsLarge && b.Cells > 1, medium);
            Draw(b => b.Cells == 1 && b.Category == RoomCategory.Combat, 2);
            Draw(b => b.Cells == 1 && b.Category != RoomCategory.Combat, 2);
            return set;
        }

        /// <summary>
        /// An ordinary room to go on with. After a large one, something smaller if it fits; if nothing this floor drew
        /// fits at all, any design may be used, so a floor is never cut short by its set.
        /// </summary>
        private static PlacedRoom AttachMiddle(DungeonLayout layout, PlacedRoom room, List<RoomBlueprint> middles, List<RoomBlueprint> every,
            DungeonSettings settings, System.Random random)
        {
            if (!settings.mixSizes)
            {
                return Attach(layout, room, middles, settings, random);
            }

            PlacedRoom next = room.Blueprint.IsLarge ? Attach(layout, room, middles.FindAll(b => !b.IsLarge), settings, random) : null;
            next ??= Attach(layout, room, middles, settings, random);
            return next ?? Attach(layout, room, every, settings, random);
        }

        private static bool BuildBranch(DungeonLayout layout, PlacedRoom from, int length, List<RoomBlueprint> middles, List<RoomBlueprint> every,
            List<RoomBlueprint> treasures, DungeonSettings settings, System.Random random)
        {
            PlacedRoom current = from;
            bool placedAny = false;
            for (int i = 0; i < length; i++)
            {
                bool last = i == length - 1;
                PlacedRoom next = last && treasures.Count > 0 ? Attach(layout, current, treasures, settings, random) : null;
                next ??= AttachMiddle(layout, current, middles, every, settings, random);
                if (next == null)
                {
                    break;
                }

                placedAny = true;
                current = next;
            }

            return placedAny;
        }

        /// <summary>
        /// Hangs an optional dead end (an elite chamber or a secret vault) off an ordinary room,
        /// preferring rooms off the main route. Placed after loops, so the route never depends on it.
        /// </summary>
        private static void PlaceDeadEnd(DungeonLayout layout, List<RoomBlueprint> candidates, DungeonSettings settings, System.Random random)
        {
            var offRoute = new List<PlacedRoom>();
            var onRoute = new List<PlacedRoom>();
            foreach (PlacedRoom room in layout.Rooms)
            {
                RoomCategory category = room.Blueprint.Category;
                if (category != RoomCategory.Combat && category != RoomCategory.Corridor && category != RoomCategory.Treasure)
                {
                    continue;
                }

                (layout.IsOnMainPath(room) ? onRoute : offRoute).Add(room);
            }

            Shuffle(offRoute, random);
            Shuffle(onRoute, random);
            offRoute.AddRange(onRoute);
            foreach (PlacedRoom host in offRoute)
            {
                if (Attach(layout, host, candidates, settings, random) != null)
                {
                    return;
                }
            }
        }

        /// <summary>Joins a new room to one of <paramref name="room"/>'s free doorways. Returns null if none fit anywhere.</summary>
        private static PlacedRoom Attach(DungeonLayout layout, PlacedRoom room, List<RoomBlueprint> candidates, DungeonSettings settings, System.Random random)
        {
            if (!room.HasCapacity)
            {
                return null;
            }

            var sockets = new List<int>();
            for (int s = 0; s < room.Blueprint.Sockets.Count; s++)
            {
                if (!room.IsSocketUsed(s) && layout.RoomAt(room.SocketTarget(s)) == null)
                {
                    sockets.Add(s);
                }
            }

            Shuffle(sockets, random);
            foreach (int socket in sockets)
            {
                Direction side = room.Blueprint.Sockets[socket].side;
                Vector2Int target = room.SocketTarget(socket);

                foreach (RoomBlueprint design in WeightedOrder(candidates, random, settings.avoidRepeats ? layout : null))
                {
                    int firstTurn = random.Next(4);
                    for (int turn = 0; turn < (settings.turnRooms ? 4 : 1); turn++)
                    {
                        RoomBlueprint blueprint = settings.turnRooms ? design.Turned(firstTurn + turn) : design;
                        var matching = new List<int>();
                        for (int t = 0; t < blueprint.Sockets.Count; t++)
                        {
                            if (blueprint.Sockets[t].side == side.Opposite())
                            {
                                matching.Add(t);
                            }
                        }

                        Shuffle(matching, random);
                        foreach (int theirs in matching)
                        {
                            Vector2Int origin = target - blueprint.Sockets[theirs].cell;
                            if (!layout.Fits(blueprint, origin))
                            {
                                continue;
                            }

                            PlacedRoom placed = layout.Place(blueprint, origin);
                            layout.Connect(room, socket, placed, theirs);
                            return placed;
                        }
                    }
                }
            }

            return null;
        }

        /// <summary>Opens some doorways between rooms that happen to sit side by side with facing doorways.</summary>
        private static void AddLoops(DungeonLayout layout, float chance, System.Random random)
        {
            foreach (PlacedRoom room in layout.Rooms)
            {
                for (int s = 0; s < room.Blueprint.Sockets.Count; s++)
                {
                    if (room.IsSocketUsed(s) || !room.HasCapacity)
                    {
                        continue;
                    }

                    PlacedRoom other = layout.RoomAt(room.SocketTarget(s));
                    if (other == null || other.Index < room.Index || !other.HasCapacity || AreLinked(room, other))
                    {
                        continue;
                    }

                    int theirs = FindFacingSocket(room, s, other);
                    if (theirs >= 0 && random.NextDouble() < chance)
                    {
                        layout.Connect(room, s, other, theirs);
                    }
                }
            }
        }

        private static int FindFacingSocket(PlacedRoom room, int socket, PlacedRoom other)
        {
            Vector2Int cell = room.SocketTarget(socket);
            Direction side = room.Blueprint.Sockets[socket].side.Opposite();
            for (int t = 0; t < other.Blueprint.Sockets.Count; t++)
            {
                if (!other.IsSocketUsed(t) && other.Blueprint.Sockets[t].side == side && other.SocketCell(t) == cell)
                {
                    return t;
                }
            }

            return -1;
        }

        private static bool AreLinked(PlacedRoom a, PlacedRoom b)
        {
            foreach (RoomLink link in a.Links)
            {
                if (link.Other(a) == b)
                {
                    return true;
                }
            }

            return false;
        }

        private static List<RoomBlueprint> Of(IReadOnlyList<RoomBlueprint> blueprints, params RoomCategory[] categories)
        {
            var result = new List<RoomBlueprint>();
            foreach (RoomBlueprint blueprint in blueprints)
            {
                if (Array.IndexOf(categories, blueprint.Category) >= 0 && blueprint.Weight > 0f)
                {
                    result.Add(blueprint);
                }
            }

            return result;
        }

        /// <summary>
        /// A random order where heavier blueprints tend to come first. Given a layout, each time a design is already in it
        /// makes that design an eighth as likely.
        /// </summary>
        private static List<RoomBlueprint> WeightedOrder(List<RoomBlueprint> blueprints, System.Random random, DungeonLayout layout)
        {
            var keyed = new List<KeyValuePair<double, RoomBlueprint>>();
            foreach (RoomBlueprint blueprint in blueprints)
            {
                double u = Math.Max(1e-9, random.NextDouble());
                double weight = blueprint.Weight;
                foreach (PlacedRoom placed in layout != null ? layout.Rooms : Array.Empty<PlacedRoom>())
                {
                    weight *= placed.Blueprint.Name == blueprint.Name ? 0.125 : 1.0;
                }

                keyed.Add(new KeyValuePair<double, RoomBlueprint>(Math.Log(u) / weight, blueprint));
            }

            keyed.Sort((a, b) => b.Key.CompareTo(a.Key));
            var ordered = new List<RoomBlueprint>(keyed.Count);
            foreach (KeyValuePair<double, RoomBlueprint> pair in keyed)
            {
                ordered.Add(pair.Value);
            }

            return ordered;
        }

        private static void Shuffle<T>(List<T> list, System.Random random)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}

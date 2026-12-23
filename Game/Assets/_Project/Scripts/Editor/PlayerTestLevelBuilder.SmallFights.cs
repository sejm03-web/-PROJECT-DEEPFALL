using System.Collections.Generic;
using Deepfall.Dungeon;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Small fighting rooms (0.8.12): two for each place, one cell each. Before these, nearly every fight was in a hall.
    /// Each breaks up what you can see, so a small room is a tight fight rather than an empty one.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        private static IEnumerable<RoomTemplate> BuildSmallFightRooms(LevelMaterials m)
        {
            yield return BuildGuardroom(m);
            yield return BuildOssuary(m);
            yield return BuildSideChapel(m);
            yield return BuildBaptistery(m);
            yield return BuildBrokenGuardhouse(m);
            yield return BuildKennels(m);
        }

        /// <summary>A chest-high barricade of planks. Along x, or along z when turned.</summary>
        private static void Barricade(Transform room, Vector3 foot, float length, bool turned, LevelMaterials m)
        {
            Vector3 along = turned ? Vector3.forward : Vector3.right;
            Quaternion facing = Quaternion.LookRotation(along);
            foreach (float y in new[] { 0.25f, 0.62f, 0.99f })
            {
                Box("Plank", room, foot + Vector3.up * y, new Vector3(0.1f, 0.3f, length), facing * Quaternion.Euler(y * 5f - 3f, 0f, 0f), m.Wood);
            }

            foreach (float end in new[] { -0.42f, 0.42f })
            {
                Box("Post", room, foot + along * (end * length) + Vector3.up * 0.6f, new Vector3(0.2f, 1.2f, 0.2f), facing, m.Wood);
            }
        }

        /// <summary>Where the guards ate and slept on watch, thrown into a barricade when the dead came.</summary>
        private static RoomTemplate BuildGuardroom(LevelMaterials m)
        {
            return BuildRoom("Room_Guardroom", RoomCategory.Combat, 1, 1, 2f, 4, m, room =>
            {
                DressBlockFaces(Block("Stub", room, new Vector3(0f, 0f, 8.2f), new Vector3(3.4f, RoomHeight, 8.6f), m.Wall), Vector3.back, Vector3.forward, Vector3.right);
                Barricade(room, new Vector3(3f, 0f, 3.6f), 2.2f, false, m);
                Barricade(room, new Vector3(8.8f, 0f, 8.4f), 2.2f, true, m);
                Prop(room, "Furniture/Table_Big", new Vector3(9.6f, 0f, 3f), 20f, solid: true);
                Prop(room, "Clutter/Mug", new Vector3(9.4f, 0.83f, 3f), 0f);
                Prop(room, "Lamps/Candlestick_Small", new Vector3(9.9f, 0.83f, 2.7f), 0f, lit: true);
                Prop(room, "Furniture/Stool_square", new Vector3(8.2f, 0f, 2.1f), 35f);
                Prop(room, "Furniture/WeaponRack_Small", new Vector3(0.85f, 0f, 2.2f), 90f, solid: true);
                Prop(room, "Clutter/Shield", new Vector3(3.4f, 0f, 4.1f), 70f);
                Marker(room, MarkerKind.Enemy, new Vector3(1.9f, 0f, 10.2f), 150f);
                Marker(room, MarkerKind.Enemy, new Vector3(10.2f, 0f, 8.6f), 250f);
                Marker(room, MarkerKind.Enemy, new Vector3(2.4f, 0f, 2f), 45f);
                Marker(room, MarkerKind.Crate, new Vector3(0.9f, 0f, 11f), 10f);
                Marker(room, MarkerKind.LooseItem, new Vector3(10.6f, 0f, 10.6f), 0f);
            });
        }

        /// <summary>Four bays of bones set round a crossing like a pinwheel. Each can only be seen into from one side.</summary>
        private static RoomTemplate BuildOssuary(LevelMaterials m)
        {
            return BuildRoom("Room_Ossuary", RoomCategory.Combat, 1, 1, 2f, 4, m, room =>
            {
                DressBlockFaces(Block("Bay_N", room, new Vector3(3.4f, 0f, 7.9f), new Vector3(3.8f, RoomHeight, Cell), m.Wall), Vector3.left, Vector3.right, Vector3.back);
                DressBlockFaces(Block("Bay_E", room, new Vector3(7.9f, 0f, 8.2f), new Vector3(Cell, RoomHeight, 8.6f), m.Wall), Vector3.forward, Vector3.back, Vector3.left);
                DressBlockFaces(Block("Bay_S", room, new Vector3(8.2f, 0f, 0f), new Vector3(8.6f, RoomHeight, 4.1f), m.Wall), Vector3.left, Vector3.right, Vector3.forward);
                DressBlockFaces(Block("Bay_W", room, new Vector3(0f, 0f, 3.4f), new Vector3(4.1f, RoomHeight, 3.8f), m.Wall), Vector3.forward, Vector3.back, Vector3.right);
                int i = 0;
                foreach (Vector3 heap in new[] { new Vector3(1.1f, 0f, 11f), new Vector3(11f, 0f, 11f), new Vector3(11f, 0f, 1.1f), new Vector3(1.1f, 0f, 1.1f) })
                {
                    Vector3 inward = (new Vector3(6f, 0f, 6f) - heap).normalized;
                    Prop(room, "Clutter/Skull", heap, 40f * i);
                    Prop(room, "Clutter/Skull", heap + inward * 0.4f + Vector3.right * 0.2f, 130f + 50f * i);
                    Prop(room, "Clutter/Bone", heap + inward * 0.7f, 70f * i);
                    i++;
                }

                Prop(room, "Lamps/Candlestick", new Vector3(3f, 0f, 11.2f), 0f, lit: true);
                Prop(room, "Lamps/Candlestick", new Vector3(9f, 0f, 0.8f), 0f, lit: true);
                Marker(room, MarkerKind.Enemy, new Vector3(1.8f, 0f, 9.4f), 150f);
                Marker(room, MarkerKind.Enemy, new Vector3(9.6f, 0f, 10.2f), 240f);
                Marker(room, MarkerKind.Enemy, new Vector3(10.2f, 0f, 2.6f), 330f);
                Marker(room, MarkerKind.LooseItem, new Vector3(2.4f, 0f, 1.8f), 0f);
                Marker(room, MarkerKind.Crate, new Vector3(11f, 0f, 9.4f), 0f);
            }, torches: false);
        }

        /// <summary>A chapel off the nave: an arch across it, pews pushed out of line, and a saint in the corner.</summary>
        private static RoomTemplate BuildSideChapel(LevelMaterials m)
        {
            return BuildRoom("Room_SideChapel", RoomCategory.Combat, 1, 1, 2f, 4, m, room =>
            {
                foreach (float z in new[] { 3.3f, 8.7f })
                {
                    Column(room, 3.4f, z, RoomHeight, m);
                    Column(room, 8.6f, z, RoomHeight, m);
                    PointedArch(room, new Vector3(3.4f, 0f, z), new Vector3(8.6f, 0f, z), 2.9f, 1.7f, m, 0.3f);
                }

                Pew(room, new Vector3(1.7f, 0f, 4f), 8f, m);
                Pew(room, new Vector3(10.2f, 0f, 3.9f), -14f, m);
                Pew(room, new Vector3(1.8f, 0f, 8.3f), 170f, m);
                Statue(room, new Vector3(10.6f, 0f, 10.6f), 225f, m);
                Marker(room, MarkerKind.Enemy, new Vector3(9.4f, 0f, 9f), 225f);
                Marker(room, MarkerKind.Enemy, new Vector3(1.8f, 0f, 10.2f), 135f);
                Marker(room, MarkerKind.Enemy, new Vector3(10.2f, 0f, 2f), 315f);
                Marker(room, MarkerKind.LooseItem, new Vector3(1.6f, 0f, 1.7f), 0f);
                Marker(room, MarkerKind.Crate, new Vector3(0.9f, 0f, 11.1f), 15f);
            }, shape: Cathedral());
        }

        /// <summary>A font sunk in the floor, with a walk all round it. Going through is quicker, and slower to fight in.</summary>
        private static RoomTemplate BuildBaptistery(LevelMaterials m)
        {
            var font = new Rect(3.8f, 4.2f, 4.4f, 3.6f);
            return BuildRoom("Room_Baptistery", RoomCategory.Combat, 1, 1, 2f, 4, m, room =>
            {
                Pool(room, font, -0.9f, 2);
                Stairs(room, "Steps_E", new Vector3(font.xMax - RunFor(0.9f), -0.9f, 6f), Vector3.right, m, 1.6f, 0.9f);
                Stairs(room, "Steps_W", new Vector3(font.xMin + RunFor(0.9f), -0.9f, 6f), Vector3.left, m, 1.6f, 0.9f);
                var corners = new[] { new Vector3(3.3f, 0f, 3.6f), new Vector3(8.7f, 0f, 3.6f), new Vector3(8.7f, 0f, 8.4f), new Vector3(3.3f, 0f, 8.4f) };
                for (int i = 0; i < 4; i++)
                {
                    Column(room, corners[i].x, corners[i].z, RoomHeight, m);
                    PointedArch(room, corners[i], corners[(i + 1) % 4], 2.9f, 1.6f, m, 0.3f);
                }

                Marker(room, MarkerKind.Enemy, new Vector3(1.7f, 0f, 9.8f), 135f);
                Marker(room, MarkerKind.Enemy, new Vector3(10.2f, 0f, 9.8f), 225f);
                Marker(room, MarkerKind.Enemy, new Vector3(10.2f, 0f, 2f), 315f);
                Marker(room, MarkerKind.LooseItem, new Vector3(1.5f, 0f, 1.6f), 0f);
                Marker(room, MarkerKind.Crate, new Vector3(11f, 0f, 11f), 0f);
            }, shape: Cathedral(pit: font, pitDepth: 0.9f));
        }

        /// <summary>One room of a guardhouse, its inner walls broken down to cover.</summary>
        private static RoomTemplate BuildBrokenGuardhouse(LevelMaterials m)
        {
            return BuildRoom("Room_BrokenGuardhouse", RoomCategory.Combat, 1, 1, 2f, 4, m, room =>
            {
                Grime(room, m, 41);
                BrokenWall(room, new Vector3(0.4f, 0f, 8.3f), Vector3.right, m, 3.1f, 2.4f, 1.2f);
                BrokenWall(room, new Vector3(11.6f, 0f, 3.6f), Vector3.left, m, 2.8f, 1.6f, 1f);
                Rubble(room, new Vector3(10.3f, 0f, 10.3f), 1.5f, 1.4f, m, 42);
                Rubble(room, new Vector3(2.2f, 0f, 2.4f), 1f, 0.8f, m, 43);
                Timber(room, new Vector3(8.4f, 0f, 9.4f), new Vector3(11.6f, 4.2f, 11.2f), m, 0.28f);
                Roots(room, new Vector3(WallThickness, 4.8f, 10f), Vector3.right, 3f, m, 44);
                Puddle(room, new Vector3(8.6f, 0f, 1.9f), 1.8f, m, 2, 4.8f);
                Marker(room, MarkerKind.Enemy, new Vector3(1.9f, 0f, 10.2f), 150f);
                Marker(room, MarkerKind.Enemy, new Vector3(10.4f, 0f, 1.9f), 320f);
                Marker(room, MarkerKind.Enemy, new Vector3(8.6f, 0f, 7.9f), 225f);
                Marker(room, MarkerKind.LooseItem, new Vector3(0.9f, 0f, 9.4f), 0f);
                Marker(room, MarkerKind.Crate, new Vector3(3.6f, 0f, 11.1f), 12f);
            }, shape: Fortress());
        }

        /// <summary>Where the garrison kept its hounds: stalls of old timber down two sides, some of them broken open.</summary>
        private static RoomTemplate BuildKennels(LevelMaterials m)
        {
            return BuildRoom("Room_Kennels", RoomCategory.Combat, 1, 1, 2f, 4, m, room =>
            {
                Grime(room, m, 51);
                foreach ((float from, float to, float z) in new[] { (0.4f, 3.2f, 3.6f), (0.4f, 3.2f, 8.4f), (8.8f, 11.6f, 3.6f), (8.8f, 11.6f, 8.4f) })
                {
                    foreach (float y in new[] { 0.35f, 0.85f, 1.35f })
                    {
                        Timber(room, new Vector3(from, y, z), new Vector3(to, y, z), m, 0.16f, solid: true);
                    }

                    float outer = from < 6f ? to : from;
                    Timber(room, new Vector3(outer, 0f, z), new Vector3(outer, 2f, z), m, 0.24f, solid: true);
                }

                // Fronts still standing on two of the four.
                foreach ((float x, float a, float b) in new[] { (3.2f, 0.4f, 2.1f), (8.8f, 9.9f, 11.6f) })
                {
                    foreach (float y in new[] { 0.35f, 0.85f, 1.35f })
                    {
                        Timber(room, new Vector3(x, y, a), new Vector3(x, y, b), m, 0.16f, solid: true);
                    }
                }

                Prop(room, "Clutter/Bone", new Vector3(1.4f, 0f, 1.4f), 50f);
                Prop(room, "Clutter/Bone", new Vector3(10.4f, 0f, 1.6f), 160f);
                Prop(room, "Clutter/Skull", new Vector3(10.9f, 0f, 10.8f), 210f);
                Prop(room, "Clutter/Bucket", new Vector3(3.8f, 0f, 9f), 0f);
                Rubble(room, new Vector3(1.6f, 0f, 10.8f), 0.9f, 0.6f, m, 52);
                Puddle(room, new Vector3(7.9f, 0f, 9.6f), 1.5f, m, 1);
                Marker(room, MarkerKind.Enemy, new Vector3(1.8f, 0f, 2.6f), 60f);
                Marker(room, MarkerKind.Enemy, new Vector3(10.2f, 0f, 2.2f), 330f);
                Marker(room, MarkerKind.Enemy, new Vector3(10.2f, 0f, 9.6f), 240f);
                Marker(room, MarkerKind.LooseItem, new Vector3(11f, 0f, 1f), 0f);
                Marker(room, MarkerKind.Crate, new Vector3(0.9f, 0f, 0.9f), 0f);
            }, shape: Fortress());
        }
    }
}

using System.Collections.Generic;
using Deepfall.Dungeon;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// More corridors and treasure rooms (0.8.6): two more of each for each place. With only one design apiece, these
    /// were the rooms a floor had to repeat.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        private static IEnumerable<RoomTemplate> BuildSmallDungeonRooms(LevelMaterials m)
        {
            // A ring round one great pillar: you can't see who is on the other side.
            yield return BuildRoom("Room_Rotunda", RoomCategory.Corridor, 1, 1, 1f, 4, m, room =>
            {
                DressCorners(room, 2.6f, 9.4f, m);
                DressBlockFaces(Block("Core", room, new Vector3(4.9f, 0f, 4.9f), new Vector3(7.1f, RoomHeight, 7.1f), m.Wall),
                    Vector3.left, Vector3.right, Vector3.forward, Vector3.back);
                Marker(room, MarkerKind.Enemy, new Vector3(8.2f, 0f, 8.2f), 225f);
                Marker(room, MarkerKind.LooseItem, new Vector3(3.6f, 0f, 8.3f), 0f);
                Prop(room, "Clutter/Skull", new Vector3(8.8f, 0f, 3.2f), 200f);
                Prop(room, "Clutter/Bone", new Vector3(8.4f, 0f, 2.9f), 40f);
                Prop(room, "Lamps/Candlestick", new Vector3(4.4f, 0f, 4.4f), 0f, lit: true);
                Prop(room, "Lamps/Candlestick", new Vector3(7.6f, 0f, 7.6f), 0f, lit: true);
            }, torches: false, corridorHalfWidth: 3.4f);

            // A long passage that widens in the middle, with ways off it on both sides.
            yield return BuildRoom("Room_LongPassage", RoomCategory.Corridor, 2, 1, 1f, 4, m, room =>
            {
                const float a = 4.4f, b = 7.6f;
                foreach ((string name, float from, float to, float inset, Vector3[] sides) in new[]
                {
                    ("W", 0f, a, a, new[] { Vector3.right }),
                    ("M", b, 24f - b, 2.8f, new[] { Vector3.left, Vector3.right }),
                    ("E", 24f - a, 24f, a, new[] { Vector3.left }),
                })
                {
                    var south = new List<Vector3>(sides) { Vector3.forward };
                    var north = new List<Vector3>(sides) { Vector3.back };
                    DressBlockFaces(Block($"Side_S{name}", room, new Vector3(from, 0f, 0f), new Vector3(to, RoomHeight, inset), m.Wall), south.ToArray());
                    DressBlockFaces(Block($"Side_N{name}", room, new Vector3(from, 0f, Cell - inset), new Vector3(to, RoomHeight, Cell), m.Wall), north.ToArray());
                }

                Prop(room, "Furniture/Barrel_Closed", new Vector3(8.6f, 0f, 3.5f), 0f, solid: true);
                Prop(room, "Furniture/Barrel_Open", new Vector3(9.6f, 0f, 3.4f), 30f, solid: true);
                Prop(room, "Clutter/Bag", new Vector3(15.4f, 0f, 8.7f), 120f, solid: true);
                Prop(room, "Lamps/Candlestick", new Vector3(8.2f, 0f, 8.7f), 0f, lit: true);
                Prop(room, "Lamps/Candlestick", new Vector3(14.4f, 0f, 3.3f), 0f, lit: true);
                Marker(room, MarkerKind.Enemy, new Vector3(12f, 0f, 6f), 90f);
                Marker(room, MarkerKind.Enemy, new Vector3(18f, 0f, 6f), -90f);
                Marker(room, MarkerKind.Crate, new Vector3(15.6f, 0f, 3.5f), 10f);
                Marker(room, MarkerKind.LooseItem, new Vector3(9f, 0f, 8.6f), 0f);
            }, torches: false, corridorHalfWidth: 1.6f);

            // The chest is in a stall of its own, its only opening facing the room.
            yield return BuildRoom("Room_Strongroom", RoomCategory.Treasure, 1, 1, 1f, 1, m, room =>
            {
                DressBlockFaces(Block("Stall_W", room, new Vector3(7.4f, 0f, 7.4f), new Vector3(7.8f, RoomHeight, Cell), m.Wall), Vector3.left, Vector3.right, Vector3.back);
                DressBlockFaces(Block("Stall_S", room, new Vector3(9.8f, 0f, 7.4f), new Vector3(Cell, RoomHeight, 7.8f), m.Wall), Vector3.back, Vector3.forward, Vector3.left);
                Marker(room, MarkerKind.Chest, new Vector3(10.5f, 0f, 10.5f), 225f);
                Marker(room, MarkerKind.Enemy, new Vector3(8.8f, 0f, 6.2f), 200f);
                Marker(room, MarkerKind.Enemy, new Vector3(3f, 0f, 9f), 135f);
                Marker(room, MarkerKind.Crate, new Vector3(1.4f, 0f, 1.4f), 25f);
                Marker(room, MarkerKind.LooseItem, new Vector3(8.7f, 0f, 10.8f), 0f);
                Prop(room, "Lamps/Candlestick", new Vector3(11.2f, 0f, 8.6f), 0f, lit: true);
                Prop(room, "Clutter/Key_Rusty", new Vector3(8.9f, 0f, 8.4f), 70f);
                Prop(room, "Furniture/WeaponRack_Small", new Vector3(0.85f, 0f, 9.4f), 90f, solid: true);
                Prop(room, "Clutter/Shield", new Vector3(9.4f, 2.3f, 0.45f), 0f);
            });

            // Where somebody counted the takings: a table of coin, shelves, and the chest behind it.
            yield return BuildRoom("Room_CountingRoom", RoomCategory.Treasure, 1, 1, 1f, 1, m, room =>
            {
                Prop(room, "Furniture/Carpet_Red", new Vector3(6f, 0f, 6f), 0f);
                Prop(room, "Furniture/Table_Big", new Vector3(8.6f, 0f, 8.6f), 45f, solid: true);
                Prop(room, "Clutter/Scales", new Vector3(8.6f, 0.83f, 8.6f), 45f);
                Prop(room, "Clutter/Goblet", new Vector3(8f, 0.83f, 9.2f), 0f);
                Prop(room, "Lamps/Candlestick_Small", new Vector3(9.2f, 0.83f, 8f), 0f, lit: true);
                Prop(room, "Furniture/Shelf", new Vector3(1.6f, 0f, Cell - 0.75f), 180f, solid: true);
                Prop(room, "Furniture/Banner", new Vector3(10.58f, 4.6f, WallThickness), 0f);
                Marker(room, MarkerKind.Chest, new Vector3(10.5f, 0f, 10.5f), 225f);
                Marker(room, MarkerKind.Enemy, new Vector3(6f, 0f, 5f), 180f);
                Marker(room, MarkerKind.Enemy, new Vector3(3f, 0f, 3f), 45f);
                Marker(room, MarkerKind.Crate, new Vector3(10.6f, 0f, 1.4f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(2f, 0f, 8.6f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(9f, 0f, 2.4f), 90f);
            });
        }

        private static IEnumerable<RoomTemplate> BuildSmallCathedralRooms(LevelMaterials m)
        {
            // Four stone mourners watch a crossing.
            yield return BuildRoom("Room_MournersCrossing", RoomCategory.Corridor, 1, 1, 1f, 4, m, room =>
            {
                var corners = new[] { new Vector3(3.4f, 0f, 3.4f), new Vector3(8.6f, 0f, 3.4f), new Vector3(8.6f, 0f, 8.6f), new Vector3(3.4f, 0f, 8.6f) };
                for (int i = 0; i < 4; i++)
                {
                    Column(room, corners[i].x, corners[i].z, RoomHeight, m);
                    PointedArch(room, corners[i], corners[(i + 2) % 4], 2.9f, 1.8f, m, 0.3f);
                    Vector3 outward = (corners[i] - new Vector3(6f, 0f, 6f)).normalized;
                    Statue(room, new Vector3(6f, 0f, 6f) + outward * 6.2f, i * -90f + 45f, m);
                }

                Marker(room, MarkerKind.Enemy, new Vector3(6f, 0f, 6f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(6f, 0f, 9.6f), 0f);
            }, shape: Cathedral());

            // A passage with a sunken channel down the middle: wade through it or go round.
            var channel = new Rect(8f, 4f, 8f, 4f);
            yield return BuildRoom("Room_FloodedPassage", RoomCategory.Corridor, 2, 1, 1f, 4, m, room =>
            {
                Pool(room, channel, -0.9f, 2);
                Stairs(room, "Steps_E", new Vector3(16f - RunFor(0.9f), -0.9f, 6f), Vector3.right, m, 1.6f, 0.9f);
                Stairs(room, "Steps_W", new Vector3(8f + RunFor(0.9f), -0.9f, 6f), Vector3.left, m, 1.6f, 0.9f);
                foreach (float x in new[] { 7.4f, 16.6f })
                {
                    Column(room, x, 3.4f, RoomHeight, m);
                    Column(room, x, 8.6f, RoomHeight, m);
                    PointedArch(room, new Vector3(x, 0f, 3.4f), new Vector3(x, 0f, 8.6f), 2.9f, 1.7f, m, 0.3f);
                }

                Tomb(room, new Vector3(12f, 0f, 11f), 90f, m);
                Marker(room, MarkerKind.Enemy, new Vector3(4f, 0f, 6f), 90f);
                Marker(room, MarkerKind.Enemy, new Vector3(20f, 0f, 6f), -90f);
                Marker(room, MarkerKind.Crate, new Vector3(12f, 0f, 1.3f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(22.6f, 0f, 10.6f), 0f);
            }, shape: Cathedral(pit: channel, pitDepth: 0.9f));

            // The chest stands in the middle under four arches, like a shrine, where everything can see you open it.
            yield return BuildRoom("Room_Reliquary", RoomCategory.Treasure, 1, 1, 1f, 1, m, room =>
            {
                var corners = new[] { new Vector3(4.2f, 0f, 4.2f), new Vector3(7.8f, 0f, 4.2f), new Vector3(7.8f, 0f, 7.8f), new Vector3(4.2f, 0f, 7.8f) };
                for (int i = 0; i < 4; i++)
                {
                    Column(room, corners[i].x, corners[i].z, RoomHeight, m);
                    PointedArch(room, corners[i], corners[(i + 1) % 4], 2.8f, 1.4f, m, 0.3f);
                }

                Marker(room, MarkerKind.Chest, new Vector3(6f, 0f, 6f), 180f);
                Marker(room, MarkerKind.Enemy, new Vector3(2f, 0f, 9.6f), 135f);
                Marker(room, MarkerKind.Enemy, new Vector3(9.8f, 0f, 2.2f), -45f);
                Marker(room, MarkerKind.LooseItem, new Vector3(10.4f, 0f, 10.4f), 0f);
                Marker(room, MarkerKind.Crate, new Vector3(1.4f, 0f, 1.4f), 30f);
                Prop(room, "Lamps/Candlestick", new Vector3(4.3f, 0f, 6f), 0f, lit: true);
                Prop(room, "Lamps/Candlestick", new Vector3(7.7f, 0f, 6f), 0f, lit: true);
                Light gold = CreatePointLight("ReliquaryGlow", room, new Vector3(6f, 2.2f, 6f), 6f, 2f);
                gold.color = new Color(1f, 0.8f, 0.45f);
            }, shape: Cathedral());

            // Half under water: something is worth wading for as well as the chest.
            var sunk = new Rect(4f, 4f, 4f, 4f);
            yield return BuildRoom("Room_DrownedTreasury", RoomCategory.Treasure, 1, 1, 1f, 1, m, room =>
            {
                Pool(room, sunk, -0.9f, 1);
                Stairs(room, "Steps", new Vector3(4f + RunFor(0.9f), -0.9f, 6f), Vector3.left, m, 1.6f, 0.9f);
                Column(room, 2.6f, 9.4f, RoomHeight, m);
                Column(room, 9.4f, 2.6f, 1.4f, m);
                Statue(room, new Vector3(1.6f, 0f, 1.6f), 45f, m);
                Marker(room, MarkerKind.Chest, new Vector3(10.2f, 0f, 10.2f), 225f);
                Marker(room, MarkerKind.Enemy, new Vector3(8.8f, 0f, 9f), 225f);
                Marker(room, MarkerKind.Enemy, new Vector3(2f, 0f, 6f), 90f);
                Marker(room, MarkerKind.LooseItem, new Vector3(7.3f, -0.9f, 7.3f), 0f);
                Marker(room, MarkerKind.Crate, new Vector3(1.4f, 0f, 10.8f), 15f);
                Prop(room, "Clutter/Amphora", new Vector3(10.9f, 0.6f, 7.8f), 0f);
                Light gold = CreatePointLight("TreasuryGlow", room, new Vector3(9.8f, 1.8f, 9.8f), 6f, 2f);
                gold.color = new Color(1f, 0.8f, 0.45f);
            }, shape: Cathedral(pit: sunk, pitDepth: 0.9f));
        }
    }
}

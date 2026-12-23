using Deepfall.Hub;
using Deepfall.Net;
using Deepfall.Progression;
using Deepfall.World;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// The hideout's two bays (0.10.3): the smithy to the east, and the still-room to the west. Each opens off the hall
    /// through a wide doorway. What stands in them grows with the stations' levels.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        private const float HallSide = 8f;
        private const float BayNear = 8.5f;
        private const float BayFar = 14.5f;
        private const float BayHalf = 4f;
        private const float BayGap = 2f;
        private const float BayGapHeight = 3.4f;

        /// <summary>One end of the hall, with its bay. <paramref name="side"/> is 1 for east and -1 for west.</summary>
        private static void BuildBay(Dressing d, Transform structure, string name, float side, LevelMaterials m)
        {
            GameObject Slab(string part, float x0, float x1, float y0, float y1, float z0, float z1, Material material) =>
                Block($"{name}_{part}", structure, new Vector3(Mathf.Min(side * x0, side * x1), y0, z0), new Vector3(Mathf.Max(side * x0, side * x1), y1, z1), material);

            GameObject[] walls =
            {
                Slab("Hall_S", HallSide, BayNear, 0f, 5f, -6.5f, -BayGap, m.Wall),
                Slab("Hall_N", HallSide, BayNear, 0f, 5f, BayGap, 6.5f, m.Wall),
                Slab("Lintel", HallSide, BayNear, BayGapHeight, 5f, -BayGap, BayGap, m.Wall),
                Slab("End", BayFar, BayFar + 0.5f, 0f, 5f, -BayHalf - 0.5f, BayHalf + 0.5f, m.Wall),
                Slab("South", BayNear, BayFar, 0f, 5f, -BayHalf - 0.5f, -BayHalf, m.Wall),
                Slab("North", BayNear, BayFar, 0f, 5f, BayHalf, BayHalf + 0.5f, m.Wall),
            };
            foreach (GameObject wall in walls)
            {
                HideBehindArt(d, wall);
            }

            Slab("Ceiling", BayNear, BayFar + 0.5f, 5f, 5.3f, -BayHalf - 0.5f, BayHalf + 0.5f, m.Wall);
            GameObject floor = Slab("Floor", BayNear, BayFar + 0.5f, -0.5f, 0f, -BayHalf - 0.5f, BayHalf + 0.5f, m.Floor);
            d.Hide(floor.GetComponent<Renderer>());
            float tile = (BayFar - HallSide) / 2f;
            for (int i = 0; i < 2; i++)
            {
                foreach (float z in new[] { -2f, 2f })
                {
                    Piece(d, "Tiles/FloorTIle", new Vector3(side * (HallSide + tile * (i + 0.5f)), 0f, z), 0f, new Vector3(tile / 4f, 1f, 1f));
                }
            }

            Vector3 into = Vector3.left * side, outOf = Vector3.right * side;
            Vector3 At(float x, float z) => new Vector3(side * x, 0f, z);
            WallFace(d, At(HallSide, -6f), At(HallSide, -BayGap), into);
            WallFace(d, At(HallSide, BayGap), At(HallSide, 6f), into);
            WallFace(d, At(HallSide, -BayGap), At(HallSide, BayGap), into, BayGapHeight, 5f);
            WallFace(d, At(BayNear, -BayHalf), At(BayNear, -BayGap), outOf);
            WallFace(d, At(BayNear, BayGap), At(BayNear, BayHalf), outOf);
            WallFace(d, At(BayNear, -BayGap), At(BayNear, BayGap), outOf, BayGapHeight, 5f);
            WallFace(d, At(BayFar, -BayHalf), At(BayFar, 0f), into);
            WallFace(d, At(BayFar, 0f), At(BayFar, BayHalf), into);
            float middle = (BayNear + BayFar) * 0.5f;
            foreach ((float a, float b) in new[] { (BayNear, middle), (middle, BayFar) })
            {
                WallFace(d, At(a, -BayHalf), At(b, -BayHalf), Vector3.forward);
                WallFace(d, At(a, BayHalf), At(b, BayHalf), Vector3.back);
            }

            foreach (float z in new[] { -BayGap - 0.2f, BayGap + 0.2f })
            {
                Piece(d, "Tiles/Pillar", At((HallSide + BayNear) * 0.5f, z), 0f, new Vector3(0.95f, 1f, 0.95f));
            }

            Piece(d, "Lamps/Torch_Wall", At(BayFar, 0f) + Vector3.up * 2.4f, Yaw(into), Vector3.one, lit: true);
            CreatePointLight($"Light_{name}", structure, At(middle, 0f) + Vector3.up * 3.2f, 11f, 3.4f);
        }

        /// <summary>
        /// A station's looks: one for broken, then what each level adds. All but the first are put away by
        /// <see cref="PutAway"/> once furnished, since furnishing something put away doesn't work.
        /// </summary>
        private static Transform[] Stages(Transform hub, GameObject bench, HideoutShare hideout, Station station)
        {
            var stages = new Transform[StationRules.MaxLevel + 1];
            var objects = new GameObject[stages.Length];
            for (int i = 0; i < stages.Length; i++)
            {
                stages[i] = Group($"{bench.name}_{i}", hub);
                stages[i].gameObject.AddComponent<Dressing>();
                objects[i] = stages[i].gameObject;
            }

            var look = bench.AddComponent<StationLook>();
            Assign(look, "hideout", hideout);
            Assign(look, "stages", objects);
            var shown = new SerializedObject(look);
            shown.FindProperty("station").enumValueIndex = (int)station;
            shown.ApplyModifiedPropertiesWithoutUndo();
            return stages;
        }

        /// <summary>Leaves a station as a new player finds it.</summary>
        private static void PutAway(Transform[] stages, Station station)
        {
            int level = StationRules.StartLevel(station);
            for (int i = 0; i < stages.Length; i++)
            {
                stages[i].gameObject.SetActive(i == 0 ? level == 0 : i <= level);
            }
        }

        /// <summary>The blacksmith's corner: an anvil, and a forge that grows from a bed of coals to a proper chimney.</summary>
        private static void FurnishForge(Transform hub, HideoutShare hideout, GameObject anvil, LevelMaterials m)
        {
            // The anvil stands on a stump in place of the plain block, which still does the colliding.
            anvil.GetComponent<Renderer>().enabled = false;
            Vector3 a = anvil.transform.localPosition;
            a.y = 0f;
            void Iron(string part, float y, Vector3 size, float x = 0f) => Ornament(Box($"Anvil_{part}", hub, a + new Vector3(x, y, 0f), size, Quaternion.identity, m.Metal));
            Ornament(Box("Anvil_Stump", hub, a + new Vector3(0f, 0.23f, 0f), new Vector3(0.56f, 0.46f, 0.56f), Quaternion.Euler(0f, 12f, 0f), m.Wood));
            Iron("Foot", 0.5f, new Vector3(0.46f, 0.08f, 0.34f));
            Iron("Waist", 0.6f, new Vector3(0.26f, 0.14f, 0.2f));
            Iron("Face", 0.74f, new Vector3(0.62f, 0.15f, 0.26f));
            Iron("Horn", 0.76f, new Vector3(0.24f, 0.08f, 0.14f), -0.41f);

            Transform[] s = Stages(hub, anvil, hideout, Station.Forge);
            const float x = 10.4f, z = 3.45f;
            Box("Forge_Base", s[1], new Vector3(x, 0.4f, z), new Vector3(1.7f, 0.8f, 1f), Quaternion.identity, m.Wall);
            Ornament(Box("Forge_Coals", s[1], new Vector3(x, 0.83f, z), new Vector3(1.2f, 0.08f, 0.6f), Quaternion.identity, m.Flame));
            StageLight(s[1], new Vector3(x, 1.3f, z - 0.5f), new Color(1f, 0.5f, 0.2f), 4f, 1.6f);

            Ornament(Box("Forge_Hood", s[2], new Vector3(x, 1.95f, z + 0.05f), new Vector3(1.7f, 0.35f, 0.9f), Quaternion.identity, m.Wall));
            Ornament(Box("Forge_Chimney", s[2], new Vector3(x, 3.55f, z + 0.2f), new Vector3(0.9f, 2.9f, 0.6f), Quaternion.identity, m.Wall));
            foreach (float post in new[] { -0.75f, 0.75f })
            {
                Ornament(Box("Forge_Post", s[2], new Vector3(x + post, 1.3f, z + 0.35f), new Vector3(0.18f, 1f, 0.2f), Quaternion.identity, m.Wall));
            }

            Box("Bellows", s[2], new Vector3(x + 1.25f, 0.55f, z), new Vector3(0.6f, 0.3f, 0.5f), Quaternion.Euler(0f, 0f, 14f), m.Leather);
            Prop(s[2], "Furniture/Barrel_Open", new Vector3(12.4f, 0f, 3.5f), 0f, 0.8f, solid: true);
            Prop(s[2], "Clutter/FirewoodStack", new Vector3(9f, 0f, 3.5f), 0f);

            Prop(s[3], "Furniture/WeaponRack_Small", new Vector3(8.85f, 0f, 2.75f), 90f, solid: true);
            Prop(s[3], "Furniture/Banner", new Vector3(14.4f, 4.75f, 2f), -90f, 0.75f);
            Ornament(Box("Forge_Band", s[3], new Vector3(x, 1.78f, z + 0.04f), new Vector3(1.8f, 0.1f, 1f), Quaternion.identity, m.Metal));
            Ornament(Box("Forge_Blaze", s[3], new Vector3(x, 0.98f, z), new Vector3(0.7f, 0.3f, 0.35f), Quaternion.Euler(0f, 30f, 0f), m.Flame));
            StageLight(s[3], new Vector3(x, 1.4f, z - 0.7f), new Color(1f, 0.45f, 0.15f), 6f, 1.8f);
            PutAway(s, Station.Forge);
        }

        /// <summary>The armourer's corner: a stand of armour for every level.</summary>
        private static void FurnishArmoury(Transform hub, HideoutShare hideout, GameObject bench, LevelMaterials m)
        {
            Transform[] s = Stages(hub, bench, hideout, Station.ArmourBench);
            ArmourStand(s[1], new Vector3(12.3f, 0f, -3.55f), m.Leather, false, m);
            ArmourStand(s[2], new Vector3(11.2f, 0f, -3.55f), m.Cloth, false, m);
            Planks(s[2], new Vector3(9.6f, 1.5f, -3.85f), 1.5f, m);
            Prop(s[2], "Clutter/Bag", new Vector3(9.3f, 1.54f, -3.83f), 20f);
            Prop(s[2], "Clutter/Scroll_Stack", new Vector3(9.9f, 1.54f, -3.83f), 0f);
            ArmourStand(s[3], new Vector3(10.1f, 0f, -3.45f), m.Metal, true, m);
            Prop(s[3], "Furniture/Banner", new Vector3(14.4f, 4.75f, -2f), -90f, 0.75f);
            StageLight(s[3], new Vector3(11f, 2.4f, -2.6f), new Color(1f, 0.9f, 0.72f), 4f, 1.3f);
            PutAway(s, Station.ArmourBench);
        }

        private static void ArmourStand(Transform within, Vector3 at, Material armour, bool full, LevelMaterials m)
        {
            Transform stand = Group("ArmourStand", within);
            stand.localPosition = at;
            Box("Base", stand, new Vector3(0f, 0.05f, 0f), new Vector3(0.5f, 0.1f, 0.5f), Quaternion.identity, m.Wood);
            Box("Post", stand, new Vector3(0f, 0.6f, 0f), new Vector3(0.09f, 1.1f, 0.09f), Quaternion.identity, m.Wood);
            Box("Chest", stand, new Vector3(0f, 1.2f, 0f), new Vector3(0.44f, 0.56f, 0.28f), Quaternion.identity, armour);
            foreach (float side in new[] { -1f, 1f })
            {
                Ornament(Box("Shoulder", stand, new Vector3(side * 0.29f, 1.39f, 0f), new Vector3(0.2f, 0.17f, 0.3f), Quaternion.Euler(0f, 0f, side * -14f), armour));
                if (full)
                {
                    Ornament(Box("Tasset", stand, new Vector3(side * 0.13f, 0.78f, 0.04f), new Vector3(0.21f, 0.32f, 0.26f), Quaternion.Euler(0f, 0f, side * 6f), armour));
                }
            }

            Ornament(Box("Head", stand, new Vector3(0f, 1.66f, 0f), new Vector3(0.24f, 0.28f, 0.26f), Quaternion.identity, full ? armour : m.Wood));
        }

        /// <summary>Two shelves on a wall, one above the other. Things stand on the lower at its height plus 0.04.</summary>
        private static void Planks(Transform within, Vector3 at, float width, LevelMaterials m)
        {
            foreach (float up in new[] { 0f, 0.55f })
            {
                Ornament(Box("Shelf", within, at + Vector3.up * up, new Vector3(width, 0.05f, 0.28f), Quaternion.identity, m.Wood));
                foreach (float side in new[] { -0.4f, 0.4f })
                {
                    Ornament(Box("Bracket", within, at + new Vector3(width * side, up - 0.09f, 0f), new Vector3(0.05f, 0.14f, 0.2f), Quaternion.identity, m.Wood));
                }
            }
        }

        /// <summary>What the higher levels bring to the medical station: a cot, then a full pharmacy.</summary>
        private static void FurnishInfirmary(Transform second, Transform third, LevelMaterials m)
        {
            Box("Cot", second, new Vector3(-11.2f, 0.28f, 3.45f), new Vector3(2f, 0.36f, 0.86f), Quaternion.identity, m.Wood);
            Ornament(Box("Mattress", second, new Vector3(-11.2f, 0.51f, 3.45f), new Vector3(1.92f, 0.12f, 0.78f), Quaternion.identity, m.Paper));
            Ornament(Box("Pillow", second, new Vector3(-12f, 0.61f, 3.45f), new Vector3(0.3f, 0.1f, 0.5f), Quaternion.Euler(0f, 5f, 0f), m.Paper));
            Ornament(Box("Blanket", second, new Vector3(-10.7f, 0.58f, 3.45f), new Vector3(0.95f, 0.06f, 0.88f), Quaternion.identity, m.Cloth));
            Prop(second, "Clutter/Bucket", new Vector3(-9.8f, 0f, 3.5f), 0f);

            Planks(third, new Vector3(-11.2f, 1.6f, 3.85f), 1.9f, m);
            Prop(third, "Clutter/Jar_Full", new Vector3(-11.9f, 1.64f, 3.85f), 0f);
            Prop(third, "Clutter/Potion_Red", new Vector3(-11.5f, 1.64f, 3.85f), 0f);
            Prop(third, "Clutter/Potion_Red", new Vector3(-11.25f, 1.64f, 3.85f), 60f);
            Prop(third, "Clutter/Plant_Root", new Vector3(-10.8f, 1.64f, 3.85f), 30f);
            Prop(third, "Clutter/Jar_Full", new Vector3(-10.5f, 1.64f, 3.85f), 90f);
            Prop(third, "Clutter/Book_Big_Red", new Vector3(-11.6f, 2.19f, 3.85f), 0f);
            Prop(third, "Clutter/Jug", new Vector3(-10.9f, 2.19f, 3.85f), 0f);
            Prop(third, "Lamps/Candlestick", new Vector3(-13.9f, 0f, 3.5f), 0f, lit: true);
        }

        /// <summary>What the higher levels bring to the alchemy station: a stocked shelf, then a great cauldron.</summary>
        private static void FurnishStill(Transform second, Transform third, LevelMaterials m)
        {
            Planks(second, new Vector3(-12f, 1.5f, -3.85f), 1.9f, m);
            Prop(second, "Clutter/Beaker_Full_Var1", new Vector3(-12.7f, 1.54f, -3.85f), 0f);
            Prop(second, "Clutter/Beaker_Full_Var2", new Vector3(-12.35f, 1.54f, -3.85f), 0f);
            Prop(second, "Clutter/Potion_Green", new Vector3(-12f, 1.54f, -3.85f), 0f);
            Prop(second, "Clutter/Potion_Blue", new Vector3(-11.7f, 1.54f, -3.85f), 0f);
            Prop(second, "Clutter/Jar_Full", new Vector3(-11.3f, 1.54f, -3.85f), 0f);
            Prop(second, "Clutter/Skull", new Vector3(-12.5f, 2.09f, -3.85f), 0f);
            Prop(second, "Clutter/Book_Big_Green", new Vector3(-11.6f, 2.09f, -3.85f), 0f);

            Prop(third, "Clutter/Cauldron_Full", new Vector3(-11.4f, Foot("Clutter/Cauldron_Full"), -2.9f), 0f, solid: true);
            Prop(third, "Clutter/CrystalBall_Stand", new Vector3(-12.05f, 2.09f, -3.85f), 0f);
            Prop(third, "Clutter/CrystalBall", new Vector3(-12.05f, 2.09f, -3.85f), 0f);
            StageLight(third, new Vector3(-11.4f, 1.5f, -2.8f), new Color(0.35f, 1f, 0.45f), 4.5f, 1.7f);
        }

        /// <summary>How far a piece must be raised to stand on the floor, for those not made from the feet up.</summary>
        private static float Foot(string key)
        {
            GameObject prefab = DressingCatalogue.Active != null ? DressingCatalogue.Active.Find(key) : null;
            if (prefab == null)
            {
                return 0f;
            }

            GameObject copy = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
            float lowest = float.MaxValue;
            foreach (Renderer part in copy.GetComponentsInChildren<Renderer>())
            {
                lowest = Mathf.Min(lowest, part.bounds.min.y);
            }

            Object.DestroyImmediate(copy);
            Debug.Log($"DEEPFALL: {key} is raised {-lowest:0.00} m to stand on the floor.");
            return -lowest;
        }

        private static void StageLight(Transform within, Vector3 at, Color colour, float range, float intensity)
        {
            Light light = CreatePointLight("StageLight", within, at, range, intensity);
            light.color = colour;
        }
    }
}

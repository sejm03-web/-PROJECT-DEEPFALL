using Deepfall.Progression;
using Deepfall.Dungeon;
using Deepfall.Hub;
using Deepfall.Items;
using Deepfall.World;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// What stands in the hub: the fire, stash, boards and portals round a glowing well, and the shells of its areas. Each area is
    /// built as if it opened to the west at x = 8 (or to the east at x = -8) and is then moved whole into its place: see Cuts.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        private const float HouseHeight = 4f;
        private const float HouseHalf = 4.5f;
        private const float ArenaHalf = 6.5f;
        private const float ArenaFar = 19f;

        /// <summary>
        /// Puts a finished group in its place: its anchor at a distance from the well, turned so what faced away from the
        /// room faces outward. <paramref name="outward"/> is that direction as it was built.
        /// </summary>
        private static void Settle(Transform group, Vector3 anchor, Vector3 outward, float bearing, float distance, float height = 0f)
        {
            Quaternion turn = Quaternion.Euler(0f, bearing - Quaternion.LookRotation(outward).eulerAngles.y, 0f);
            Vector3 at = Quaternion.Euler(0f, bearing, 0f) * Vector3.forward * distance + Vector3.up * height;
            group.SetLocalPositionAndRotation(at - turn * anchor, turn);
        }

        /// <summary>An area, ready to be furnished.</summary>
        private static Transform Area(string name, Transform hub)
        {
            Transform area = Group($"Area_{name}", hub);
            area.gameObject.AddComponent<Dressing>();
            return area;
        }

        private static void SettleArea(Transform area, float side)
        {
            Cut place = Cuts[area.name];
            Settle(area, new Vector3(side * HallSide, 0f, 0f), Vector3.right * side, place.Bearing, place.Distance, place.Height);
        }

        // ---------------------------------------------------------------- The ground and the middle

        /// <summary>The fountain in the middle (0.18.2): the keeper, whoever they were, with water running over from their bowl.</summary>
        private static void BuildWell(Transform hub, LevelMaterials m)
        {
            Transform well = Group("Well", hub);
            Material stone = PaintedPlaces.Materials[3];
            Shape("Stones", well, PaintedPlaces.FountainStone(), Vector3.zero, Quaternion.identity, 1f, stone);
            Shape("Bed", well, Turned("Fountain_Bed", 12, new Vector2(1.7f, 0.5f), new Vector2(0f, 0.52f)), Vector3.zero, Quaternion.identity, 1f, m.Damp);
            Shape("Water", well, Turned("Fountain_Water", 24, new Vector2(1.62f, 0f), new Vector2(0f, 0.002f)), Vector3.up * 1.04f, Quaternion.identity, 1f, Water("Pool", 1, new Color(0.16f, 0.52f, 0.85f), 0.9f, 1f, 0f, 1f));

            // Facing whoever arrives. Other centrepieces take its place.
            Transform keeper = Group("Keeper", well);
            keeper.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Shape("Figure", keeper, PaintedPlaces.Keeper(), new Vector3(0f, 0.7f, -0.45f), Quaternion.identity, 1f, stone);
            Material fall = Water("Pour", 0, new Color(0.5f, 0.8f, 1f), 0.75f, 1.2f, 0.6f, 3.6f);
            foreach (float x in new[] { -0.26f, 0f, 0.26f })
            {
                Shape("Pour", keeper, PourMesh(x == 0f ? 1f : 0.6f), new Vector3(x, 3.42f, 1.02f - Mathf.Abs(x) * 0.5f), Quaternion.Euler(0f, x * 70f, 0f), 1f, fall);
            }

            Light light = CreatePointLight("WellLight", keeper, new Vector3(0f, 1.9f, 1.4f), 13f, 5.5f);
            light.color = new Color(0.36f, 0.7f, 1f);

            // Steps you can stand on, and a basin you can't walk through.
            foreach (float turn in new[] { 0f, 45f })
            {
                foreach ((float across, float top) in new[] { (5.2f, 0.18f), (4.2f, 0.36f), (3.1f, 4.6f) })
                {
                    Box("Solid", well, Vector3.up * top * 0.5f, new Vector3(across, top, across), Quaternion.Euler(0f, turn, 0f), m.Wall).GetComponent<Renderer>().enabled = false;
                }
            }

        }

        /// <summary>Water curving over a lip and down into the basin.</summary>
        private static Mesh PourMesh(float wide)
        {
            var points = new System.Collections.Generic.List<Vector3>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var normals = new System.Collections.Generic.List<Vector3>();
            var order = new System.Collections.Generic.List<int>();
            const int rows = 10;
            for (int i = 0; i <= rows; i++)
            {
                float t = i / (float)rows, y = -2.36f * t * t, z = 0.34f * t, half = wide * Mathf.Lerp(0.11f, 0.07f, t) * (1f + 0.25f * Mathf.Sin(i * 1.9f));
                foreach (float side in new[] { -1f, 1f })
                {
                    points.Add(new Vector3(side * half, y, z));
                    uvs.Add(new Vector2(side * 0.5f + 0.5f, 1f - t));
                    normals.Add(Vector3.forward);
                }

                if (i > 0)
                {
                    int k = i * 2;
                    order.AddRange(new[] { k - 2, k - 1, k, k - 1, k + 1, k });
                }
            }

            return KeepFlat($"Fountain_Pour_{Mathf.RoundToInt(wide * 10f)}", points, uvs, normals, order);
        }

        /// <summary>A material that shines by itself, and lets things behind show if it is given an alpha.</summary>
        private static Material Glow(string name, Color colour)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", colour);
            if (colour.a < 1f)
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 2f);
                material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                material.SetFloat("_ZWrite", 0f);
                material.SetFloat("_Cull", 0f);
                material.SetOverrideTag("RenderType", "Transparent");
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.SetShaderPassEnabled("ShadowCaster", false);
                material.SetShaderPassEnabled("DepthOnly", false);
                material.renderQueue = 3000;
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        // ---------------------------------------------------------------- Buildings and ruins

        /// <summary>A room built into the rock: three walls, a wide front and a banner in its own colour.</summary>
        private static void House(Transform area, float side, Material banner, LevelMaterials m)
        {
            Transform shell = Group("Shell", area);
            Dressing d = DressingFor(shell);
            Vector3 At(float x, float y, float z) => new Vector3(side * x, y, z);
            GameObject Slab(string part, float x0, float x1, float y0, float y1, float z0, float z1, Material material) =>
                Block(part, shell, Vector3.Min(At(x0, y0, z0), At(x1, y1, z1)), Vector3.Max(At(x0, y0, z0), At(x1, y1, z1)), material);
            const float open = 3f, lintel = 3.1f;
            Slab("End", BayFar, BayFar + 0.5f, 0f, HouseHeight, -HouseHalf, HouseHalf, m.Wall);
            Slab("South", HallSide, BayFar, 0f, HouseHeight, -HouseHalf, -BayHalf, m.Wall);
            Slab("North", HallSide, BayFar, 0f, HouseHeight, BayHalf, HouseHalf, m.Wall);
            Slab("Front_S", HallSide, BayNear, 0f, HouseHeight, -BayHalf, -open, m.Wall);
            Slab("Front_N", HallSide, BayNear, 0f, HouseHeight, open, BayHalf, m.Wall);

            Slab("Lintel", HallSide - 0.06f, BayNear, lintel, HouseHeight, -open - 0.3f, open + 0.3f, m.OldWood);
            Slab("Ceiling", HallSide, BayFar + 0.5f, HouseHeight, HouseHeight + 0.15f, -HouseHalf, HouseHalf, m.OldWood);

            Vector3 into = Vector3.left * side;
            string name = area.parent.name;
            LineRoom(shell, side, name);

            HouseTiers(area, side, banner, m);
            Outfit(area, side, name);
            if (name != "Area_Garden")
            {
                Piece(d, "Lamps/Torch_Wall", At(BayFar, 2.4f, 0f), Yaw(into), Vector3.one, lit: true);
            }

            CreatePointLight("HouseLight", shell, At(11.3f, 3.1f, 0f), 11f, 5.5f);
        }

        /// <summary>What is left of a building nobody has cared for: broken walls, fallen beams and a front choked with stone.</summary>
        private static Transform Ruin(Transform area, float side, int seed, LevelMaterials m, float half)
        {
            Transform ruin = Group("Ruin", area);
            Vector3 At(float x, float y, float z) => new Vector3(side * x, y, z);
            float[] Heights(int count, int salt)
            {
                var heights = new float[count];
                for (int i = 0; i < count; i++)
                {
                    int roll = (seed * 31 + salt * 17 + i * 53) % 100;
                    heights[i] = 0.7f + roll * 0.028f;
                }

                return heights;
            }

            Vector3 along = Vector3.right * side;
            BrokenWall(ruin, At(HallSide, 0f, -HouseHalf + 0.25f), along, m, Heights(6, 1));
            BrokenWall(ruin, At(HallSide, 0f, HouseHalf - 0.25f), along, m, Heights(6, 2));
            BrokenWall(ruin, At(BayFar + 0.25f, 0f, -4f), Vector3.forward, m, Heights(8, 3));
            Rubble(ruin, At(9.3f, 0f, -0.9f), 1.5f, 1.2f, m, seed + 1);
            Rubble(ruin, At(9.1f, 0f, 1.2f), 1.1f, 0.8f, m, seed + 2);
            Rubble(ruin, At(12.6f, 0f, 1.4f), 1.7f, 1.4f, m, seed + 3);
            Timber(ruin, At(8.4f, 2.6f, -3f), At(13f, 0.4f, 1f), m, 0.28f);
            Timber(ruin, At(9f, 0.3f, 2.6f), At(14.3f, 2.8f, -1.5f), m, 0.24f);
            Timber(ruin, At(8.6f, 0.2f, -1.9f), At(9.6f, 2.3f, 2.8f), m, 0.2f);

            Vector3 low = At(HallSide, 0f, -half), high = At(BayNear, 7f, half);
            Block("Barrier", ruin, Vector3.Min(low, high), Vector3.Max(low, high), m.Wall).GetComponent<Renderer>().enabled = false;
            return ruin;
        }

        /// <summary>The training ground: a round floor with a low wall, open to the cavern, with the captain's rack at the back.</summary>
        private static void Arena(Transform area, LevelMaterials m)
        {
            Transform ring = Group("Ring", area);
            Dressing d = DressingFor(ring);
            GameObject[] walls =
            {
                Block("End", ring, new Vector3(ArenaFar, 0f, -ArenaHalf), new Vector3(ArenaFar + 0.5f, 2.6f, ArenaHalf), m.Wall),
                Block("South", ring, new Vector3(HallSide, 0f, -ArenaHalf), new Vector3(ArenaFar, 1.6f, -ArenaHalf + 0.5f), m.Wall),
                Block("North", ring, new Vector3(HallSide, 0f, ArenaHalf - 0.5f), new Vector3(ArenaFar, 1.6f, ArenaHalf), m.Wall),
                Block("Front_S", ring, new Vector3(HallSide, 0f, -ArenaHalf + 0.5f), new Vector3(HallSide + 0.5f, 1.6f, -2.6f), m.Wall),
                Block("Front_N", ring, new Vector3(HallSide, 0f, 2.6f), new Vector3(HallSide + 0.5f, 1.6f, ArenaHalf - 0.5f), m.Wall),
            };
            foreach (GameObject wall in walls)
            {
                Vector3 c = wall.transform.localPosition, s = wall.transform.localScale;
                NoCollider(Box("Cap", ring, new Vector3(c.x, s.y + 0.06f, c.z), new Vector3(s.x + 0.14f, 0.12f, s.z + 0.14f), Quaternion.identity, m.Damp));
                // Nobody leaves over the wall.
                Box("Barrier", ring, new Vector3(c.x, 4f, c.z), new Vector3(s.x, 8f, s.z), Quaternion.identity, m.Wall).GetComponent<Renderer>().enabled = false;
            }

            const float x = 13.3f;
            Shape("Sand", ring, Turned("Arena_Sand", 24, new Vector2(4.7f, 0f), new Vector2(4.6f, 0.035f), new Vector2(0f, 0.035f)), new Vector3(x, 0f, 0f), Quaternion.identity, 1f, m.Dummy);
            Shape("Circle", ring, Turned("Arena_Circle", 24, new Vector2(4.05f, 0f), new Vector2(4.05f, 0.045f), new Vector2(3.85f, 0.045f), new Vector2(3.85f, 0f)), new Vector3(x, 0f, 0f), Quaternion.identity, 1f, m.Rag);
            for (int i = 0; i < 4; i++)
            {
                NoCollider(Box("Star", ring, new Vector3(x, 0.03f, 0f), new Vector3(i % 2 == 0 ? 6.6f : 4f, 0.03f, 0.3f), Quaternion.Euler(0f, i * 45f, 0f), m.Rag));
            }

            foreach (float z in new[] { -ArenaHalf + 0.25f, -2.6f, 2.6f, ArenaHalf - 0.25f })
            {
                Piece(d, "Tiles/Pillar", new Vector3(HallSide + 0.25f, 0f, z), 0f, new Vector3(0.8f, 0.6f, 0.8f));
            }

            ArenaTiers(area, m);
            ArenaDecor(area, m);
            Brazier(ring, new Vector3(17.6f, 0f, -5f), m);
            Brazier(ring, new Vector3(17.6f, 0f, 5f), m);
        }

        // ---------------------------------------------------------------- What stands on the plaza

        /// <summary>A way down: an arch on two steps, its light facing the well. <paramref name="material"/> null leaves it dark and broken.</summary>
        private static Transform Portal(Transform hub, HubController controller, Deepfall.Net.HideoutShare hideout, string name, float along, Material material, Color glow, LevelMaterials m)
        {
            Transform gate = Group($"Gate_{name}", hub);
            foreach (float side in new[] { -1f, 1f })
            {
                Box("Pillar", gate, new Vector3(side * 1.4f, 1.6f, 0f), new Vector3(0.6f, 3.2f, 0.9f), Quaternion.identity, m.Wall).GetComponent<Renderer>().enabled = false;
            }

            // The solid parts are plain; what is seen is the stonework over them (0.14.8).
            Box("Step", gate, new Vector3(0f, 0.05f, 0f), new Vector3(3.6f, 0.1f, 1.7f), Quaternion.identity, m.Damp).GetComponent<Renderer>().enabled = false;
            Shape("Stones", gate, PortalStones(name), Vector3.zero, Quaternion.identity, 1f, PaintedPlaces.Materials[3]);
            Transform open = Group("Open", gate), broken = Group("Broken", gate);
            Shape("Portal", open, PortalOpening(), Vector3.zero, Quaternion.identity, 1f, PortalLight(name, glow));
            PortalSmoke(open, name, glow);
            CreatePointLight("Glow", open, new Vector3(0f, 1.6f, -1f), 6f, 2.4f).color = glow;
            Rubble(broken, new Vector3(0.2f, 0.1f, 0f), 0.9f, 0.8f, m, 7);

            // What the player uses, open or not: it fills the arch, unseen.
            GameObject arch = Block("Arch", gate, new Vector3(-1.1f, 0.1f, -0.12f), new Vector3(1.1f, 3.3f, 0.12f), m.Wall);
            arch.GetComponent<Renderer>().enabled = false;
            var portal = arch.AddComponent<ExpeditionGate>();
            Assign(portal, "hub", controller);
            Assign(portal, "hideout", hideout);
            Assign(portal, "open", open.gameObject);
            Assign(portal, "broken", broken.gameObject);
            var named = new SerializedObject(portal);
            named.FindProperty("expeditionName").stringValue = name;
            named.ApplyModifiedPropertiesWithoutUndo();
            portal.Show(name == ExpeditionRules.Shallows);

            // In a row on the terrace, all facing the same way.
            Settle(gate, Vector3.zero, Vector3.forward, PortalBearing, 13.6f, TerraceHeight);
            gate.localPosition += gate.localRotation * Vector3.right * along;
            return gate;
        }

        /// <summary>The fire: a stone hearth standing free, with its chimney, and somewhere to sit.</summary>
        private static void PlaceHearth(Transform hub, HubController controller, float bearing, LevelMaterials m)
        {
            Transform fire = Area("Hearth", hub);
            Piece(DressingFor(fire), "Furniture/Fireplace", new Vector3(8f, 0f, -3.8f), -90f, Vector3.one, solid: true, lit: true);
            Block("Back", fire, new Vector3(7.95f, 0f, -5.1f), new Vector3(8.6f, 2.6f, -2.5f), m.Wall);
            NoCollider(Block("Mantel", fire, new Vector3(7.7f, 2.6f, -5.25f), new Vector3(8.75f, 2.85f, -2.35f), m.Damp));
            NoCollider(Block("Chimney", fire, new Vector3(7.85f, 2.85f, -4.5f), new Vector3(8.6f, 4.4f, -3.1f), m.Wall));
            BuildHearth(fire, m);
            foreach (float z in new[] { -5.9f, -1.7f })
            {
                Prop(fire, "Furniture/Bench", new Vector3(5.9f, 0f, z), 0f, 0.9f, solid: true);
            }

            ByTheFire(fire, controller, m);
            Settle(fire, new Vector3(8f, 0f, -3.8f), Vector3.right, bearing, 9.6f);
        }

        private static LootContainer PlaceStash(Transform hub, HubController controller, float bearing, LevelMaterials m)
        {
            Transform store = Area("Stash", hub);
            GameObject box = Block("Stash", store, new Vector3(-7.9f, 0f, -5.3f), new Vector3(-6.7f, 1f, -2.5f), m.Metal);
            DressStash(DressingFor(store), box);
            LootContainer stash = box.AddComponent<LootContainer>();
            ConfigureContainer(stash, "Stash", null, 10, 8, "Open");

            // A lean-to over it.
            Block("Back", store, new Vector3(-8.25f, 0f, -5.8f), new Vector3(-8.05f, 2.5f, -2f), m.Wood);
            foreach (float z in new[] { -5.7f, -2.1f })
            {
                Block("Post", store, new Vector3(-6.5f, 0f, z - 0.08f), new Vector3(-6.34f, 2.15f, z + 0.08f), m.OldWood);
                NoCollider(Block("PostFoot", store, new Vector3(-6.53f, 0f, z - 0.11f), new Vector3(-6.31f, 0.16f, z + 0.11f), m.Metal));
                NoCollider(Block("WallPost", store, new Vector3(-8.06f, 0f, z - 0.07f), new Vector3(-7.94f, 2.5f, z + 0.07f), m.OldWood));
                // Braces, from the posts out to the beams.
                float inward = z < -4f ? 1f : -1f;
                NoCollider(Box("Brace", store, new Vector3(-6.42f, 1.86f, z + inward * 0.27f), new Vector3(0.08f, 0.76f, 0.09f), Quaternion.Euler(inward * 45f, 0f, 0f), m.Wood));
                NoCollider(Box("Rafter", store, new Vector3(-7.25f, 2.4f, z), new Vector3(2.2f, 0.12f, 0.1f), Quaternion.Euler(0f, 0f, -12f), m.OldWood));
            }

            NoCollider(Block("Plate", store, new Vector3(-6.49f, 2.1f, -6.05f), new Vector3(-6.35f, 2.24f, -1.75f), m.OldWood));
            NoCollider(Block("Rail", store, new Vector3(-8.05f, 1.35f, -5.7f), new Vector3(-7.98f, 1.5f, -2.1f), m.OldWood));
            NoCollider(Box("Roof", store, new Vector3(-7.25f, 2.52f, -3.9f), new Vector3(2.4f, 0.06f, 4.5f), Quaternion.Euler(0f, 0f, -12f), m.Wood));
            Prop(store, "Furniture/Barrel_Closed", new Vector3(-7.5f, 0f, -6.4f), 20f, solid: true);
            CreatePointLight("StashLight", store, new Vector3(-6.4f, 1.9f, -3.9f), 4.5f, 1.8f);
            // The chest of spoils stands beside it (0.11.4).
            GameObject spoils = Block("Spoils", store, new Vector3(-7.95f, 0f, -1.35f), new Vector3(-7.05f, 0.55f, 0.05f), m.Rag);
            NoCollider(Block("SpoilsLid", store, new Vector3(-8f, 0.55f, -1.4f), new Vector3(-7f, 0.8f, 0.1f), m.OldWood));
            foreach (float z in new[] { -1.2f, -0.1f })
            {
                NoCollider(Block("SpoilsBand", store, new Vector3(-8.03f, 0f, z - 0.06f), new Vector3(-6.97f, 0.83f, z + 0.06f), m.Metal));
            }

            NoCollider(Block("SpoilsLock", store, new Vector3(-6.99f, 0.42f, -0.75f), new Vector3(-6.92f, 0.66f, -0.55f), m.Metal));
            Transform shine = Group("SpoilsGlow", store);
            CreatePointLight("Light", shine, new Vector3(-6.7f, 1.1f, -0.65f), 3.5f, 2.2f).color = new Color(1f, 0.78f, 0.3f);
            var chest = spoils.AddComponent<RewardChest>();
            Assign(chest, "hub", controller);
            Assign(chest, "glow", shine.gameObject);
            Settle(store, new Vector3(-8.05f, 0f, -3.9f), Vector3.left, bearing, 9.4f);
            return stash;
        }

        private static void PlaceBoards(Transform hub, HubController controller, LevelMaterials m)
        {
            Transform quests = Area("QuestBoard", hub);
            BuildQuestBoard(quests, controller, m);
            Settle(quests, new Vector3(4.3f, 0f, -5.9f), Vector3.back, 268f, 10f);

            Transform records = Area("Records", hub);
            BuildRecordsBoard(records, controller, m);
            Settle(records, new Vector3(1.85f, 0f, -5.9f), Vector3.back, 128.5f, 12.4f);
            BuildMirror(hub, controller, m);

            Transform coop = Area("Coop", hub);
            BuildCoopBoard(coop, controller, BuildCoopAvatar(m), m);
            Settle(coop, new Vector3(-2.5f, 0f, 5.75f), Vector3.forward, 66f, 8.8f);
        }

        // ---------------------------------------------------------------- The areas

        private static void PlaceMerchant(Transform hub, HubController controller, Deepfall.Net.HideoutShare hideout, ItemSet items, LevelMaterials m)
        {
            Transform area = OpenArea(hub, "Merchant", Progression.Area.Merchant, 1f, controller, hideout, m);
            House(area, 1f, m.MerchantGreen, m);
            GameObject counter = Block("MerchantCounter", area, new Vector3(11.9f, 0f, -1.2f), new Vector3(13.1f, 0.95f, 1.2f), m.Wood);
            DressCounter(counter);
            Prop(area, "Lamps/Candlestick", new Vector3(12.8f, 0.95f, 0.85f), 0f, lit: true);
            LootContainer wares = counter.AddComponent<LootContainer>();
            ConfigureContainer(wares, "Merchant", null, 10, 8, "Trade with");
            var merchant = counter.AddComponent<Merchant>();
            Assign(merchant, "hub", controller);
            Assign(merchant, "counter", wares);
            ConfigureMerchant(merchant, items);
            Npc(area, "Odo the Merchant", "Buys your finds, sells supplies", wares, new Vector3(13.8f, 0f, 0f), -90f, m.MerchantGreen, null, m);

            // A striped awning over the front, and goods to either side.
            for (int i = 0; i < 9; i++)
            {
                float z = -4f + i;
                NoCollider(Box("Awning", area, new Vector3(7.25f, 2.95f, z), new Vector3(1.7f, 0.05f, 1f), Quaternion.Euler(0f, 0f, 14f), i % 2 == 0 ? m.Rag : m.Paper));
            }

            foreach (float z in new[] { -4.3f, 4.3f })
            {
                Block("AwningPost", area, new Vector3(6.45f, 0f, z - 0.06f), new Vector3(6.57f, 2.75f, z + 0.06f), m.OldWood);
            }

            Prop(area, "Furniture/Barrel_Closed", new Vector3(9.4f, 0f, 3.4f), 0f, solid: true);
            Prop(area, "Furniture/Barrel_Open", new Vector3(10.3f, 0f, 3.5f), 40f, solid: true);
            Prop(area, "Furniture/ChestSmall", new Vector3(9.4f, 0f, -3.4f), 0f, 1.2f, solid: true);
            Prop(area, "Clutter/Bag", new Vector3(10.5f, 0f, -3.4f), 20f, 1.6f);
            Planks(area, new Vector3(12.6f, 1.6f, -3.85f), 2f, m);
            Prop(area, "Clutter/Jug", new Vector3(12f, 1.64f, -3.85f), 0f);
            Prop(area, "Clutter/Jar_Full", new Vector3(12.5f, 1.64f, -3.85f), 0f);
            Prop(area, "Clutter/Amphora", new Vector3(13.2f, 0f, 3.4f), 0f);
            SettleArea(area.parent, 1f);
        }

        private static void PlaceTraining(Transform hub, HubController controller, Deepfall.Net.HideoutShare hideout, ItemSet items, LevelMaterials m)
        {
            Transform area = OpenArea(hub, "Training", Progression.Area.Training, 1f, controller, hideout, m);
            Arena(area, m);
            GameObject post = Block("TrainerPost", area, new Vector3(18.2f, 0f, 0.9f), new Vector3(18.8f, 1.8f, 2.3f), m.Metal);
            DressBlock(post, "Furniture/WeaponRack_Big", new Vector3(1.16f, 1.4f, 0.73f), -90f);
            var trainer = post.AddComponent<Trainer>();
            Assign(trainer, "hub", controller);
            Assign(trainer, "settings", LoadOrCreateUpgradeSettings(items.Relic));
            // A fire of his own, and a warm light on his face (0.16.1): the blue one left him in the dark.
            Brazier(area, new Vector3(18.4f, 0f, -2.4f), m);
            CreatePointLight("TrainerLight", area, new Vector3(16.3f, 2.5f, 0.5f), 6f, 2.6f).color = new Color(1f, 0.80f, 0.56f);
            PlaceRing(area, controller, m);
            Npc(area, "Captain Vey", "Training: permanent upgrades", trainer, new Vector3(18f, 0f, -0.3f), -90f, m.TrainerBlue, m.Metal, m);
            SettleArea(area.parent, 1f);
        }
    }
}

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
    /// The hub (0.11.1): a round plaza on a rock in a great cavern. The fire, stash, boards and portals stand round a glowing
    /// well, and eight areas stand round the edge, every 45 degrees. Each area is built as if it opened to the west at x = 8
    /// (or to the east at x = -8) and is then moved whole into its place.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        /// <summary>From the well to the front of the buildings.</summary>
        private const float PlazaRim = 16f;
        private const float RingRadius = 8f;
        private const float HouseHeight = 4f;
        private const float HouseHalf = 4.5f;
        private const float ArenaHalf = 6.5f;
        private const float ArenaFar = 19f;

        /// <summary>Half the width of what stands at each bearing, clockwise from north.</summary>
        private static readonly float[] PlotHalf = { HouseHalf, HouseHalf, HouseHalf, HouseHalf, ArenaHalf, HouseHalf, HouseHalf, HouseHalf };

        /// <summary>
        /// Puts a finished group in its place: its anchor at a distance from the well, turned so what faced away from the
        /// room faces outward. <paramref name="outward"/> is that direction as it was built.
        /// </summary>
        private static void Settle(Transform group, Vector3 anchor, Vector3 outward, float bearing, float distance)
        {
            Quaternion turn = Quaternion.Euler(0f, bearing - Quaternion.LookRotation(outward).eulerAngles.y, 0f);
            Vector3 at = Quaternion.Euler(0f, bearing, 0f) * Vector3.forward * distance;
            group.SetLocalPositionAndRotation(at - turn * anchor, turn);
        }

        /// <summary>An area, ready to be furnished.</summary>
        private static Transform Area(string name, Transform hub)
        {
            Transform area = Group($"Area_{name}", hub);
            area.gameObject.AddComponent<Dressing>();
            return area;
        }

        private static void SettleArea(Transform area, float side, float bearing) =>
            Settle(area, new Vector3(side * HallSide, 0f, 0f), Vector3.right * side, bearing, PlazaRim);

        // ---------------------------------------------------------------- The ground and the middle

        private static void BuildPlaza(Transform hub, LevelMaterials m)
        {
            RenderSettings.ambientLight = new Color(0.2f, 0.205f, 0.225f);
            RenderSettings.fogColor = new Color(0.03f, 0.036f, 0.045f);
            RenderSettings.fogDensity = 0.014f;

            Transform ground = Group("Ground", hub);
            var paving = ground.gameObject.AddComponent<Dressing>();
            GameObject floor = Block("Floor", ground, new Vector3(-34f, -1f, -34f), new Vector3(34f, 0f, 34f), m.Floor);
            floor.GetComponent<Renderer>().enabled = false;
            Mesh rock = Turned("Plaza_Rock", 28, new Vector2(3f, -20f), new Vector2(12f, -13f), new Vector2(20f, -7f), new Vector2(28f, -3f), new Vector2(30f, -0.9f), new Vector2(29f, -0.03f), new Vector2(0f, -0.03f));
            Shape("Rock", ground, rock, Vector3.zero, Quaternion.identity, 1f, m.Floor);
            for (float x = -26f; x <= 26f; x += 4f)
            {
                for (float z = -26f; z <= 26f; z += 4f)
                {
                    if (new Vector2(x, z).magnitude < 25.5f)
                    {
                        // No two neighbours alike: five sets of slabs, each laid any way round (0.14.8).
                        int which = Mathf.RoundToInt(x * 7f + z * 13f + 1000f);
                        Piece(paving, "Tiles/FloorTIle" + (which / 2 * 3 % 5 + 1), new Vector3(x, 0f, z), (which * 5 / 3 % 4) * 90f, Vector3.one);
                    }
                }
            }

            PrefabUtility.InstantiatePrefab(BuildCavernSky().gameObject, hub);
            // A cold light from far above, so the plaza can be read at a glance.
            for (int i = 0; i < 4; i++)
            {
                Vector3 at = Quaternion.Euler(0f, 45f + i * 90f, 0f) * new Vector3(0f, 11f, 13f);
                CreatePointLight("CavernLight", hub, at, 30f, 60f).color = new Color(0.6f, 0.72f, 0.95f);
            }

            BuildWell(hub, m);
            BuildRailings(hub, m);
        }

        /// <summary>The well in the middle: steps, a basin, and a light that rises out of it.</summary>
        private static void BuildWell(Transform hub, LevelMaterials m)
        {
            Transform well = Group("Well", hub);
            Mesh steps = Turned("Plaza_Steps", 8, new Vector2(3f, 0f), new Vector2(3f, 0.18f), new Vector2(2.45f, 0.18f), new Vector2(2.45f, 0.36f), new Vector2(0f, 0.36f));
            Mesh basin = Turned("Plaza_Basin", 8, new Vector2(1.7f, 0.36f), new Vector2(1.55f, 0.55f), new Vector2(1.7f, 1f), new Vector2(1.85f, 1.05f), new Vector2(1.85f, 1.2f), new Vector2(1.5f, 1.2f), new Vector2(1.4f, 0.8f), new Vector2(0f, 0.8f));
            Mesh pillar = Turned("Plaza_Pillar", 8, new Vector2(0.45f, 0.8f), new Vector2(0.28f, 1.1f), new Vector2(0.24f, 1.7f), new Vector2(0.62f, 1.95f), new Vector2(0.66f, 2.1f), new Vector2(0.5f, 2.1f), new Vector2(0f, 1.98f));
            Shape("Steps", well, steps, Vector3.zero, Quaternion.identity, 1f, m.Wall);
            Shape("Basin", well, basin, Vector3.zero, Quaternion.identity, 1f, m.Damp);
            Shape("Pillar", well, pillar, Vector3.zero, Quaternion.identity, 1f, m.Damp);

            var blue = new Color(0.3f, 0.62f, 1f);
            Shape("Water", well, Turned("Plaza_Water", 8, new Vector2(1.42f, 0f), new Vector2(0f, 0.01f)), Vector3.up * 1.02f, Quaternion.identity, 1f, Glow("Plaza_Water", new Color(0.08f, 0.24f, 0.44f)));
            Mesh crystal = Turned("Plaza_Crystal", 6, new Vector2(0f, 0f), new Vector2(0.26f, 0.45f), new Vector2(0f, 1.25f));
            Shape("Crystal", well, crystal, Vector3.up * 2.05f, Quaternion.identity, 1f, Glow("Plaza_Crystal", new Color(0.55f, 0.82f, 1f)));
            foreach ((float wide, float alpha) in new[] { (0.1f, 0.5f), (0.24f, 0.2f) })
            {
                Shape($"Beam_{wide}", well, Turned($"Plaza_Beam_{(int)(wide * 100f)}", 10, new Vector2(wide, 0f), new Vector2(wide * 0.4f, 16f)), Vector3.up * 2.8f, Quaternion.identity, 1f, Glow($"Plaza_Beam_{(int)(wide * 100f)}", new Color(blue.r, blue.g, blue.b, alpha)));
            }

            // Steps you can stand on, and a basin you can't walk through.
            foreach (float turn in new[] { 0f, 45f })
            {
                foreach ((float across, float top) in new[] { (5.2f, 0.18f), (4.2f, 0.36f), (3.1f, 2.4f) })
                {
                    Box("Solid", well, Vector3.up * top * 0.5f, new Vector3(across, top, across), Quaternion.Euler(0f, turn, 0f), m.Wall).GetComponent<Renderer>().enabled = false;
                }
            }

            Light light = CreatePointLight("WellLight", well, new Vector3(0f, 3.4f, 0f), 15f, 5f);
            light.color = blue;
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

        /// <summary>A low wall and rail across each gap between two areas, with a brazier before it.</summary>
        private static void BuildRailings(Transform hub, LevelMaterials m)
        {
            Transform rails = Group("Railings", hub);
            rails.gameObject.AddComponent<Dressing>();
            for (int i = 0; i < PlotHalf.Length; i++)
            {
                Vector3 Corner(int plot, float side) => Quaternion.Euler(0f, plot * 45f, 0f) * new Vector3(side * (PlotHalf[plot % PlotHalf.Length] - 0.2f), 0f, PlazaRim + 0.25f);
                Vector3 a = Corner(i, 1f), b = Corner(i + 1, -1f);
                Vector3 middle = (a + b) * 0.5f;
                float length = Vector3.Distance(a, b);
                Quaternion along = Quaternion.LookRotation(b - a);
                Box("Wall", rails, middle + Vector3.up * 0.28f, new Vector3(0.4f, 0.56f, length), along, m.Wall);
                NoCollider(Box("Cap", rails, middle + Vector3.up * 0.6f, new Vector3(0.52f, 0.1f, length), along, m.Damp));
                NoCollider(Box("Rail", rails, middle + Vector3.up * 1.12f, new Vector3(0.12f, 0.12f, length), along, m.OldWood));
                int posts = Mathf.Max(2, Mathf.RoundToInt(length / 1.1f));
                for (int p = 0; p <= posts; p++)
                {
                    NoCollider(Box("Post", rails, Vector3.Lerp(a, b, p / (float)posts) + Vector3.up * 0.9f, new Vector3(0.12f, 0.56f, 0.12f), along, m.OldWood));
                }

                // Nobody climbs over, whatever they stand on.
                Box("Barrier", rails, middle + Vector3.up * 3.5f, new Vector3(0.3f, 7f, length), along, m.Wall).GetComponent<Renderer>().enabled = false;
                Brazier(rails, middle.normalized * (middle.magnitude - 0.95f), m);
            }
        }

        // ---------------------------------------------------------------- Buildings and ruins

        /// <summary>A building open to the plaza: three walls, a wide front, a pitched roof and a banner in its own colour.</summary>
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

            Vector3 into = Vector3.left * side, outOf = Vector3.right * side;
            foreach (float z in new[] { -1f, 1f })
            {
                Piece(d, "Tiles/Pillar", At(HallSide + 0.1f, 0f, z * (open + 0.1f)), 0f, new Vector3(0.6f, 0.62f, 0.6f));
            }

            // The roof: two pitched slopes over the ceiling, and a boarded gable.
            const float pitch = 27f, eaves = 0.45f;
            float rise = Mathf.Tan(pitch * Mathf.Deg2Rad);
            float slope = (HouseHalf + eaves) / Mathf.Cos(pitch * Mathf.Deg2Rad);
            foreach (float z in new[] { -1f, 1f })
            {
                Vector3 centre = At((HallSide + BayFar) * 0.5f + 0.1f, HouseHeight + 0.12f + (HouseHalf - eaves) * 0.5f * rise, z * (HouseHalf + eaves) * 0.5f);
                NoCollider(Box("Roof", shell, centre, new Vector3(BayFar - HallSide + 1.5f, 0.16f, slope), Quaternion.Euler(z * pitch, 0f, 0f), m.Root));
                Quaternion lay = Quaternion.Euler(z * pitch, 0f, 0f);
                Shape("Slates", shell, PaintedPlaces.Slates(BayFar - HallSide + 1.6f, slope + 0.1f), centre + lay * Vector3.up * 0.08f, lay * Quaternion.Euler(0f, z < 0f ? 180f : 0f, 0f), 1f, PaintedPlaces.Materials[3]);
            }

            for (int i = 0; i < 5; i++)
            {
                float y = HouseHeight + 0.15f + i * 0.4f, half = HouseHalf - 0.1f - (i + 0.8f) * 0.4f / rise;
                if (half > 0.2f)
                {
                    NoCollider(Slab("Gable", HallSide, HallSide + 0.15f, y, y + 0.38f, -half, half, i % 2 == 0 ? m.OldWood : m.Wood));
                }
            }

            HouseTiers(area, side, banner, m);
            Piece(d, "Lamps/Torch_Wall", At(BayFar, 2.4f, 0f), Yaw(into), Vector3.one, lit: true);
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
            BrokenWall(ruin, At(HallSide + 0.25f, 0f, -4f), Vector3.forward, m, 2.6f, 1.2f);
            BrokenWall(ruin, At(HallSide + 0.25f, 0f, 2f), Vector3.forward, m, 0.9f, 2.9f);
            Rubble(ruin, At(9.3f, 0f, -0.9f), 1.5f, 1.2f, m, seed + 1);
            Rubble(ruin, At(9.1f, 0f, 1.2f), 1.1f, 0.8f, m, seed + 2);
            Rubble(ruin, At(12.6f, 0f, 1.4f), 1.7f, 1.4f, m, seed + 3);
            Timber(ruin, At(8.4f, 2.6f, -3f), At(13f, 0.4f, 1f), m, 0.28f);
            Timber(ruin, At(9f, 0.3f, 2.6f), At(14.3f, 2.8f, -1.5f), m, 0.24f);
            Timber(ruin, At(8.6f, 0.2f, -1.9f), At(9.6f, 2.3f, 2.8f), m, 0.2f);
            Roots(ruin, At(HallSide, 2.4f, -3.5f), Vector3.left * side, 2f, m, seed);
            WallMoss(ruin, At(HallSide, 0f, 3.4f), Vector3.left * side, 1f, m, seed % 3);
            if (half > HouseHalf)
            {
                BrokenWall(ruin, At(HallSide + 0.25f, 0f, -half), Vector3.forward, m, 1.3f, 2.1f);
                BrokenWall(ruin, At(HallSide + 0.25f, 0f, HouseHalf), Vector3.forward, m, 1.8f, 0.9f);
            }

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
        private static Transform Portal(Transform hub, HubController controller, Deepfall.Net.HideoutShare hideout, string name, float bearing, Material material, Color glow, LevelMaterials m)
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

            Settle(gate, Vector3.zero, Vector3.forward, bearing, RingRadius);
            return gate;
        }

        /// <summary>The fire: a stone hearth standing free, with its chimney, and somewhere to sit.</summary>
        private static void PlaceHearth(Transform hub, float bearing, LevelMaterials m)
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

            Settle(fire, new Vector3(8f, 0f, -3.8f), Vector3.right, bearing, RingRadius);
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
            Settle(store, new Vector3(-8.05f, 0f, -3.9f), Vector3.left, bearing, RingRadius);
            return stash;
        }

        private static void PlaceBoards(Transform hub, HubController controller, LevelMaterials m)
        {
            Transform quests = Area("QuestBoard", hub);
            BuildQuestBoard(quests, controller, m);
            Settle(quests, new Vector3(4.3f, 0f, -5.9f), Vector3.back, 112.5f, RingRadius);

            Transform records = Area("Records", hub);
            BuildRecordsBoard(records, controller, m);
            Settle(records, new Vector3(1.2f, 0f, -5.9f), Vector3.back, 258f, RingRadius + 0.4f);

            Transform coop = Area("Coop", hub);
            BuildCoopBoard(coop, BuildCoopAvatar(m), m);
            Settle(coop, new Vector3(-2.5f, 0f, 5.75f), Vector3.forward, 236f, RingRadius + 0.4f);
        }

        // ---------------------------------------------------------------- The areas

        private static void PlaceMerchant(Transform hub, HubController controller, Deepfall.Net.HideoutShare hideout, ItemSet items, float bearing, LevelMaterials m)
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
            SettleArea(area.parent, 1f, bearing);
        }

        private static void PlaceTraining(Transform hub, HubController controller, Deepfall.Net.HideoutShare hideout, ItemSet items, float bearing, LevelMaterials m)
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
            SettleArea(area.parent, 1f, bearing);
        }
    }
}

using Deepfall.Hub;
using Deepfall.Net;
using Deepfall.Progression;
using Deepfall.World;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>The hub's decorations (0.11.9): one group for each style in each place, in the order of DecorRules.Styles.</summary>
    public static partial class PlayerTestLevelBuilder
    {
        private static Transform[] DecorPlace(Transform within, HideoutShare hideout, Progression.Area? area, DecorKind kind, params GameObject[] usual)
        {
            Transform place = Group($"Decor_{kind}", within);
            DecorStyle[] styles = DecorRules.Of(kind);
            var groups = new Transform[styles.Length];
            var all = new Object[styles.Length];
            for (int i = 0; i < styles.Length; i++)
            {
                groups[i] = Group(styles[i].Id, place);
                groups[i].gameObject.AddComponent<Dressing>();
                all[i] = groups[i].gameObject;
            }

            var site = place.gameObject.AddComponent<DecorSite>();
            Assign(site, "hideout", hideout);
            Assign(site, "styles", all);
            Assign(site, "usual", System.Array.ConvertAll(usual, thing => (Object)thing));
            var saved = new SerializedObject(site);
            saved.FindProperty("place").intValue = DecorRules.PlaceOf(area, kind);
            saved.ApplyModifiedPropertiesWithoutUndo();
            return groups;
        }

        private static HideoutShare HideoutOf(AreaSite site) => (HideoutShare)new SerializedObject(site).FindProperty("hideout").objectReferenceValue;

        private static Material RugRed => FinishedCloth("Decor_Red", new Color(0.36f, 0.06f, 0.07f));
        private static Material RugBlue => FinishedCloth("Decor_Blue", new Color(0.09f, 0.13f, 0.3f));
        private static Material RugGreen => FinishedCloth("Decor_Green", new Color(0.1f, 0.24f, 0.14f));
        private static Material RugBone => FinishedCloth("Decor_Bone", new Color(0.62f, 0.57f, 0.47f));
        private static Material RugBlack => FinishedCloth("Decor_Black", new Color(0.07f, 0.065f, 0.07f));
        private static Material RugGold => FinishedCloth("Decor_Gold", new Color(0.6f, 0.43f, 0.15f));

        private static Material FinishedCloth(string name, Color colour)
        {
            Material material = FinishedMetal(name, colour);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.05f);
            return material;
        }

        private static void HouseDecor(Transform area, float side, GameObject carpet, GameObject chandelier, LevelMaterials m)
        {
            var site = area.parent.GetComponent<AreaSite>();
            if (DecorRules.PlaceOf(site.Area, DecorKind.Rug) < 0)
            {
                // The Garden, until it has a use.
                return;
            }

            HideoutShare hideout = HideoutOf(site);
            DoorDecor(area, hideout, site.Area, side, 3.25f, m);

            Transform[] rugs = DecorPlace(area, hideout, site.Area, DecorKind.Rug, carpet);
            var middle = new Vector3(side * 10.4f, 0f, 0f);
            Rug(rugs[0], middle, RugRed, RugGold, RugBlack);
            Rug(rugs[1], middle, RugBlue, RugBone, RugGold);
            Rug(rugs[2], middle, RugGreen, RugGold, RugBone);
            Rug(rugs[3], middle, RugBone, RugBlack, RugRed);

            Transform[] lamps = DecorPlace(area, hideout, site.Area, DecorKind.Lamp, chandelier);
            var hook = new Vector3(side * 10.9f, HouseHeight - 0.02f, 0f);
            CandleWheel(lamps[0], hook, m);
            Cluster(lamps[1], hook, new Color(1f, 0.76f, 0.4f), "Lantern", m);
            Cluster(lamps[2], hook, new Color(0.45f, 0.75f, 1f), "Crystal", m);
            Cluster(lamps[3], hook, new Color(0.45f, 1f, 0.55f), "Wisp", m);
        }

        private static void ArenaDecor(Transform area, LevelMaterials m)
        {
            HideoutShare hideout = HideoutOf(area.parent.GetComponent<AreaSite>());
            DoorDecor(area, hideout, Progression.Area.Training, 1f, 3.3f, m);
            Transform[] standards = DecorPlace(area, hideout, Progression.Area.Training, DecorKind.Standards);
            (Material cloth, Material trim)[] looks = { (RugRed, RugGold), (RugBlue, RugBone), (RugBone, RugBlack) };
            for (int i = 0; i < standards.Length; i++)
            {
                foreach (float z in new[] { -4.4f, 0f, 4.4f })
                {
                    float x = ArenaFar - 0.3f;
                    NoCollider(Block("Pole", standards[i], new Vector3(x + 0.04f, 0f, z - 0.05f), new Vector3(x + 0.14f, 5f, z + 0.05f), m.OldWood));
                    NoCollider(Block("Yard", standards[i], new Vector3(x - 0.03f, 4.72f, z - 0.8f), new Vector3(x + 0.05f, 4.82f, z + 0.8f), m.OldWood));
                    NoCollider(Block("Cloth", standards[i], new Vector3(x - 0.02f, 1.8f, z - 0.68f), new Vector3(x + 0.02f, 4.74f, z + 0.68f), looks[i].cloth));
                    NoCollider(Block("Trim", standards[i], new Vector3(x - 0.035f, 1.8f, z - 0.68f), new Vector3(x + 0.025f, 1.98f, z + 0.68f), looks[i].trim));
                    NoCollider(Box("Mark", standards[i], new Vector3(x - 0.035f, 3.5f, z), new Vector3(0.02f, 0.6f, 0.6f), Quaternion.Euler(45f, 0f, 0f), looks[i].trim));
                    NoCollider(Box("Mark", standards[i], new Vector3(x - 0.05f, 3.5f, z), new Vector3(0.02f, 0.32f, 0.32f), Quaternion.Euler(45f, 0f, 0f), looks[i].cloth));
                }
            }
        }

        /// <summary>A pair of something either side of the way in, clear of the sign.</summary>
        private static void DoorDecor(Transform area, HideoutShare hideout, Progression.Area kind, float side, float apart, LevelMaterials m)
        {
            Transform[] styles = DecorPlace(area, hideout, kind, DecorKind.Doorway);
            foreach (float z in new[] { -apart, apart })
            {
                var foot = new Vector3(side * 7.45f, 0f, z);
                Sentinel(styles[0], foot, side * -90f, m);
                Brazier(styles[1], foot, m);
                Glowcaps(styles[2], foot, m);
                LanternPost(styles[3], foot, side, m);
            }
        }

        private static void Sentinel(Transform within, Vector3 foot, float yaw, LevelMaterials m)
        {
            Transform stone = Group("Sentinel", within);
            stone.SetLocalPositionAndRotation(foot, Quaternion.Euler(0f, yaw, 0f));
            Block("Plinth", stone, new Vector3(-0.34f, 0f, -0.34f), new Vector3(0.34f, 0.5f, 0.34f), m.Damp);
            Shape("Mourner", stone, PaintedPlaces.Mourner(), Vector3.up * 0.06f, Quaternion.identity, 0.63f, PaintedPlaces.Materials[3]);
        }

        private static void Glowcaps(Transform within, Vector3 foot, LevelMaterials m)
        {
            Transform planter = Group("Planter", within);
            planter.localPosition = foot;
            Block("Box", planter, new Vector3(-0.36f, 0f, -0.36f), new Vector3(0.36f, 0.42f, 0.36f), m.OldWood);
            NoCollider(Block("Earth", planter, new Vector3(-0.31f, 0.4f, -0.31f), new Vector3(0.31f, 0.45f, 0.31f), m.Root));
            Mesh cap = Turned("Decor_Cap", 8, new Vector2(0.2f, 0f), new Vector2(0.22f, 0.05f), new Vector2(0.13f, 0.16f), new Vector2(0f, 0.2f));
            Mesh stalk = Turned("Decor_Stalk", 6, new Vector2(0.05f, 0f), new Vector2(0.035f, 1f), new Vector2(0f, 1f));
            Material glow = Glow("Decor_Glowcap", new Color(0.35f, 0.95f, 0.85f));
            foreach ((float x, float z, float tall, float wide) in new[] { (0.02f, 0.04f, 0.85f, 1.4f), (-0.2f, 0.14f, 0.5f, 0.95f), (0.2f, -0.12f, 0.6f, 1.05f), (-0.1f, -0.2f, 0.34f, 0.75f), (0.2f, 0.22f, 0.28f, 0.65f) })
            {
                var at = new Vector3(x, 0.43f, z);
                Shape("Stalk", planter, stalk, at, Quaternion.identity, 1f, RugBone).transform.localScale = new Vector3(wide, tall, wide);
                Shape("Cap", planter, cap, at + Vector3.up * (tall - 0.04f), Quaternion.Euler(x * 40f, 0f, z * 40f), wide, glow);
            }

            CreatePointLight("GlowcapLight", planter, new Vector3(0f, 1.5f, 0f), 4.5f, 2f).color = new Color(0.35f, 0.95f, 0.85f);
        }

        private static void LanternPost(Transform within, Vector3 foot, float side, LevelMaterials m)
        {
            Transform post = Group("LanternPost", within);
            post.localPosition = foot;
            Block("Foot", post, new Vector3(-0.2f, 0f, -0.2f), new Vector3(0.2f, 0.22f, 0.2f), m.Damp);
            Block("Post", post, new Vector3(-0.08f, 0.2f, -0.08f), new Vector3(0.08f, 2.7f, 0.08f), m.OldWood);
            NoCollider(Block("Arm", post, new Vector3(Mathf.Min(0f, side * -0.6f), 2.5f, -0.05f), new Vector3(Mathf.Max(0f, side * -0.6f), 2.6f, 0.05f), m.OldWood));
            HungLantern(post, new Vector3(side * -0.52f, 2.5f, 0f), 0.16f, Glow("Hub_Lamp", new Color(1f, 0.78f, 0.42f)), m);
            CreatePointLight("PostLight", post, new Vector3(side * -0.6f, 1.95f, 0f), 6f, 2.4f);
        }

        private static void HungLantern(Transform within, Vector3 hook, float drop, Material glow, LevelMaterials m, float scale = 1f)
        {
            NoCollider(Block("Chain", within, hook + new Vector3(-0.012f, -drop, -0.012f), hook + new Vector3(0.012f, 0f, 0.012f), m.Metal));
            Vector3 top = hook + Vector3.down * drop;
            Shape("Cap", within, Turned("Decor_LanternCap", 6, new Vector2(0.17f, 0f), new Vector2(0.14f, 0.05f), new Vector2(0.03f, 0.13f), new Vector2(0f, 0.13f)), top + Vector3.down * 0.13f * scale, Quaternion.identity, scale, m.Metal);
            Shape("Glass", within, Turned("Decor_LanternGlass", 6, new Vector2(0.09f, 0f), new Vector2(0.13f, 0.12f), new Vector2(0.12f, 0.27f), new Vector2(0f, 0.27f)), top + Vector3.down * 0.4f * scale, Quaternion.identity, scale, glow);
            Shape("Base", within, Turned("Decor_LanternBase", 6, new Vector2(0.06f, 0f), new Vector2(0.14f, 0.03f), new Vector2(0.14f, 0.07f), new Vector2(0f, 0.07f)), top + Vector3.down * 0.45f * scale, Quaternion.identity, scale, m.Metal);
        }

        /// <summary>A woven rug: a field, a border, and a row of diamonds.</summary>
        private static void Rug(Transform within, Vector3 middle, Material field, Material border, Material mark)
        {
            void Layer(float x, float z, float top, Material material) => NoCollider(Block("Weave", within, middle + new Vector3(-x, 0.005f, -z), middle + new Vector3(x, top, z), material));
            Layer(1.35f, 2f, 0.022f, border);
            Layer(1.2f, 1.85f, 0.027f, field);
            Layer(1.08f, 1.73f, 0.031f, mark);
            Layer(1.03f, 1.68f, 0.035f, field);
            for (int i = -1; i <= 1; i++)
            {
                Vector3 at = middle + new Vector3(0f, 0.036f, i * 1.05f);
                float size = i == 0 ? 0.95f : 0.62f;
                NoCollider(Box("Diamond", within, at, new Vector3(size, 0.008f, size), Quaternion.Euler(0f, 45f, 0f), border));
                NoCollider(Box("Diamond", within, at + Vector3.up * 0.005f, new Vector3(size * 0.7f, 0.008f, size * 0.7f), Quaternion.Euler(0f, 45f, 0f), field));
                NoCollider(Box("Diamond", within, at + Vector3.up * 0.01f, new Vector3(size * 0.32f, 0.008f, size * 0.32f), Quaternion.Euler(0f, 45f, 0f), mark));
            }

            for (int i = 0; i < 14; i++)
            {
                foreach (float end in new[] { -1f, 1f })
                {
                    float x = -1.25f + i * 2.5f / 13f;
                    NoCollider(Block("Fringe", within, middle + new Vector3(x - 0.03f, 0.005f, end > 0f ? 2f : -2.14f), middle + new Vector3(x + 0.03f, 0.016f, end > 0f ? 2.14f : -2f), border));
                }
            }
        }

        private static void CandleWheel(Transform within, Vector3 hook, LevelMaterials m)
        {
            NoCollider(Block("Chain", within, hook + new Vector3(-0.02f, -0.75f, -0.02f), hook + new Vector3(0.02f, 0f, 0.02f), m.Metal));
            Vector3 hub = hook + Vector3.down * 0.95f;
            Material flame = Glow("Decor_Candle", new Color(1f, 0.8f, 0.45f));
            Mesh candle = Turned("Decor_Candle", 6, new Vector2(0.04f, 0f), new Vector2(0.036f, 0.17f), new Vector2(0f, 0.17f));
            Mesh lick = Turned("Decor_CandleFlame", 5, new Vector2(0.012f, 0f), new Vector2(0.028f, 0.05f), new Vector2(0f, 0.13f));
            for (int i = 0; i < 8; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, i * 45f, 0f);
                NoCollider(Box("Rim", within, hub + turn * Vector3.forward * 0.72f, new Vector3(0.64f, 0.1f, 0.09f), turn, m.OldWood));
                if (i < 4)
                {
                    NoCollider(Box("Spoke", within, hub, new Vector3(0.07f, 0.07f, 1.4f), turn, m.Wood));
                }

                Vector3 at = hub + turn * Vector3.forward * 0.72f + Vector3.up * 0.05f;
                Shape("Candle", within, candle, at, Quaternion.identity, 1f, m.Paper);
                Shape("Flame", within, lick, at + Vector3.up * 0.18f, Quaternion.identity, 1f, flame);
            }

            CreatePointLight("WheelLight", within, hub + Vector3.down * 0.3f, 9f, 4f);
        }

        /// <summary>Five lights hung at different heights.</summary>
        private static void Cluster(Transform within, Vector3 hook, Color colour, string kind, LevelMaterials m)
        {
            Material glow = Glow($"Decor_{kind}", colour);
            foreach ((float x, float z, float drop) in new[] { (0f, 0f, 1f), (0.6f, 0.35f, 0.55f), (-0.55f, 0.5f, 0.75f), (0.4f, -0.65f, 0.8f), (-0.5f, -0.45f, 0.45f) })
            {
                Vector3 at = hook + new Vector3(x, 0f, z);
                if (kind == "Lantern")
                {
                    HungLantern(within, at, drop, glow, m, 1.1f);
                    continue;
                }

                NoCollider(Block("Chain", within, at + new Vector3(-0.012f, -drop, -0.012f), at + new Vector3(0.012f, 0f, 0.012f), m.Metal));
                if (kind == "Crystal")
                {
                    Shape("Collar", within, Turned("Decor_Collar", 6, new Vector2(0.1f, 0f), new Vector2(0.08f, 0.07f), new Vector2(0f, 0.09f)), at + Vector3.down * drop, Quaternion.identity, 1f, Gilt);
                    Shape("Crystal", within, Turned("Decor_Crystal", 6, new Vector2(0f, 0f), new Vector2(0.11f, 0.34f), new Vector2(0.07f, 0.48f), new Vector2(0f, 0.48f)), at + Vector3.down * (drop + 0.46f), Quaternion.identity, 1f, glow);
                }
                else
                {
                    Shape("Wisp", within, Turned("Decor_Wisp", 8, new Vector2(0f, 0f), new Vector2(0.09f, 0.05f), new Vector2(0.12f, 0.13f), new Vector2(0.08f, 0.22f), new Vector2(0f, 0.3f)), at + Vector3.down * (drop + 0.3f), Quaternion.identity, 1f, glow);
                    foreach (float turn in new[] { 0f, 60f, 120f })
                    {
                        NoCollider(Box("Cage", within, at + Vector3.down * (drop + 0.16f), new Vector3(0.3f, 0.015f, 0.015f), Quaternion.Euler(0f, turn, 0f), m.Metal));
                    }
                }
            }

            CreatePointLight("ClusterLight", within, hook + Vector3.down * 1.3f, 9f, 4f).color = Color.Lerp(colour, Color.white, 0.25f);
        }

        // ---------------------------------------------------------------- The plaza

        private static void PlazaDecor(Transform hub, HubController controller, HideoutShare hideout, LevelMaterials m)
        {
            Transform well = hub.Find("Well");
            var usual = new System.Collections.Generic.List<GameObject>();
            foreach (Transform part in well)
            {
                if (part.name == "Keeper")
                {
                    usual.Add(part.gameObject);
                }
            }

            Transform[] centre = DecorPlace(hub, hideout, null, DecorKind.Centrepiece, usual.ToArray());
            foreach (Transform each in centre)
            {
                Shape("Plinth", each, PaintedPlaces.FountainPlinth(), Vector3.zero, Quaternion.identity, 1f, PaintedPlaces.Materials[3]);
            }

            Everflame(centre[0]);
            Mourner(centre[1], m);
            DrownedBell(centre[2], m);

            Transform[] paving = DecorPlace(hub, hideout, null, DecorKind.Paving);
            Inlay(paving[0], 5.9f, 5.72f, Gilt);
            Inlay(paving[0], 3.4f, 3.25f, Gilt);
            for (int i = 0; i < 16; i++)
            {
                float reach = i % 2 == 0 ? 2.4f : 1.5f;
                Quaternion turn = Quaternion.Euler(0f, i * 22.5f, 0f);
                NoCollider(Box("Ray", paving[0], turn * Vector3.forward * (3.35f + reach * 0.5f) + Vector3.up * 0.03f, new Vector3(i % 2 == 0 ? 0.2f : 0.1f, 0.02f, reach), turn, Gilt));
            }

            Material moon = Glow("Decor_Moonstone", new Color(0.4f, 0.6f, 0.85f));
            foreach ((float outer, float inner) in new[] { (6f, 5.86f), (5.2f, 5.1f), (4.4f, 4.3f), (3.5f, 3.35f) })
            {
                Inlay(paving[1], outer, inner, moon);
            }

            for (int i = 0; i < 24; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, i * 15f, 0f);
                NoCollider(Box("Stone", paving[1], turn * Vector3.forward * 5.53f + Vector3.up * 0.03f, new Vector3(0.24f, 0.02f, 0.24f), turn * Quaternion.Euler(0f, 45f, 0f), moon));
            }

            Inlay(paving[2], 6f, 5.8f, RugBlack);
            Inlay(paving[2], 3.5f, 3.2f, RugBlack);
            for (int ring = 0; ring < 3; ring++)
            {
                float at = 3.9f + ring * 0.75f;
                int tiles = 20 + ring * 4;
                for (int i = 0; i < tiles; i++)
                {
                    Quaternion turn = Quaternion.Euler(0f, (i + ring * 0.5f) * 360f / tiles, 0f);
                    NoCollider(Box("Tile", paving[2], turn * Vector3.forward * at + Vector3.up * 0.028f, new Vector3(at * 4.6f / tiles, 0.02f, 0.62f), turn, (i + ring) % 2 == 0 ? RugRed : RugBone));
                }
            }

            Transform[] strings = DecorPlace(hub, hideout, null, DecorKind.Strings);
            Strings(strings[0], Glow("Hub_Lamp", new Color(1f, 0.78f, 0.42f)), m);
            Strings(strings[1], Glow("Decor_Crystal", new Color(0.45f, 0.75f, 1f)), m);
            Strings(strings[2], null, m);

            // Where it is all chosen: a table of cloth and samples.
            Transform corner = Area("Decorations", hub);
            GameObject table = Block("Table", corner, new Vector3(-0.8f, 0.82f, -0.42f), new Vector3(0.8f, 0.92f, 0.42f), m.Wood);
            foreach (float x in new[] { -0.7f, 0.7f })
            {
                Block("Leg", corner, new Vector3(x - 0.06f, 0f, -0.36f), new Vector3(x + 0.06f, 0.82f, 0.36f), m.OldWood);
            }

            Material[] rolls = { RugRed, RugBlue, RugGreen, RugGold, RugBone };
            Mesh roll = Turned("Decor_Roll", 8, new Vector2(0f, 0f), new Vector2(0.075f, 0f), new Vector2(0.075f, 0.7f), new Vector2(0f, 0.7f));
            for (int i = 0; i < rolls.Length; i++)
            {
                Shape("Roll", corner, roll, i < 3 ? new Vector3(-0.68f + i * 0.17f, 1f, -0.35f) : new Vector3(-0.59f + (i - 3) * 0.17f, 1.13f, -0.35f), Quaternion.Euler(90f, 0f, 0f), 1f, rolls[i]);
            }

            for (int i = 0; i < 4; i++)
            {
                NoCollider(Box("Sample", corner, new Vector3(0.1f + i % 2 * 0.32f, 0.93f + i * 0.004f, -0.14f + i / 2 * 0.3f), new Vector3(0.24f, 0.01f, 0.24f), Quaternion.Euler(0f, i * 13f - 15f, 0f), rolls[i]));
            }

            foreach (float x in new[] { -0.76f, 0.76f })
            {
                Block("Upright", corner, new Vector3(x - 0.05f, 0.9f, -0.42f), new Vector3(x + 0.05f, 2.2f, -0.32f), m.OldWood);
            }

            NoCollider(Block("Beam", corner, new Vector3(-0.95f, 2.15f, -0.42f), new Vector3(0.95f, 2.25f, -0.32f), m.OldWood));
            HungLantern(corner, new Vector3(0.55f, 2.15f, -0.37f), 0.12f, Glow("Hub_Lamp", new Color(1f, 0.78f, 0.42f)), m);
            NoCollider(Block("Hanging", corner, new Vector3(-0.6f, 1.35f, -0.39f), new Vector3(0.1f, 2.15f, -0.36f), RugRed));
            NoCollider(Block("HangingTrim", corner, new Vector3(-0.6f, 1.35f, -0.395f), new Vector3(0.1f, 1.43f, -0.35f), RugGold));
            CreatePointLight("TableLight", corner, new Vector3(0.4f, 1.9f, 0.5f), 3.5f, 1.6f);
            Assign(table.AddComponent<DecorTable>(), "hub", controller);
            Settle(corner, new Vector3(0f, 0f, -0.4f), Vector3.back, 240f, 9.6f);
        }

        /// <summary>A flat ring let into the paving.</summary>
        private static void Inlay(Transform within, float outer, float inner, Material material) =>
            Shape("Ring", within, Turned($"Decor_Ring_{Mathf.RoundToInt(outer * 100f)}_{Mathf.RoundToInt(inner * 100f)}", 32, new Vector2(outer, 0f), new Vector2(outer, 0.03f), new Vector2(inner, 0.03f)), Vector3.zero, Quaternion.identity, 1f, material);

        private static void Everflame(Transform within)
        {
            foreach ((Vector3 at, float size) in new[] { (new Vector3(0f, 2.05f, 0f), 2.1f), (new Vector3(0.24f, 2.05f, 0.12f), 1.25f), (new Vector3(-0.2f, 2.05f, -0.16f), 1.45f), (new Vector3(-0.1f, 2.05f, 0.25f), 0.95f) })
            {
                PaintedPlaces.Fire(within, at, size);
            }

            CreatePointLight("Everflame", within, new Vector3(0f, 3.6f, 0f), 16f, 7f).color = new Color(1f, 0.6f, 0.25f);
        }

        private static void Mourner(Transform within, LevelMaterials m)
        {
            Transform figure = Group("Mourner", within);
            figure.localPosition = Vector3.up * 2.08f;
            Shape("Figure", figure, PaintedPlaces.Mourner(), Vector3.up * -0.7f, Quaternion.Euler(0f, 180f, 0f), 1f, PaintedPlaces.Materials[3]);
            foreach (float side in new[] { -1f, 1f })
            {
                for (int i = 0; i < 5; i++)
                {
                    NoCollider(Box("Feather", figure, new Vector3(side * (0.36f + i * 0.17f), 1.5f - i * 0.1f + (i < 2 ? i * 0.16f : 0.2f), 0.26f), new Vector3(0.2f, 1.25f - i * 0.12f, 0.06f), Quaternion.Euler(0f, side * 14f, side * (16f + i * 11f)), RugBone));
                }
            }

            Shape("Tear", figure, Turned("Plaza_Crystal", 6, new Vector2(0f, 0f), new Vector2(0.26f, 0.45f), new Vector2(0f, 1.25f)), new Vector3(0f, 1.36f, -0.55f), Quaternion.identity, 0.34f, Glow("Plaza_Crystal", new Color(0.55f, 0.82f, 1f)));
            CreatePointLight("MournerLight", within, new Vector3(0f, 3.9f, -1.5f), 15f, 6f).color = new Color(0.6f, 0.8f, 1f);
        }

        private static void DrownedBell(Transform within, LevelMaterials m)
        {
            foreach (float x in new[] { -1.02f, 1.02f })
            {
                NoCollider(Block("Post", within, new Vector3(x - 0.1f, 1f, -0.1f), new Vector3(x + 0.1f, 5f, 0.1f), m.OldWood));
                NoCollider(Box("Brace", within, new Vector3(x * 0.72f, 4.62f, 0f), new Vector3(0.1f, 0.9f, 0.1f), Quaternion.Euler(0f, 0f, Mathf.Sign(x) * -45f), m.OldWood));
            }

            NoCollider(Block("Yoke", within, new Vector3(-1.3f, 4.9f, -0.13f), new Vector3(1.3f, 5.12f, 0.13f), m.OldWood));
            Material bronze = FinishedMetal("Decor_Bronze", new Color(0.24f, 0.36f, 0.3f));
            Shape("Bell", within, Turned("Decor_Bell", 12, new Vector2(0.74f, 0f), new Vector2(0.7f, 0.12f), new Vector2(0.5f, 0.45f), new Vector2(0.42f, 0.95f), new Vector2(0.3f, 1.2f), new Vector2(0f, 1.28f)), new Vector3(0f, 3.5f, 0f), Quaternion.Euler(0f, 0f, 5f), 1f, bronze);
            Shape("Band", within, Turned("Decor_BellBand", 12, new Vector2(0.56f, 0f), new Vector2(0.56f, 0.07f), new Vector2(0.4f, 0.07f)), new Vector3(0.02f, 3.88f, 0f), Quaternion.Euler(0f, 0f, 5f), 1f, Gilt);
            NoCollider(Block("Clapper", within, new Vector3(-0.09f, 3.26f, -0.09f), new Vector3(0.09f, 3.6f, 0.09f), m.Metal));
            CreatePointLight("BellLight", within, new Vector3(0f, 2.7f, 0f), 15f, 6f).color = new Color(0.35f, 0.9f, 0.8f);
        }

        /// <summary>Lines from the well's middle out to poles round the middle of the cave, hung with lanterns or flags.</summary>
        private static void Strings(Transform within, Material glow, LevelMaterials m)
        {
            Mesh lamp = Turned("Decor_StringLamp", 6, new Vector2(0.05f, 0f), new Vector2(0.11f, 0.08f), new Vector2(0.1f, 0.2f), new Vector2(0f, 0.27f));
            Mesh flag = Turned("Decor_Flag", 3, new Vector2(0f, 0f), new Vector2(0.17f, 0.42f), new Vector2(0f, 0.42f));
            Material[] cloths = { RugRed, RugGold, RugBlue, RugBone };
            for (int i = 0; i < 8; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, i * 45f + 22.5f, 0f);
                Vector3 from = turn * Vector3.forward * 1.5f + Vector3.up * 5.6f, to = turn * Vector3.forward * 10.3f + Vector3.up * 5f;
                NoCollider(Box("Pole", within, new Vector3(to.x, 2.55f, to.z), new Vector3(0.13f, 5.1f, 0.13f), turn, m.OldWood));
                Vector3 Along(float t) => Vector3.Lerp(from, to, t) + Vector3.down * (4f * t * (1f - t) * 1.2f);
                const int parts = 7;
                for (int p = 0; p < parts; p++)
                {
                    Vector3 a = Along(p / (float)parts), b = Along((p + 1f) / parts);
                    NoCollider(Box("Line", within, (a + b) * 0.5f, new Vector3(0.025f, 0.025f, Vector3.Distance(a, b)), Quaternion.LookRotation(b - a), m.OldWood));
                    if (p > 0)
                    {
                        Shape(glow != null ? "Lamp" : "Flag", within, glow != null ? lamp : flag, a + Vector3.down * (glow != null ? 0.27f : 0.42f), glow != null ? Quaternion.identity : turn, 1f, glow != null ? glow : cloths[(p + i) % cloths.Length]);
                    }
                }

                if (glow != null && i % 2 == 0)
                {
                    CreatePointLight("StringLight", within, Along(0.55f) + Vector3.down * 0.5f, 8f, 2.6f).color = glow.GetColor("_BaseColor");
                }
            }

            // The mast they all hang from.
            foreach (float turn in new[] { 0f, 45f, 90f, 135f })
            {
                NoCollider(Box("Hoop", within, Vector3.up * 5.6f, new Vector3(0.06f, 0.06f, 3f), Quaternion.Euler(0f, turn + 22.5f, 0f), m.Metal));
            }
        }
    }
}

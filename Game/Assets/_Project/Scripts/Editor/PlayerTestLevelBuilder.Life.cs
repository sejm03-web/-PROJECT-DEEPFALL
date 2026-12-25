using System.Collections.Generic;
using System.Linq;
using Deepfall.Hub;
using Deepfall.Items;
using Deepfall.Net;
using Deepfall.World;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>What lives in the cave (0.18.6 and 0.18.7): the gate and the Gambler behind it, the survivors, the stages of its recovery, and its small creatures.</summary>
    public static partial class PlayerTestLevelBuilder
    {
        private const float DenFront = 16f, DenBack = 20.9f, DenHalf = 1.15f;

        private static void CreateGateKey() =>
            QuestItem("Old Iron Key", "Heavy, and older than the lock on any door down here. It must open something.", 1, 2, new Color(0.3f, 0.3f, 0.32f));

        /// <summary>A low way in under the western ledge, the iron gate across it, and the Gambler's den.</summary>
        private static void BuildGate(Transform hub, HubController controller, HideoutShare hideout, LevelMaterials m)
        {
            Transform passage = Facing("Passage", hub, TunnelBearing);
            passage.gameObject.AddComponent<Dressing>();
            const float tall = LedgeHeight - 0.5f;
            Material paint = PaintedPlaces.Materials[3];
            Shape("GateFrame", passage, CaveMesh("GateFrame", 141, s =>
            {
                foreach (float x in new[] { -1f, 1f })
                {
                    for (int i = 0; i < 5; i++)
                    {
                        s.Another();
                        s.Block(PlaceSurface.Stone, new Vector3(x * (DenHalf + 0.12f), tall * (i + 0.5f) / 5f, DenFront), new Vector3(i % 2 == 0 ? 0.5f : 0.38f, tall / 5f - 0.01f, 0.6f), 0.04f, 0.015f);
                    }
                }

                s.Block(PlaceSurface.Stone, new Vector3(0f, tall - 0.1f, DenFront), new Vector3(DenHalf * 2f + 0.5f, 0.32f, 0.62f), 0.05f, 0.02f);
            }), Vector3.zero, Quaternion.identity, 1f, paint);
            Transform bars = Group("Bars", passage);
            Shape("Grate", bars, PaintedPlaces.Portcullis(DenHalf * 2f - 0.1f, tall - 0.15f, 0.12f), new Vector3(0f, tall * 0.5f, DenFront), Quaternion.identity, 1f, paint).transform.localScale = new Vector3(DenHalf * 2f - 0.1f, tall - 0.15f, 0.12f);
            Shape("Lock", bars, CaveMesh("GateLock", 142, s =>
            {
                s.Block(PlaceSurface.Iron, Vector3.zero, new Vector3(0.3f, 0.36f, 0.12f), 0.03f, 0.01f);
                s.Block(PlaceSurface.Brass, new Vector3(0f, 0f, -0.065f), new Vector3(0.13f, 0.18f, 0.02f), 0.01f);
                s.Block(PlaceSurface.Soot, new Vector3(0f, -0.01f, -0.078f), new Vector3(0.025f, 0.07f, 0.01f), 0.002f);
            }), new Vector3(0f, 1.15f, DenFront - 0.12f), Quaternion.identity, 1f, paint);
            GameObject shut = Unseen(Block("Gate", passage, new Vector3(-DenHalf - 0.3f, 0f, DenFront - 0.12f), new Vector3(DenHalf + 0.3f, tall, DenFront + 0.12f), m.Wall));

            // The den: carpets, cushions, candles, and things people once wagered.
            Transform den = Group("Den", passage);
            den.gameObject.AddComponent<Dressing>();
            Shape("Hangings", den, CaveMesh("DenHangings", 143, s =>
            {
                Vector3[][] Fall(Vector3 from, Vector3 across, Vector3 out_, float high, int folds)
                {
                    var rows = new Vector3[5][];
                    for (int r = 0; r < rows.Length; r++)
                    {
                        rows[r] = new Vector3[folds + 1];
                        for (int c = 0; c <= folds; c++)
                        {
                            rows[r][c] = from + across * c / folds + Vector3.down * high * r / 4f + out_ * (c % 2) * (0.05f + r * 0.02f);
                        }
                    }

                    return rows;
                }

                s.Cloth(PlaceSurface.Banner, Vector3.back, Fall(new Vector3(-1.75f, 2.6f, DenBack - 0.2f), Vector3.right * 3.5f, Vector3.back, 2.55f, 20), 0.015f);
                s.Cloth(PlaceSurface.Wine, Vector3.right, Fall(new Vector3(-1.2f, 2.6f, 16.5f), new Vector3(-0.08f, 0f, 4.2f), Vector3.right * 0.7f, 2.5f, 26), 0.015f);
                s.Cloth(PlaceSurface.Wine, Vector3.left, Fall(new Vector3(1.2f, 2.6f, 16.5f), new Vector3(0.08f, 0f, 4.2f), Vector3.left * 0.7f, 2.5f, 26), 0.015f);
                for (int i = 0; i < 3; i++)
                {
                    s.Beam(PlaceSurface.DarkTimber, new Vector3(-1.8f, 2.62f, 17.3f + i * 1.6f), new Vector3(1.8f, 2.62f, 17.3f + i * 1.6f), 0.14f, 0.12f);
                }
            }), Vector3.zero, Quaternion.identity, 1f, paint);
            foreach (float side in new[] { -1f, 1f })
            {
                Unseen(Block("Side", den, new Vector3(side < 0f ? -1.9f : 1.3f, 0f, 16.4f), new Vector3(side < 0f ? -1.3f : 1.9f, 2.7f, DenBack), m.Wall));
            }

            Unseen(Block("Back", den, new Vector3(-1.9f, 0f, DenBack - 0.1f), new Vector3(1.9f, 2.7f, DenBack + 0.3f), m.Wall));
            GameObject table = Block("GamblerTable", den, new Vector3(-0.95f, 0f, 18.6f), new Vector3(0.95f, 0.88f, 19.2f), m.Wood);
            DressCounter(table);
            var odds = table.AddComponent<GamblerTable>();
            Assign(odds, "hub", controller);
            Npc(den, "The Gambler", "Three sealed crates after each run", odds, new Vector3(0f, 0f, 19.75f), 180f, m.Rag, null, m);
            foreach ((float x, int seed) in new[] { (-0.62f, 0), (0f, 1), (0.62f, 2) })
            {
                Shape("SealedCrate", den, CaveMesh("SealedCrate", 144, s =>
                {
                    s.Block(PlaceSurface.Timber, new Vector3(0f, 0.13f, 0f), new Vector3(0.36f, 0.26f, 0.28f), 0.012f, 0.008f);
                    foreach (float e in new[] { -0.13f, 0.13f })
                    {
                        s.Block(PlaceSurface.Iron, new Vector3(e, 0.13f, 0f), new Vector3(0.035f, 0.275f, 0.295f), 0.004f);
                    }

                    s.Turned(PlaceSurface.Banner, 9, new Vector3(0f, 0.17f, -0.142f), Quaternion.Euler(-90f, 0f, 0f), (0f, 0f), (0.055f, 0.004f), (0.045f, 0.018f), (0f, 0.02f));
                }), new Vector3(x, 0.88f, 18.82f), Quaternion.Euler(0f, seed * 11 - 11f, 0f), 1f, paint);
            }

            Prop(den, "Furniture/Carpet_Red", new Vector3(0f, 0.015f, 17.6f), 0f, 0.55f);
            Prop(den, "Lamps/Candlestick_Small", new Vector3(-0.85f, 0.88f, 19.08f), 0f, lit: true);
            Prop(den, "Clutter/Skull", new Vector3(1f, 0f, 17.3f), 200f);
            Prop(den, "Lamps/Candlestick_Triple", new Vector3(1f, 0f, 20.3f), 180f, lit: true);
            CreatePointLight("DenLight", den, new Vector3(0f, 2.1f, 18.2f), 5.5f, 2.6f).color = new Color(1f, 0.55f, 0.3f);
            den.gameObject.SetActive(false);
            CreatePointLight("Glimmer", passage, new Vector3(0f, 1.2f, 18.4f), 4.5f, 1.1f).color = new Color(1f, 0.45f, 0.2f);

            var gate = shut.AddComponent<IronGate>();
            Assign(gate, "hub", controller);
            Assign(gate, "hideout", hideout);
            Assign(gate, "bars", bars);
            Assign(gate, "barrier", shut.GetComponent<Collider>());
            Assign(gate, "beyond", den.gameObject);
            // Down into the floor: there is a ledge above.
            var fields = new UnityEditor.SerializedObject(gate);
            fields.FindProperty("rise").floatValue = -tall;
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Someone who lives here now. Put away until there is room for them.</summary>
        private static GameObject Resident(Transform within, HubController controller, string who, string about, Vector3 at, float yaw, LevelMaterials m, float sitsAt = 0f)
        {
            Transform home = Group("Resident_" + who, within);
            var words = Group("Words", home).gameObject.AddComponent<Survivor>();
            var fields = new UnityEditor.SerializedObject(words);
            fields.FindProperty("hub").objectReferenceValue = controller;
            fields.FindProperty("who").stringValue = who;
            fields.ApplyModifiedPropertiesWithoutUndo();
            Npc(home, who, about, words, at, yaw, m.Cloth, null, m);
            if (sitsAt > 0f)
            {
                home.GetComponentInChildren<HubPerson>().transform.localPosition = Vector3.down * (0.8f - sitsAt);
            }

            return home.gameObject;
        }

        /// <summary>The survivors by the hearth, set before it is put in its place.</summary>
        private static void ByTheFire(Transform fire, HubController controller, LevelMaterials m)
        {
            Resident(fire, controller, "Tam", "Carter, once", new Vector3(5.85f, 0f, -5.9f), 48f, m, 0.43f);
            Resident(fire, controller, "Garrick", "Mason, retired", new Vector3(5.85f, 0f, -1.7f), 132f, m, 0.43f);
            Resident(fire, controller, "Bettany", "Keeps the fire", new Vector3(6.05f, 0f, -3.15f), 102f, m);
        }

        private static Mesh Banner() => CaveMesh("LongBanner", 151, s =>
        {
            const int across = 8, down = 9;
            var rows = new Vector3[down + 1][];
            for (int r = 0; r <= down; r++)
            {
                rows[r] = new Vector3[across + 1];
                for (int c = 0; c <= across; c++)
                {
                    float x = c / (float)across - 0.5f, tail = r == down ? -Mathf.Abs(x) * 1.1f + 0.35f : 0f;
                    rows[r][c] = new Vector3(x * 1.3f, -r * 0.42f - tail, Mathf.Sin(c * 1.35f + r * 0.25f) * (0.02f + r * 0.007f));
                }
            }

            s.Cloth(PlaceSurface.Banner, Vector3.back, rows, 0.014f);
            // The mark on every banner here, over three steps going down.
            s.Block(PlaceSurface.Gold, new Vector3(0f, -1.45f, -0.07f), new Vector3(0.42f, 0.42f, 0.012f), 0.002f, 0f, Quaternion.Euler(0f, 0f, 45f));
            s.Block(PlaceSurface.Banner, new Vector3(0f, -1.45f, -0.078f), new Vector3(0.24f, 0.24f, 0.012f), 0.002f, 0f, Quaternion.Euler(0f, 0f, 45f));
            for (int i = 0; i < 3; i++)
            {
                s.Block(PlaceSurface.Gold, new Vector3(0f, -2.1f - i * 0.13f, -0.08f), new Vector3(0.62f - i * 0.18f, 0.05f, 0.012f), 0.002f);
            }

            s.Beam(PlaceSurface.DarkTimber, new Vector3(-0.8f, 0.02f, 0f), new Vector3(0.8f, 0.02f, 0f), 0.07f, 0.07f);
        });

        private static void BuildLife(Transform hub, HubController controller, HideoutShare hideout, LevelMaterials m)
        {
            Material paint = PaintedPlaces.Materials[3];
            Transform life = Group("Life", hub);
            life.gameObject.AddComponent<Dressing>();
            Resident(life, controller, "Iva", "Will not have dust", Polar(199f, 7.6f), 60f, m);
            Resident(life, controller, "Nell", "Waiting for a bargain", Polar(243.5f, 13.4f), 215f, m);
            Resident(life, controller, "Corin", "Looks after the stores", Polar(228f, 11.6f), 228f, m);
            Resident(life, controller, "Osric", "Watches the dark", Polar(7f, 12.05f), 4f, m);
            Resident(life, controller, "Wen", "Fond of the garden", Polar(81f, 16f, GardenHeight), 262f, m);

            // Stage by stage: lanterns and stores, then banners and candles.
            Transform lived = Group("Stage_LivedIn", hub), grand = Group("Stage_Grand", hub);
            lived.gameObject.AddComponent<Dressing>();
            grand.gameObject.AddComponent<Dressing>();
            var moths = new List<Transform>();
            Material pale = Glow("Cavern_Moth", new Color(0.62f, 0.52f, 0.36f));
            Mesh wing = CaveMesh("MothWing", 152, s =>
            {
                foreach (float x in new[] { -1f, 1f })
                {
                    s.Face(PlaceSurface.Linen, Vector3.up, Vector3.forward, Vector3.zero, new Vector3(x * 0.028f, 0.008f, 0.02f), new Vector3(x * 0.024f, 0.008f, -0.016f));
                    s.Face(PlaceSurface.Linen, Vector3.down, Vector3.forward, Vector3.zero, new Vector3(x * 0.028f, 0.008f, 0.02f), new Vector3(x * 0.024f, 0.008f, -0.016f));
                }
            });
            foreach ((float bearing, float distance) in new[] { (175f, 12.7f), (203.5f, 12.7f), (236f, 12.9f), (263.5f, 12.9f) })
            {
                Transform post = Group("Post", lived);
                post.SetLocalPositionAndRotation(Polar(bearing, distance), Quaternion.Euler(0f, bearing + 90f, 0f));
                LanternPost(post, Vector3.zero, 1f, m);
                for (int i = 0; i < 2; i++)
                {
                    moths.Add(Shape("Moth", post, wing, new Vector3(-0.52f, 2.1f + i * 0.25f, 0f), Quaternion.identity, 1f, pale).transform);
                }
            }

            Stand("Stores", lived, Crates(4), Polar(226.5f, 13.6f), 226.5f);
            Stand("Stores", lived, Crates(5), Polar(231f, 13.9f), 205f);
            Prop(lived, "Furniture/Barrel_Closed", Polar(223.6f, 13.3f), 30f, solid: true);
            var banners = new List<Transform>();
            foreach (float bearing in new[] { 172.5f, 204.7f, 236.2f, 268.5f, 128f, 8.5f + 300f })
            {
                bool high = bearing > 290f;
                float top = high ? LedgeHeight + 5.6f : 6.6f, far = Mathf.Min(RockAt(bearing, top, 0), RockAt(bearing, top - 2.4f, 0)) - 0.55f;
                Transform hung = Group("Banner", grand);
                hung.SetLocalPositionAndRotation(Polar(bearing, far, top), Quaternion.Euler(0f, bearing, 0f));
                Shape("Cloth", hung, Banner(), Vector3.zero, Quaternion.identity, 1f, paint);
                banners.Add(hung);
                Transform arms = Group("Arms", grand);
                arms.SetLocalPositionAndRotation(hung.localPosition, hung.localRotation);
                foreach (float x in new[] { -0.6f, 0.6f })
                {
                    NoCollider(Block("Arm", arms, new Vector3(x - 0.04f, 0f, -0.02f), new Vector3(x + 0.04f, 0.08f, 2.2f), m.OldWood));
                }
            }

            for (int i = 0; i < 6; i++)
            {
                Prop(grand, i % 2 == 0 ? "Lamps/Candlestick_Triple" : "Lamps/Candlestick", Polar(30f + i * 60f, 5.05f), i * 60f, lit: i % 2 == 0);
            }

            // What flies, and what sleeps.
            Transform small = Group("Creatures", hub);
            Mesh side = CaveMesh("BatWing", 153, s =>
            {
                foreach (Vector3 up in new[] { Vector3.up, Vector3.down })
                {
                    s.Face(PlaceSurface.Soot, up, Vector3.forward, new Vector3(0f, 0f, 0.07f), new Vector3(0.2f, 0.02f, 0.1f), new Vector3(0.36f, 0f, -0.04f), new Vector3(0.2f, 0f, -0.05f));
                    s.Face(PlaceSurface.Soot, up, Vector3.forward, new Vector3(0f, 0f, 0.07f), new Vector3(0.2f, 0f, -0.05f), new Vector3(0.08f, 0f, -0.07f), new Vector3(0f, 0f, -0.06f));
                }

                s.Lump(PlaceSurface.Soot, Vector3.zero, new Vector3(0.045f, 0.045f, 0.1f), 0.15f, null, 6, 4);
            });
            var bats = new List<Transform>();
            for (int i = 0; i < 8; i++)
            {
                Transform bat = Group("Bat", small);
                bat.localPosition = Vector3.up * 15f;
                Shape("Right", bat, side, Vector3.zero, Quaternion.identity, 1f, paint);
                Shape("Left", bat, side, Vector3.zero, Quaternion.identity, 1f, paint).transform.localScale = new Vector3(-1f, 1f, 1f);
                bats.Add(bat);
            }

            Transform hearth = hub.Find("Hearth");
            GameObject cat = Shape("Cat", hearth, CaveMesh("Cat", 154, s =>
            {
                // Curled up, nose under tail.
                for (int i = 0; i < 9; i++)
                {
                    float a = i / 8f * 235f * Mathf.Deg2Rad, r = 0.13f;
                    s.Another();
                    s.Lump(i % 3 == 1 ? PlaceSurface.Leather : PlaceSurface.Clay, new Vector3(Mathf.Cos(a) * r, 0.075f + Mathf.Sin(i / 8f * Mathf.PI) * 0.018f, Mathf.Sin(a) * r), new Vector3(0.095f, 0.085f, 0.095f) * (0.82f + Mathf.Sin(i / 8f * Mathf.PI) * 0.3f), 0.1f, null, 8, 5);
                }

                var head = new Vector3(0.15f, 0.085f, -0.075f);
                s.Lump(PlaceSurface.Clay, head, new Vector3(0.062f, 0.055f, 0.068f), 0.06f, null, 8, 6);
                s.Lump(PlaceSurface.Pale, head + new Vector3(-0.015f, -0.018f, -0.055f), new Vector3(0.028f, 0.02f, 0.024f), 0.05f, null, 6, 4);
                foreach (float x in new[] { -0.032f, 0.036f })
                {
                    s.Turned(PlaceSurface.Clay, 4, head + new Vector3(x, 0.036f, 0.005f), (0.022f, 0f), (0.014f, 0.022f), (0f, 0.048f));
                }

                s.Tube(PlaceSurface.Clay, 6, (new Vector3(-0.09f, 0.05f, -0.1f), 0.03f), (new Vector3(-0.02f, 0.04f, -0.2f), 0.027f), (new Vector3(0.1f, 0.04f, -0.2f), 0.024f), (new Vector3(0.19f, 0.045f, -0.13f), 0.017f));
            }), new Vector3(6.85f, 0f, -4.5f), Quaternion.identity, 1f, paint);
            cat.transform.localRotation = Quaternion.Euler(0f, 70f, 0f);

            // Dust turning in the daylight.
            Material mote = Glow("Cavern_Mote", new Color(0.24f, 0.32f, 0.38f));
            for (int k = 0; k < 2; k++)
            {
                Shape("Motes", small, CaveMesh("Motes_" + k, 155 + k, s =>
                {
                    for (int i = 0; i < 110; i++)
                    {
                        Vector3 at = Polar(s.Between(0f, 360f), Mathf.Sqrt(s.Between(0.02f, 1f)) * 3.6f, s.Between(1.2f, 13f));
                        Quaternion turn = Quaternion.Euler(s.Between(0f, 360f), s.Between(0f, 360f), 0f);
                        float e = s.Between(0.006f, 0.014f);
                        Vector3 u = turn * Vector3.right * e, v = turn * Vector3.up * e, n = turn * Vector3.forward;
                        s.Face(PlaceSurface.Linen, n, v, at - u, at + v, at + u, at - v);
                        s.Face(PlaceSurface.Linen, -n, v, at - u, at + v, at + u, at - v);
                    }
                }), Vector3.zero, Quaternion.identity, 1f, mote).AddComponent<Drifts>().Configure(k == 0 ? 2.2f : -1.5f, 0.35f);
            }

            var creatures = small.gameObject.AddComponent<CaveCreatures>();
            Assign(creatures, "bats", bats.ToArray<Object>());
            Assign(creatures, "moths", moths.ToArray<Object>());
            Assign(creatures, "banners", banners.ToArray<Object>());
            Assign(creatures, "cat", cat.transform);

            Transform fountain = Group("FountainWater", small), chasm = Group("ChasmWater", small);
            fountain.localPosition = Vector3.up * 1.2f;
            chasm.localPosition = new Vector3(0f, 1f, 24f);
            Assign(small.gameObject.AddComponent<CaveAir>(), "falls", new Object[] { fountain, chasm });

            var stage = hub.gameObject.AddComponent<CaveStage>();
            Assign(stage, "hideout", hideout);
            Assign(stage, "stages", new Object[] { lived.gameObject, grand.gameObject });
            Assign(stage, "survivors", new[] { "Tam", "Iva", "Garrick", "Nell", "Corin", "Bettany", "Osric", "Wen" }
                .Select(who => (Object)hub.GetComponentsInChildren<Transform>(true).First(t => t.name == "Resident_" + who).gameObject).ToArray());
            Assign(stage, "lights", hub.Find("CavernLight").GetComponentsInChildren<Light>().Where(l => l.name == "Cold" || l.name == "Bounce" || l.name == "RoofGlow").ToArray<Object>());
            stage.Show(2, 0f);
        }

        /// <summary>The mirror and the cape stand (0.18.3): one place for how you look.</summary>
        private static void BuildMirror(Transform hub, HubController controller, LevelMaterials m)
        {
            Transform dressing = Area("Looks", hub);
            CapeStand stand = BuildCapeStand(dressing, m);
            GameObject glass = Block("Mirror", dressing, new Vector3(1.35f, 0f, -6f), new Vector3(2.35f, 2.35f, -5.8f), m.Wood);
            DressingFor(dressing).Hide(glass.GetComponent<Renderer>());
            Shape("Frame", dressing, CaveMesh("Mirror", 161, s =>
            {
                foreach (float x in new[] { -1f, 1f })
                {
                    s.Block(PlaceSurface.DarkTimber, new Vector3(x * 0.47f, 1.2f, 0f), new Vector3(0.12f, 2.1f, 0.13f), 0.025f, 0.006f);
                    s.Turned(PlaceSurface.Brass, 7, new Vector3(x * 0.47f, 2.25f, 0f), (0.05f, 0f), (0.08f, 0.05f), (0.03f, 0.13f), (0f, 0.2f));
                    s.Block(PlaceSurface.DarkTimber, new Vector3(x * 0.47f, 0.06f, 0f), new Vector3(0.16f, 0.12f, 0.62f), 0.03f, 0.006f);
                    s.Block(PlaceSurface.Brass, new Vector3(x * 0.405f, 1.25f, 0.045f), new Vector3(0.025f, 1.9f, 0.03f), 0.004f);
                }

                s.Block(PlaceSurface.DarkTimber, new Vector3(0f, 2.22f, 0f), new Vector3(0.96f, 0.16f, 0.13f), 0.03f, 0.006f);
                s.Block(PlaceSurface.DarkTimber, new Vector3(0f, 0.3f, 0f), new Vector3(0.96f, 0.14f, 0.12f), 0.025f, 0.006f);
                s.Block(PlaceSurface.Brass, new Vector3(0f, 2.22f, 0.07f), new Vector3(0.3f, 0.07f, 0.02f), 0.01f);
                s.Block(PlaceSurface.Timber, new Vector3(0f, 1.25f, -0.03f), new Vector3(0.86f, 1.85f, 0.04f), 0.004f);
            }), new Vector3(1.85f, 0f, -5.88f), Quaternion.identity, 1f, PaintedPlaces.Materials[3]);
            NoCollider(Block("Glass", dressing, new Vector3(1.44f, 0.37f, -5.87f), new Vector3(2.26f, 2.14f, -5.855f), Silvered()));
            glass.AddComponent<RecordsBoard>().Configure(controller, stand, true);
            CreatePointLight("MirrorLight", dressing, new Vector3(1.8f, 2.5f, -4.9f), 3.4f, 1.3f).color = new Color(1f, 0.85f, 0.6f);
            ArmourStand(dressing, new Vector3(3.1f, 0f, -5.75f), m.Metal, true, m);
            Settle(dressing, new Vector3(1.4f, 0f, -5.9f), Vector3.back, 289f, 9f);
        }

        private static Material Silvered()
        {
            Material glass = Glow("Mirror_Glass", new Color(0.11f, 0.14f, 0.16f));
            glass.shader = Shader.Find("Universal Render Pipeline/Lit");
            glass.SetColor("_BaseColor", new Color(0.42f, 0.48f, 0.52f));
            glass.SetFloat("_Metallic", 0.9f);
            glass.SetFloat("_Smoothness", 0.93f);
            return glass;
        }
    }
}

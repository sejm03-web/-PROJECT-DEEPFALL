using Deepfall.Hub;
using Deepfall.Net;
using Deepfall.Progression;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>The Trophy Hall (0.11.6): nine mounts and a rack for three weapons. Each trophy is built with the wall behind it and +z into the room.</summary>
    public static partial class PlayerTestLevelBuilder
    {
        private static void BuildTrophyHall(Transform plaza, HubController controller, HideoutShare hideout, float bearing, LevelMaterials m)
        {
            Transform area = OpenArea(plaza, "TrophyHall", Progression.Area.TrophyHall, 1f, controller, hideout, m);
            House(area, 1f, m.Rag, m);

            const float wall = 3.84f, high = 2.45f;
            PutTrophy(area, controller, hideout, Trophy.Abbot, new Vector3(BayFar - 1.1f, 0f, 0f), -90f, m, AbbotTrophy, standing: true);
            PutTrophy(area, controller, hideout, Trophy.Warden, new Vector3(BayFar - 0.18f, high, -2.4f), -90f, m, WardenTrophy);
            PutTrophy(area, controller, hideout, Trophy.Knight, new Vector3(BayFar - 0.18f, high, 2.4f), -90f, m, KnightTrophy);
            PutTrophy(area, controller, hideout, Trophy.Mimic, new Vector3(13.1f, 1.9f, wall), 180f, m, MimicTrophy);
            PutTrophy(area, controller, hideout, Trophy.Wraith, new Vector3(11.4f, 1.9f, wall), 180f, m, WraithTrophy);
            PutTrophy(area, controller, hideout, Trophy.Hound, new Vector3(9.7f, 1.9f, wall), 180f, m, HoundTrophy);
            PutTrophy(area, controller, hideout, Trophy.Endless, new Vector3(13.1f, high, -wall), 0f, m, EndlessTrophy);
            PutTrophy(area, controller, hideout, Trophy.Wealth, new Vector3(11.4f, high, -wall), 0f, m, WealthTrophy);
            PutTrophy(area, controller, hideout, Trophy.Fellowship, new Vector3(9.7f, high, -wall), 0f, m, FellowshipTrophy);

            // The rack stands below the feats.
            Transform rack = Group("WeaponRack", area);
            rack.SetLocalPositionAndRotation(new Vector3(11.4f, 0f, -wall), Quaternion.identity);
            GameObject back = Block("Back", rack, new Vector3(-1.5f, 0.15f, 0f), new Vector3(1.5f, 1.62f, 0.1f), m.OldWood);
            foreach (float x in new[] { -1.5f, 1.5f })
            {
                Block("Post", rack, new Vector3(x - 0.07f, 0f, -0.02f), new Vector3(x + 0.07f, 1.7f, 0.16f), m.Wood);
            }

            var places = new Object[TrophyRules.RackPlaces];
            for (int i = 0; i < places.Length; i++)
            {
                float y = 1.36f - i * 0.45f;
                foreach (float x in new[] { -0.42f, 0.42f })
                {
                    NoCollider(Block("Peg", rack, new Vector3(x - 0.03f, y - 0.1f, 0.1f), new Vector3(x + 0.03f, y - 0.04f, 0.26f), m.Metal));
                }

                Transform place = Group($"Place_{i + 1}", rack);
                place.localPosition = new Vector3(0f, y, 0.18f);
                places[i] = place;
            }

            var show = back.AddComponent<WeaponRack>();
            Assign(show, "hub", controller);
            Assign(show, "hideout", hideout);
            Assign(show, "places", places);
            CreatePointLight("RackLight", area, new Vector3(11.4f, 2.4f, -1.6f), 5f, 2.2f);
            CreatePointLight("TrophyLight", area, new Vector3(11.4f, 2.6f, 1.6f), 5f, 2.2f);
            SettleArea(area.parent, 1f, bearing);
        }

        private static void PutTrophy(Transform area, HubController controller, HideoutShare hideout, Trophy trophy, Vector3 at, float yaw, LevelMaterials m, System.Action<Transform, LevelMaterials> build, bool standing = false)
        {
            Transform mount = Group($"Trophy_{trophy}", area);
            mount.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            GameObject plate;
            if (standing)
            {
                plate = Block("Plinth", mount, new Vector3(-0.55f, 0f, -0.45f), new Vector3(0.55f, 0.55f, 0.45f), m.Damp);
                Block("Foot", mount, new Vector3(-0.68f, 0f, -0.58f), new Vector3(0.68f, 0.14f, 0.58f), m.Wall);
            }
            else
            {
                plate = Shape("Plate", mount, Turned("Trophy_Plate", 8, new Vector2(0.62f, 0f), new Vector2(0.62f, 0.06f), new Vector2(0.52f, 0.1f), new Vector2(0f, 0.1f)), Vector3.zero, Quaternion.Euler(90f, 0f, 0f), 1f, m.OldWood);
                // Reach for it anywhere between the plate and a hand's height.
                GameObject reach = Block("Reach", mount, new Vector3(-0.6f, -0.95f, 0f), new Vector3(0.6f, 0.6f, 0.12f), m.OldWood);
                reach.GetComponent<Renderer>().enabled = false;
            }

            Transform piece = Group("Piece", mount);
            build(piece, m);
            var look = mount.gameObject.AddComponent<TrophyMount>();
            Assign(look, "hub", controller);
            Assign(look, "hideout", hideout);
            Assign(look, "piece", piece.gameObject);
            Assign(look, "plate", plate.GetComponent<Renderer>());
            Assign(look, "metals", new Object[] { standing ? m.Damp : m.OldWood, FinishedMetal("Bronze", new Color(0.34f, 0.19f, 0.1f)), FinishedMetal("Silver", new Color(0.36f, 0.38f, 0.42f)), Gilt });
            var serialized = new SerializedObject(look);
            serialized.FindProperty("trophy").enumValueIndex = (int)trophy;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            look.Show(0);
        }

        private static void Bit(Transform piece, Vector3 at, Vector3 size, Material material, float x = 0f, float y = 0f, float z = 0f) =>
            NoCollider(Box("Bit", piece, at, size, Quaternion.Euler(x, y, z), material));

        /// <summary>The Abbot's crozier upright on its plinth, with his handbell at its foot.</summary>
        private static void AbbotTrophy(Transform p, LevelMaterials m)
        {
            Bit(p, new Vector3(0f, 1.45f, 0f), new Vector3(0.06f, 1.85f, 0.06f), m.OldWood);
            for (int i = 0; i < 9; i++)
            {
                float a = (200f - i * 38f) * Mathf.Deg2Rad, r = 0.24f - i * 0.016f;
                Bit(p, new Vector3(0.22f + Mathf.Cos(a) * r, 2.42f + Mathf.Sin(a) * r, 0f), new Vector3(0.06f, 0.16f, 0.06f), Gilt, 0f, 0f, 200f - i * 38f);
            }

            Shape("Bell", p, Turned("Trophy_Bell", 10, new Vector2(0.17f, 0f), new Vector2(0.13f, 0.1f), new Vector2(0.09f, 0.22f), new Vector2(0f, 0.26f)), new Vector3(0.3f, 0.56f, 0.18f), Quaternion.identity, 1f, Gilt);
            Bit(p, new Vector3(0.3f, 0.9f, 0.18f), new Vector3(0.05f, 0.2f, 0.05f), m.OldWood);
            Bit(p, new Vector3(-0.27f, 0.6f, 0.15f), new Vector3(0.34f, 0.08f, 0.26f), m.Rag, 0f, 20f, 0f);
        }

        /// <summary>A foe's own head on its mount, no wider or taller than a size.</summary>
        private static void Mounted(Transform p, string monster, Vector3 at, float size, Quaternion turn)
        {
            Mesh head = OwnTownsfolk.HeadOf(monster, "spine.005", "spine.004");
            Vector3 e = head.bounds.size;
            Shape("Head", p, head, at, turn, size / Mathf.Max(e.x, Mathf.Max(e.y, e.z)), PaintedSurfaces.Materials()[0]);
            Bit(p, new Vector3(at.x, at.y - 0.06f, 0.14f), new Vector3(0.2f, 0.24f, 0.2f), AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsFolder}/Ruin_Timber.mat"));
        }

        /// <summary>A horned head over a greatsword.</summary>
        private static void WardenTrophy(Transform p, LevelMaterials m)
        {
            Bit(p, new Vector3(0.12f, -0.42f, 0.16f), new Vector3(1.5f, 0.12f, 0.03f), m.Metal);
            Bit(p, new Vector3(-0.66f, -0.42f, 0.16f), new Vector3(0.07f, 0.4f, 0.07f), m.Rusted);
            Bit(p, new Vector3(-0.84f, -0.42f, 0.16f), new Vector3(0.32f, 0.06f, 0.06f), m.Leather);
            Mounted(p, "GraveWarden", new Vector3(0f, 0.12f, 0.3f), 1.05f, Quaternion.identity);
        }

        /// <summary>A great helm over shield and sword.</summary>
        private static void KnightTrophy(Transform p, LevelMaterials m)
        {
            Bit(p, new Vector3(0f, -0.16f, 0.13f), new Vector3(0.66f, 0.6f, 0.07f), m.TrainerBlue);
            Bit(p, new Vector3(0f, -0.46f, 0.13f), new Vector3(0.46f, 0.46f, 0.065f), m.TrainerBlue, 0f, 0f, 45f);
            Bit(p, new Vector3(0f, -0.25f, 0.17f), new Vector3(0.08f, 0.9f, 0.03f), m.Metal);
            Bit(p, new Vector3(0f, -0.12f, 0.17f), new Vector3(0.62f, 0.08f, 0.03f), m.Metal);
            Bit(p, new Vector3(0.05f, -0.2f, 0.21f), new Vector3(0.07f, 1.3f, 0.025f), m.Metal, 0f, 0f, 38f);
            Mounted(p, "BarrowKnight", new Vector3(0f, 0.3f, 0.3f), 0.62f, Quaternion.identity);
        }

        /// <summary>A chest lid that never quite stopped grinning.</summary>
        private static void MimicTrophy(Transform p, LevelMaterials m)
        {
            Mesh lid = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Models/Monsters/MimicLid.asset");
            float size = 0.95f / Mathf.Max(lid.bounds.size.x, lid.bounds.size.z);
            Quaternion open = Quaternion.Euler(-62f, 0f, 0f);
            Shape("Lid", p, lid, new Vector3(0f, 0.02f, 0.3f) - open * lid.bounds.center * size, open, size, PaintedSurfaces.Materials()[0]);
            Bit(p, new Vector3(0f, -0.02f, 0.13f), new Vector3(0.5f, 0.3f, 0.12f), m.OldWood);
        }

        /// <summary>A lantern with something cold still moving in it.</summary>
        private static void WraithTrophy(Transform p, LevelMaterials m)
        {
            Bit(p, new Vector3(0f, 0.42f, 0.2f), new Vector3(0.05f, 0.05f, 0.4f), m.Rusted);
            Bit(p, new Vector3(0f, 0.3f, 0.34f), new Vector3(0.03f, 0.2f, 0.03f), m.Rusted);
            Bit(p, new Vector3(0f, 0.18f, 0.34f), new Vector3(0.34f, 0.05f, 0.34f), m.Rusted);
            Bit(p, new Vector3(0f, -0.28f, 0.34f), new Vector3(0.34f, 0.06f, 0.34f), m.Rusted);
            foreach (float x in new[] { -0.14f, 0.14f })
            {
                foreach (float z in new[] { 0.2f, 0.48f })
                {
                    Bit(p, new Vector3(x, -0.05f, z), new Vector3(0.03f, 0.44f, 0.03f), m.Rusted);
                }
            }

            Shape("Ghost", p, Turned("Trophy_Ghost", 6, new Vector2(0f, 0f), new Vector2(0.1f, 0.1f), new Vector2(0.08f, 0.22f), new Vector2(0f, 0.4f)), new Vector3(0f, -0.24f, 0.34f), Quaternion.identity, 1f, Glow("Plaza_Crystal", new Color(0.55f, 0.82f, 1f)));
            CreatePointLight("GhostLight", p, new Vector3(0f, 0f, 0.6f), 2.6f, 1.6f).color = new Color(0.45f, 0.8f, 1f);
        }

        /// <summary>A snarling head.</summary>
        private static void HoundTrophy(Transform p, LevelMaterials m)
        {
            Mounted(p, "TunnelHound", new Vector3(0f, 0.06f, 0.42f), 0.8f, Quaternion.identity);
        }

        /// <summary>A stair cut in stone, going down out of sight.</summary>
        private static void EndlessTrophy(Transform p, LevelMaterials m)
        {
            Bit(p, new Vector3(0f, 0f, 0.13f), new Vector3(0.8f, 0.8f, 0.05f), m.Rag);
            for (int i = 0; i < 6; i++)
            {
                float w = 0.62f - i * 0.085f;
                Bit(p, new Vector3(0f, 0.28f - i * 0.115f, 0.19f), new Vector3(w, 0.06f, 0.1f - i * 0.01f), i % 2 == 0 ? m.Wall : m.Damp);
            }

            Bit(p, new Vector3(0f, -0.4f, 0.2f), new Vector3(0.1f, 0.1f, 0.05f), Glow("Plaza_Crystal", new Color(0.55f, 0.82f, 1f)), 0f, 0f, 45f);
        }

        /// <summary>A dish heaped with gold.</summary>
        private static void WealthTrophy(Transform p, LevelMaterials m)
        {
            Bit(p, new Vector3(0f, -0.2f, 0.26f), new Vector3(0.8f, 0.05f, 0.34f), m.OldWood);
            Shape("Dish", p, Turned("Trophy_Dish", 10, new Vector2(0.12f, 0f), new Vector2(0.3f, 0.12f), new Vector2(0.26f, 0.12f), new Vector2(0f, 0.08f)), new Vector3(0f, -0.17f, 0.3f), Quaternion.identity, 1f, m.Metal);
            for (int i = 0; i < 14; i++)
            {
                float a = i * 137.5f * Mathf.Deg2Rad, r = 0.05f + 0.2f * ((13 - i) / 13f);
                Shape("Coin", p, Turned("Trophy_Coin", 8, new Vector2(0.075f, 0f), new Vector2(0.075f, 0.022f), new Vector2(0f, 0.022f)), new Vector3(Mathf.Cos(a) * r, -0.05f + i * 0.014f, 0.3f + Mathf.Sin(a) * r * 0.8f), Quaternion.Euler(i * 31 % 40 - 20, 0f, i * 47 % 50 - 25), 1f, Gilt);
            }
        }

        /// <summary>Four cups, raised together.</summary>
        private static void FellowshipTrophy(Transform p, LevelMaterials m)
        {
            Bit(p, new Vector3(0f, -0.2f, 0.26f), new Vector3(0.94f, 0.05f, 0.34f), m.OldWood);
            for (int i = 0; i < 4; i++)
            {
                Shape("Cup", p, Turned("Trophy_Cup", 8, new Vector2(0.09f, 0f), new Vector2(0.03f, 0.05f), new Vector2(0.03f, 0.13f), new Vector2(0.1f, 0.2f), new Vector2(0.11f, 0.33f), new Vector2(0.09f, 0.33f), new Vector2(0f, 0.22f)),
                    new Vector3(-0.33f + i * 0.22f, -0.175f, 0.26f + (i % 2) * 0.08f), Quaternion.identity, 1f, i % 2 == 0 ? Gilt : m.Metal);
            }
        }
    }
}

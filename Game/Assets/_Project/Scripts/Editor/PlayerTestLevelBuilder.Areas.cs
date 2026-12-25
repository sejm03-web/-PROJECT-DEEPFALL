using Deepfall.Dungeon;
using Deepfall.Hub;
using Deepfall.Net;
using Deepfall.Progression;
using Deepfall.World;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>Restoring the hub (0.11.2): each area's ruin, sign and keeper, and the cage they are found in.</summary>
    public static partial class PlayerTestLevelBuilder
    {
        /// <summary>
        /// An area that may lie in ruins, not yet in its place. Everything is put away by PutRuinsAway once furnished. Returns the group for the restored part; settle its parent.
        /// <paramref name="side"/> is 1 if it is built to the east of its front, -1 to the west.
        /// </summary>
        private static Transform OpenArea(Transform plaza, string name, Area area, float side, HubController controller, HideoutShare hideout, LevelMaterials m)
        {
            Transform site = Area(name, plaza);
            Hollow(site, side, area == Progression.Area.Training, m);
            Transform restored = Group("Restored", site);
            restored.gameObject.AddComponent<Dressing>();

            Transform post = Group("Sign", site);
            post.SetLocalPositionAndRotation(new Vector3(side * 6.9f, 0f, side * 3.75f), Quaternion.Euler(0f, side * -90f, 0f));
            Block("Post", post, new Vector3(-0.06f, 0f, -0.06f), new Vector3(0.06f, 1.75f, 0.06f), m.OldWood);
            GameObject board = Block("Board", post, new Vector3(-0.5f, 1.05f, 0.06f), new Vector3(0.5f, 1.65f, 0.13f), m.Wood);
            NoCollider(Block("Paper", post, new Vector3(-0.38f, 1.12f, 0.13f), new Vector3(0.38f, 1.58f, 0.14f), m.Paper));
            for (int i = 0; i < 4; i++)
            {
                NoCollider(Block("Line", post, new Vector3(-0.3f, 1.2f + i * 0.09f, 0.14f), new Vector3(i == 3 ? 0.05f : 0.28f, 1.22f + i * 0.09f, 0.145f), m.Cloth));
            }

            CreatePointLight("SignLight", post, new Vector3(0f, 2f, 0.9f), 2.6f, 0.5f);
            var sign = board.AddComponent<AreaSign>();
            Assign(sign, "hub", controller);
            SetArea(sign, area);

            var look = site.gameObject.AddComponent<AreaSite>();
            Assign(look, "hideout", hideout);
            Assign(look, "restored", restored.gameObject);
            SetArea(look, area);
            if (AreaRules.StartLevel(area) == 0)
            {
                Transform ruin = Ruin(site, side, 3 + (int)area * 7, m, area == Progression.Area.Training ? ArenaHalf : HouseHalf);
                Assign(look, "ruin", ruin.gameObject);
                Seal(site, ruin, side, site.name, area == Progression.Area.Training, m);
                if (AreaRules.Person(area) != null)
                {
                    Transform waiting = Group("Waiting", site);
                    (Material clothes, Material apron) = Clothes(area, m);
                    Npc(waiting, AreaRules.Person(area), "Waiting for their place to be restored", sign, new Vector3(side * 6.6f, 0f, side * 2.4f), side * -90f, clothes, apron, m);
                    AtRest(waiting);
                    Assign(look, "waiting", waiting.gameObject);
                    waiting.gameObject.SetActive(false);
                }

            }

            return restored;
        }

        /// <summary>Leaves the hub as a new player finds it. Furnishing something put away doesn't work, so this comes last.</summary>
        private static void AtRest(Transform someone)
        {
            var idle = someone.GetComponentInChildren<HubPerson>(true);
            idle.Configure(HubHabit.Wait, idle.GetComponentInChildren<SkinnedMeshRenderer>(true));
            PrefabUtility.RecordPrefabInstancePropertyModifications(idle);
            foreach (MeshRenderer tool in idle.GetComponentsInChildren<MeshRenderer>(true))
            {
                tool.gameObject.SetActive(false);
            }
        }

        private static void PutRuinsAway(Transform hub)
        {
            foreach (DecorSite place in hub.GetComponentsInChildren<DecorSite>(true))
            {
                place.Show(0);
            }

            foreach (AreaSite site in hub.GetComponentsInChildren<AreaSite>(true))
            {
                site.Show(AreaRules.StartLevel(site.Area), false);
            }
        }

        private static void SetArea(Object thing, Area area)
        {
            var serialized = new SerializedObject(thing);
            serialized.FindProperty("area").enumValueIndex = (int)area;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static (Material, Material) Clothes(Area area, LevelMaterials m) => area switch
        {
            Progression.Area.Training => (m.TrainerBlue, m.Metal),
            Progression.Area.Crafting => (m.Moss, m.OldWood),
            Progression.Area.Library => (m.Rag, null),
            _ => (m.Cloth, m.Leather),
        };

        /// <summary>A dark shrine against a wall: a black altar under a horned idol, with a cold flame that dies once it is used.</summary>
        private static DangerShrine BuildShrinePrefab(LevelMaterials m)
        {
            var root = new GameObject("DangerShrine");
            Transform shrine = root.transform;
            Block("Step", shrine, new Vector3(-0.85f, 0f, 0f), new Vector3(0.85f, 0.14f, 1.15f), m.Damp);
            GameObject altar = Block("Altar", shrine, new Vector3(-0.6f, 0.14f, 0.2f), new Vector3(0.6f, 0.95f, 0.85f), m.Wall);
            NoCollider(Block("Slab", shrine, new Vector3(-0.7f, 0.95f, 0.12f), new Vector3(0.7f, 1.05f, 0.93f), m.Damp));
            NoCollider(Block("Cloth", shrine, new Vector3(-0.22f, 0.3f, 0.86f), new Vector3(0.22f, 1.06f, 0.95f), m.Rag));
            Block("Back", shrine, new Vector3(-0.4f, 0.14f, 0f), new Vector3(0.4f, 2f, 0.2f), m.Wall);
            NoCollider(Box("Head", shrine, new Vector3(0f, 2.15f, 0.14f), new Vector3(0.36f, 0.46f, 0.3f), Quaternion.Euler(12f, 0f, 0f), m.Damp));
            foreach (float side in new[] { -1f, 1f })
            {
                NoCollider(Box("Horn", shrine, new Vector3(side * 0.32f, 2.4f, 0.12f), new Vector3(0.09f, 0.55f, 0.09f), Quaternion.Euler(0f, 0f, side * -48f), m.Damp));
                NoCollider(Box("HornTip", shrine, new Vector3(side * 0.5f, 2.72f, 0.12f), new Vector3(0.06f, 0.36f, 0.06f), Quaternion.Euler(0f, 0f, side * 14f), m.Damp));
                NoCollider(Box("Skull", shrine, new Vector3(side * 0.48f, 1.13f, 0.5f), new Vector3(0.16f, 0.16f, 0.19f), Quaternion.Euler(0f, side * -20f, 0f), m.Paper));
            }

            Transform flame = Group("Flame", shrine);
            for (int i = 0; i < 3; i++)
            {
                NoCollider(Box("Tongue", flame, new Vector3((i - 1) * 0.1f, 1.2f + (i == 1 ? 0.1f : 0f), 0.5f), new Vector3(0.12f, i == 1 ? 0.42f : 0.26f, 0.12f), Quaternion.Euler(0f, 45f, (i - 1) * -14f), m.Danger));
                NoCollider(Box("Eye", flame, new Vector3((i - 1) * 0.09f, i == 1 ? 1.95f : 2.2f, 0.3f), new Vector3(0.05f, 0.03f, 0.03f), Quaternion.identity, m.Danger));
            }

            CreatePointLight("Glow", flame, new Vector3(0f, 1.6f, 1f), 6f, 2.6f).color = new Color(1f, 0.22f, 0.16f);
            var use = root.AddComponent<DangerShrine>();
            Assign(use, "flame", flame.gameObject);
            GameObject prefab = SaveCarved(root, $"{Root}/Prefabs/DangerShrine.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<DangerShrine>();
        }

        /// <summary>
        /// An altar of blessings (0.17.7): a niche of pale stone with a brazier burning gold, candles and old offerings.
        /// Nothing like the horned red shrine that raises danger, so the two can't be mistaken for each other.
        /// </summary>
        private static BlessingAltar BuildAltarPrefab(LevelMaterials m)
        {
            var root = new GameObject("BlessingAltar");
            Transform altar = root.transform;
            Block("Step", altar, new Vector3(-0.95f, 0f, 0f), new Vector3(0.95f, 0.12f, 1.2f), m.Wall);
            Block("Step2", altar, new Vector3(-0.75f, 0.12f, 0f), new Vector3(0.75f, 0.24f, 0.98f), m.Wall);
            Block("Plinth", altar, new Vector3(-0.42f, 0.24f, 0.3f), new Vector3(0.42f, 0.86f, 0.78f), m.Wall);
            NoCollider(Block("Slab", altar, new Vector3(-0.52f, 0.86f, 0.22f), new Vector3(0.52f, 0.95f, 0.86f), m.Wall));
            Block("Back", altar, new Vector3(-0.5f, 0.24f, 0f), new Vector3(0.5f, 2.3f, 0.12f), m.Wall);
            foreach (float side in new[] { -1f, 1f })
            {
                Block("Pillar", altar, new Vector3(side * 0.62f - 0.11f, 0.24f, 0f), new Vector3(side * 0.62f + 0.11f, 2.15f, 0.26f), m.Wall);
                NoCollider(Block("Capital", altar, new Vector3(side * 0.62f - 0.15f, 2.15f, 0f), new Vector3(side * 0.62f + 0.15f, 2.28f, 0.31f), m.Wall));
                NoCollider(Box("Arch", altar, new Vector3(side * 0.36f, 2.5f, 0.13f), new Vector3(0.74f, 0.17f, 0.26f), Quaternion.Euler(0f, 0f, side * -32f), m.Wall));
                for (int i = 0; i < 2; i++)
                {
                    float high = i == 0 ? 0.2f : 0.13f;
                    var foot = new Vector3(side * (0.6f + i * 0.13f), 0.12f, 1.02f - i * 0.1f);
                    NoCollider(Block("Candle", altar, foot - new Vector3(0.03f, 0f, 0.03f), foot + new Vector3(0.03f, high, 0.03f), m.Paper));
                }
            }

            // A sun of old brass, hung in the niche: a disc and eight rays.
            for (int i = 0; i < 8; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, 0f, i * 45f);
                NoCollider(Box("Ray", altar, new Vector3(0f, 1.82f, 0.15f) + turn * new Vector3(0f, 0.25f, 0f), new Vector3(0.045f, i % 2 == 0 ? 0.2f : 0.12f, 0.025f), turn, m.Brass));
                NoCollider(Box("Disc", altar, new Vector3(0f, 1.82f, 0.15f), new Vector3(0.11f, 0.27f, 0.03f), turn, m.Brass));
            }

            // The bowl, and what others left.
            NoCollider(Block("Bowl", altar, new Vector3(-0.2f, 0.95f, 0.36f), new Vector3(0.2f, 1.04f, 0.72f), m.Brass));
            NoCollider(Box("Coin", altar, new Vector3(-0.36f, 0.96f, 0.72f), new Vector3(0.05f, 0.012f, 0.05f), Quaternion.Euler(0f, 20f, 0f), m.Brass));
            NoCollider(Box("Coin", altar, new Vector3(-0.32f, 0.965f, 0.64f), new Vector3(0.05f, 0.012f, 0.05f), Quaternion.Euler(8f, 50f, 0f), m.Brass));
            NoCollider(Box("Offering", altar, new Vector3(0.37f, 0.99f, 0.66f), new Vector3(0.1f, 0.07f, 0.12f), Quaternion.Euler(0f, 24f, 0f), m.Rag));

            Transform flame = Group("Flame", altar);
            // Tongues that taper, the bright heart within the orange.
            Mesh lick = Turned("Altar_Flame", 6, new Vector2(0.03f, 0f), new Vector2(0.075f, 0.09f), new Vector2(0.045f, 0.2f), new Vector2(0f, 0.36f));
            Material outer = Glow("Altar_Flame", new Color(1f, 0.45f, 0.12f)), heart = Glow("Altar_Heart", new Color(1f, 0.82f, 0.42f));
            foreach ((float x, float z, float size, float lean) in new[] { (0f, 0.52f, 1f, 0f), (-0.09f, 0.56f, 0.66f, 9f), (0.09f, 0.55f, 0.72f, -8f), (0.02f, 0.63f, 0.5f, 3f) })
            {
                Quaternion turn = Quaternion.Euler(0f, x * 400f, lean);
                Shape("Tongue", flame, lick, new Vector3(x, 1.02f, z), turn, size, outer);
                Shape("Heart", flame, lick, new Vector3(x, 1.02f, z + 0.045f * size), turn, size * 0.6f, heart);
            }

            CreatePointLight("Glow", flame, new Vector3(0f, 1.5f, 0.9f), 7f, 2.8f).color = new Color(1f, 0.84f, 0.5f);
            var use = root.AddComponent<BlessingAltar>();
            Assign(use, "flame", flame.gameObject);
            GameObject prefab = SaveCarved(root, $"{Root}/Prefabs/BlessingAltar.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<BlessingAltar>();
        }

        /// <summary>A cage against a wall, facing out from it, with everyone who may be found inside; the runner shows one.</summary>
        private static Captive BuildCaptivePrefab(LevelMaterials m)
        {
            var root = new GameObject("Captive");
            Transform cage = root.transform;
            const float half = 0.85f, deep = 1.35f, high = 2.15f;
            Block("Base", cage, new Vector3(-half, 0f, 0f), new Vector3(half, 0.08f, deep), m.Rusted);
            Block("Top", cage, new Vector3(-half, high, 0f), new Vector3(half, high + 0.1f, deep), m.Rusted);
            void Bar(Transform parent, Vector3 foot, float thick = 0.045f) =>
                NoCollider(Block("Bar", parent, foot + new Vector3(-thick, 0f, -thick) * 0.5f, foot + new Vector3(thick * 0.5f, high - foot.y, thick * 0.5f), m.Rusted));
            for (int i = 0; i <= 5; i++)
            {
                float z = Mathf.Lerp(0.05f, deep - 0.05f, i / 5f);
                Bar(cage, new Vector3(-half + 0.05f, 0.08f, z), i % 5 == 0 ? 0.09f : 0.045f);
                Bar(cage, new Vector3(half - 0.05f, 0.08f, z), i % 5 == 0 ? 0.09f : 0.045f);
            }

            foreach (float side in new[] { -1f, 1f })
            {
                Block("Side", cage, new Vector3(side * half - 0.05f, 0f, 0f), new Vector3(side * half + 0.05f, high, deep), m.Rusted).GetComponent<Renderer>().enabled = false;
            }

            var door = new GameObject("Door");
            door.transform.SetParent(cage, false);
            door.transform.localPosition = new Vector3(-half + 0.08f, 0f, deep - 0.03f);
            float wide = 2f * half - 0.16f;
            for (int i = 0; i <= 6; i++)
            {
                Bar(door.transform, new Vector3(wide * i / 6f, 0.1f, 0f));
            }

            foreach (float y in new[] { 0.12f, 1.05f, high - 0.08f })
            {
                NoCollider(Block("Rail", door.transform, new Vector3(0f, y, -0.03f), new Vector3(wide, y + 0.06f, 0.03f), m.Rusted));
            }

            NoCollider(Block("Lock", door.transform, new Vector3(wide - 0.22f, 0.95f, 0.02f), new Vector3(wide, 1.2f, 0.12f), m.Brass));
            Block("Shut", door.transform, new Vector3(0f, 0f, -0.05f), new Vector3(wide, high, 0.08f), m.Rusted).GetComponent<Renderer>().enabled = false;

            var people = new Object[AreaRules.Captives.Length];
            for (int i = 0; i < people.Length; i++)
            {
                (Material clothes, Material apron) = Clothes(AreaRules.Captives[i], m);
                Transform person = Figure(cage, AreaRules.Person(AreaRules.Captives[i]), clothes, apron, m);
                person.localPosition = new Vector3(0f, 0.08f, 0.6f);
                // Whoever is in a cage has no work to do.
                AtRest(person);
                person.gameObject.SetActive(i == 0);
                people[i] = person.gameObject;
            }

            Light light = CreatePointLight("Lantern", cage, new Vector3(0f, high - 0.25f, deep + 0.35f), 5f, 2.2f);
            light.color = new Color(1f, 0.8f, 0.5f);
            var captive = root.AddComponent<Captive>();
            Assign(captive, "people", people);
            Assign(captive, "door", door.transform);
            Assign(captive, "lantern", light.gameObject);
            GameObject prefab = SaveCarved(root, $"{Root}/Prefabs/Captive.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Captive>();
        }
    }
}

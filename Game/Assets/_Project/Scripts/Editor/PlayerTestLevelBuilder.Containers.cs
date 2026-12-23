using Deepfall.Dungeon;
using Deepfall.Items;
using Deepfall.World;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// More kinds of container for the crate spots (0.4.5): a sack of supplies, an oil barrel of fuel and powder, and
    /// a rare strongbox of coin and valuables. Each has its own loot. Models come from the dungeon art pack when it
    /// is present; without it each is a coloured box.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        /// <summary>Builds them in the order the dungeon's chances expect: sack, oil barrel, strongbox, urn, coffin.</summary>
        private static Object[] BuildSmallContainers(ItemSet i, LevelMaterials m)
        {
            LootTable sack = Loot("Sack", 1, 3,
                Entry(i.Cloth, 4f, 1, 3), Entry(i.Bandage, 3f, 1, 2), Entry(i.Copper, 3f, 5, 30), Entry(i.Powder, 1.5f, 1, 3),
                Entry(i.Hide, 1f));
            EnsureEntries(sack, At(DungeonPlace.Cathedral, Entry(i.Bitterroot, 3f, 1, 3)));
            LootTable oil = Loot("OilBarrel", 1, 2,
                Entry(i.Firebomb, 3f, 1, 2), Entry(i.Powder, 3f, 2, 4), Entry(i.Scrap, 2f, 1, 3));
            LootTable strongbox = Loot("Strongbox", 2, 3,
                Entry(i.Coins, 4f, 3, 12), Entry(i.Ring, 1.5f), Entry(i.Chalice, 1f), Entry(i.HealthPotion, 1f),
                Entry(i.Charm, 0.5f), Entry(i.Gold, 0.3f));

            LootTable urn = Loot("Urn", 1, 2,
                Entry(i.Copper, 4f, 3, 20), Entry(i.Coins, 1.5f, 1, 4), Entry(i.Ring, 0.6f), Entry(i.Rock, 1f));
            LootTable coffin = Loot("Coffin", 1, 3,
                Entry(i.Cloth, 3f, 1, 2), Entry(i.Ring, 1f), Entry(i.Charm, 0.6f), Entry(i.Coins, 2f, 2, 8), Entry(i.Dagger, 0.8f),
                Entry(i.Chalice, 0.4f));

            return new Object[]
            {
                SmallContainer(SackPrefabPath, "Sack", sack, 3, 3, new Vector3(0.7f, 0.6f, 0.7f), m.Cloth, "Clutter/Bag", tip: false),
                SmallContainer(OilBarrelPrefabPath, "Oil Barrel", oil, 4, 3, new Vector3(1.1f, 1.1f, 1.1f), m.Wood, "Furniture/Barrel_Big", tip: true),
                SmallContainer(StrongboxPrefabPath, "Strongbox", strongbox, 5, 4, new Vector3(0.8f, 0.55f, 0.55f), m.Metal, "Furniture/ChestSmall", tip: false),
                SmallContainer(Root + "/Prefabs/Urn.prefab", "Burial Urn", urn, 2, 2, new Vector3(0.45f, 0.7f, 0.45f), m.Cracked, null, tip: true),
                SmallContainer(Root + "/Prefabs/Coffin.prefab", "Coffin", coffin, 5, 3, new Vector3(0.6f, 0.5f, 1.4f), m.Wood, null, tip: false),
            };
        }

        private static LootContainer SmallContainer(string path, string name, LootTable loot, int width, int height, Vector3 size, Material material,
            string key, bool tip)
        {
            var root = new GameObject(name);
            GameObject box = Block("Box", root.transform, new Vector3(-size.x * 0.5f, 0f, -size.z * 0.5f), new Vector3(size.x * 0.5f, size.y, size.z * 0.5f), material);
            LootContainer container = root.AddComponent<LootContainer>();
            ConfigureContainer(container, name, loot, width, height);
            if (key != null)
            {
                DressContainer(root, box, key, ModelSize(key, size));
            }
            // Searched: an oil barrel tips over; without the art pack a searched box darkens.
            root.AddComponent<SearchedLook>().Configure(null, null, box.GetComponent<Renderer>(), tip: tip);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<LootContainer>();
        }

        /// <summary>Dry logs for a crate spot (0.4.6): lit, they burn a while, heal a little, then fall to ash.</summary>
        private static Deepfall.World.LogPile BuildLogPile(LevelMaterials m)
        {
            var root = new GameObject("Log Pile");
            var logs = new Renderer[3];
            for (int n = 0; n < logs.Length; n++)
            {
                GameObject log = Box($"Log_{n}", root.transform, new Vector3((n - 1) * 0.18f, n == 1 ? 0.26f : 0.1f, 0f), new Vector3(0.18f, 0.18f, 0.8f), Quaternion.Euler(0f, (n - 1) * 12f, 0f), m.Wood);
                logs[n] = log.GetComponent<Renderer>();
            }

            var flames = new GameObject("Flames");
            flames.transform.SetParent(root.transform, false);
            // Embers between the logs; the flames themselves are drawn as it burns.
            for (int n = 0; n < 5; n++)
            {
                NoCollider(Box("Ember", flames.transform, new Vector3((n - 2) * 0.09f, 0.2f, ((n * 3) % 5 - 2) * 0.12f), new Vector3(0.12f, 0.06f, 0.14f), Quaternion.Euler(0f, n * 41f, 0f), m.VentFire));
            }

            Light glow = CreatePointLight("Glow", root.transform, new Vector3(0f, 0.9f, 0f), 6f, 1.6f);
            glow.color = new Color(1f, 0.55f, 0.25f);
            var pile = root.AddComponent<Deepfall.World.LogPile>();
            Assign(pile, "flames", flames);
            Assign(pile, "glow", glow);
            Assign(pile, "logs", logs);
            Assign(pile, "ash", m.Ash);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, Root + "/Prefabs/LogPile.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Deepfall.World.LogPile>();
        }

        /// <summary>The size of a pack model, so a container's model fills its box; the box itself if the pack is missing.</summary>
        private static Vector3 ModelSize(string key, Vector3 fallback)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PiecePath(key));
            if (prefab == null)
            {
                return fallback;
            }

            bool any = false;
            var bounds = new Bounds();
            foreach (MeshFilter filter in prefab.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null)
                {
                    continue;
                }

                Matrix4x4 toRoot = prefab.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                Bounds local = filter.sharedMesh.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 point = local.center + Vector3.Scale(local.extents, new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                    point = toRoot.MultiplyPoint3x4(point);
                    if (!any)
                    {
                        bounds = new Bounds(point, Vector3.zero);
                        any = true;
                    }
                    else
                    {
                        bounds.Encapsulate(point);
                    }
                }
            }

            return any ? Vector3.Max(bounds.size, Vector3.one * 0.01f) : fallback;
        }
    }
}

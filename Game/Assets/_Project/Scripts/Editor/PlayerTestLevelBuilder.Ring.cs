using Deepfall.Enemies;
using Deepfall.Hub;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace Deepfall.EditorTools
{
    /// <summary>What practice needs (0.11.7): dummies in the near corners, and the board where bouts are called.</summary>
    public static partial class PlayerTestLevelBuilder
    {
        private static void PlaceRing(Transform area, HubController controller, LevelMaterials m)
        {
            foreach (float z in new[] { -4.9f, 4.9f })
            {
                string name = z < 0f ? "RingDummy_South" : "RingDummy_North";
                CreateDummy(name, area, new Vector3(9.9f, 0f, z), m);
                area.Find(name).localRotation = Quaternion.LookRotation(new Vector3(-3.4f, 0f, z));
            }

            Transform board = Group("RingBoard", area);
            board.SetLocalPositionAndRotation(new Vector3(18.45f, 0f, -3.7f), Quaternion.Euler(0f, -90f, 0f));
            GameObject panel = Block("Panel", board, new Vector3(-0.6f, 0.85f, -0.05f), new Vector3(0.6f, 1.85f, 0.05f), m.OldWood);
            foreach (float x in new[] { -0.66f, 0.66f })
            {
                Block("Post", board, new Vector3(x - 0.06f, 0f, -0.08f), new Vector3(x + 0.06f, 2.05f, 0.08f), m.Wood);
            }

            NoCollider(Block("Roof", board, new Vector3(-0.8f, 2.02f, -0.18f), new Vector3(0.8f, 2.1f, 0.22f), m.Root));
            for (int i = 0; i < 4; i++)
            {
                NoCollider(Box("Slate", board, new Vector3(-0.32f + i % 2 * 0.6f, 1.6f - i / 2 * 0.45f, 0.07f), new Vector3(0.42f, 0.34f, 0.02f), Quaternion.Euler(0f, 0f, i * 5 - 7), m.Paper));
            }

            foreach (float turn in new[] { -38f, 38f })
            {
                NoCollider(Box("Blade", board, new Vector3(0f, 2.42f, 0f), new Vector3(0.06f, 0.85f, 0.02f), Quaternion.Euler(0f, 0f, turn), m.Metal));
            }

            // Only the ring itself is walkable, so a foe can't leave it.
            var ground = new GameObject("RingGround");
            ground.transform.SetParent(area, false);
            var surface = ground.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Volume;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.center = new Vector3(13.8f, 1f, 0f);
            surface.size = new Vector3(10f, 3f, 11.6f);

            var ring = panel.AddComponent<SparringRing>();
            Assign(ring, "hub", controller);
            Assign(ring, "frame", area);
            Assign(ring, "navigation", surface);
            var foes = new Object[7];
            string[] paths = { HollowPrefabPath, BrigandPrefabPath, HoundPrefabPath, CrawlerPrefabPath, WardenPrefabPath, KnightPrefabPath, AbbotPrefabPath };
            for (int i = 0; i < paths.Length; i++)
            {
                foes[i] = AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]).GetComponent<EnemyController>();
            }

            Assign(ring, "foes", foes);
        }
    }
}

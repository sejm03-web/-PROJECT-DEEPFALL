using Deepfall.Hub;
using Deepfall.Net;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    public static partial class PlayerTestLevelBuilder
    {
        private const string CoopAvatarPrefabPath = Root + "/Prefabs/CoopAvatar.prefab";

        /// <summary>
        /// The figure each player appears as to the others in co-op (5.1): a greybox person like the hub's traders,
        /// whose clothes take the player's colour. Moved by its owner; no colliders, so players never snag on one
        /// another.
        /// </summary>
        private static GameObject BuildCoopAvatar(LevelMaterials m)
        {
            var root = new GameObject("CoopAvatar");
            root.AddComponent<NetworkObject>();
            var sync = root.AddComponent<NetworkTransform>();
            sync.AuthorityMode = NetworkTransform.AuthorityModes.Owner;
            sync.SyncRotAngleX = false;
            sync.SyncRotAngleZ = false;
            sync.SyncScaleX = false;
            sync.SyncScaleY = false;
            sync.SyncScaleZ = false;
            sync.Interpolate = true;

            var body = new GameObject("Body").transform;
            body.SetParent(root.transform, false);
            Box("Leg_L", body, new Vector3(-0.1f, 0.43f, 0f), new Vector3(0.16f, 0.86f, 0.18f), Quaternion.identity, m.Cloth);
            Box("Leg_R", body, new Vector3(0.1f, 0.43f, 0f), new Vector3(0.16f, 0.86f, 0.18f), Quaternion.identity, m.Cloth);
            GameObject torso = Box("Torso", body, new Vector3(0f, 1.17f, 0f), new Vector3(0.46f, 0.62f, 0.26f), Quaternion.identity, m.Cloth);
            GameObject armL = Box("Arm_L", body, new Vector3(-0.3f, 1.13f, 0.02f), new Vector3(0.12f, 0.58f, 0.14f), Quaternion.Euler(0f, 0f, -4f), m.Cloth);
            GameObject armR = Box("Arm_R", body, new Vector3(0.3f, 1.13f, 0.02f), new Vector3(0.12f, 0.58f, 0.14f), Quaternion.Euler(0f, 0f, 4f), m.Cloth);
            Box("Hand_L", body, new Vector3(-0.32f, 0.79f, 0.03f), new Vector3(0.1f, 0.12f, 0.1f), Quaternion.identity, m.Skin);
            Box("Hand_R", body, new Vector3(0.32f, 0.79f, 0.03f), new Vector3(0.1f, 0.12f, 0.1f), Quaternion.identity, m.Skin);
            GameObject hood = Box("Cloak", body, new Vector3(0f, 1.05f, -0.15f), new Vector3(0.5f, 0.9f, 0.05f), Quaternion.identity, m.Cloth);

            var head = new GameObject("Head").transform;
            head.SetParent(body, false);
            head.localPosition = new Vector3(0f, 1.5f, 0f);
            Box("Face", head, new Vector3(0f, 0.15f, 0f), new Vector3(0.24f, 0.28f, 0.25f), Quaternion.identity, m.Skin);
            GameObject cap = Box("Hood", head, new Vector3(0f, 0.27f, -0.02f), new Vector3(0.28f, 0.1f, 0.29f), Quaternion.identity, m.Cloth);

            foreach (Collider part in root.GetComponentsInChildren<Collider>())
            {
                Object.DestroyImmediate(part);
            }

            root.AddComponent<CoopAvatar>().Configure(body, head, new[]
            {
                torso.GetComponent<Renderer>(), armL.GetComponent<Renderer>(), armR.GetComponent<Renderer>(),
                hood.GetComponent<Renderer>(), cap.GetComponent<Renderer>(),
            });

            PrefabUtility.SaveAsPrefabAsset(root, CoopAvatarPrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.ImportAsset(CoopAvatarPrefabPath, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<GameObject>(CoopAvatarPrefabPath);
        }

        /// <summary>The co-op board, between the Shallow and Deep gates.</summary>
        private static void BuildCoopBoard(Transform hub, GameObject avatarPrefab, LevelMaterials m)
        {
            GameObject board = Block("CoopBoard", hub, new Vector3(-3.1f, 0f, 5.55f), new Vector3(-1.9f, 2.1f, 5.75f), m.Wood);
            Box("Sign", board.transform.parent, new Vector3(-2.5f, 1.55f, 5.52f), new Vector3(1f, 0.55f, 0.04f), Quaternion.identity, m.Paper);
            board.AddComponent<CoopBoard>().Configure(avatarPrefab);
            Light light = CreatePointLight("CoopBoardLight", hub, new Vector3(-2.5f, 2.4f, 5f), 3f, 1.2f);
            light.color = new Color(1f, 0.85f, 0.6f);
        }

        /// <summary>The board of records (0.5.4), on the south wall between the start and the quest board.</summary>
        private static void BuildRecordsBoard(Transform hub, HubController controller, LevelMaterials m)
        {
            GameObject board = Block("RecordsBoard", hub, new Vector3(1f, 0f, -5.95f), new Vector3(2.6f, 2.2f, -5.75f), m.Wood);
            Box("Plaque", board.transform.parent, new Vector3(1.8f, 1.5f, -5.73f), new Vector3(1.2f, 0.9f, 0.04f), Quaternion.identity, m.Paper);
            board.AddComponent<RecordsBoard>().Configure(controller);
            Light light = CreatePointLight("RecordsBoardLight", hub, new Vector3(1.8f, 2.4f, -5.2f), 3f, 1.1f);
            light.color = new Color(1f, 0.85f, 0.6f);
        }
    }
}

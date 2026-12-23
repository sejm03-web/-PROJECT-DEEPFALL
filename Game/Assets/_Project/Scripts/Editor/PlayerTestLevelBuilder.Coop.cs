using Deepfall.World;
using Deepfall.Hub;
using Deepfall.Net;
using Deepfall.Player;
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
        /// The figure each player appears as to the others in co-op (5.1): see <see cref="BuildFigure"/>. Moved by its owner; no colliders, so players never snag on one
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

            root.AddComponent<CoopAvatar>().Configure(BuildFigure(root, m));

            PrefabUtility.SaveAsPrefabAsset(root, CoopAvatarPrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.ImportAsset(CoopAvatarPrefabPath, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<GameObject>(CoopAvatarPrefabPath);
        }

        /// <summary>The co-op board, between the Shallow and Deep gates.</summary>
        private static void BuildCoopBoard(Transform hub, GameObject avatarPrefab, LevelMaterials m)
        {
            // It faces the other way from the rest: turned round, in a group of its own.
            Transform stand = Group("Stand", hub);
            stand.SetLocalPositionAndRotation(new Vector3(-2.5f, 0f, 5.65f), Quaternion.Euler(0f, 180f, 0f));
            stand.gameObject.AddComponent<Dressing>();
            GameObject board = Noticeboard("CoopBoard", "Furniture/FellowshipBoard", stand, Vector3.zero, 0.8f, 2.4f, m);
            board.AddComponent<CoopBoard>().Configure(avatarPrefab);
            Light light = CreatePointLight("CoopBoardLight", hub, new Vector3(-2.5f, 2.4f, 5f), 3f, 1.2f);
            light.color = new Color(1f, 0.85f, 0.6f);
        }

        /// <summary>A cape hanging from a figure's shoulders (0.6.8). Its cloth is shaped and coloured in play.</summary>
        private static CapeFigure BuildCape(Transform body, GameObject plain, LevelMaterials m)
        {
            Transform shoulders = Group("Cape", body);
            shoulders.localPosition = new Vector3(0f, 1.49f, -0.15f);
            var cloth = new GameObject("Cloth");
            cloth.transform.SetParent(shoulders, false);
            var surface = cloth.AddComponent<MeshFilter>();
            var shown = cloth.AddComponent<MeshRenderer>();
            shown.sharedMaterial = CapeCloth.Material();
            var mantle = new GameObject("Mantle");
            mantle.transform.SetParent(shoulders, false);
            mantle.AddComponent<MeshRenderer>().sharedMaterial = shown.sharedMaterial;
            var cape = body.gameObject.AddComponent<CapeFigure>();
            cape.Configure(shoulders, surface, mantle.AddComponent<MeshFilter>(), plain);
            shoulders.gameObject.SetActive(false);
            return cape;
        }

        /// <summary>A wooden figure west of the board of records, its back to the room, wearing the player's cape.</summary>
        private static CapeStand BuildCapeStand(Transform hub, LevelMaterials m)
        {
            Transform root = Group("CapeStand", hub);
            root.localPosition = new Vector3(0.2f, 0.12f, -5.5f);
            root.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Dressing dressing = DressingFor(hub);
            Piece(dressing, "Furniture/CapeStand", new Vector3(0.2f, 0f, -5.5f), 180f, new Vector3(1f, 1.075f, 1f));
            dressing.Hide(Box("Base", root, new Vector3(0f, -0.06f, 0f), new Vector3(0.6f, 0.12f, 0.6f), Quaternion.identity, m.Wood).GetComponent<Renderer>());
            Transform body = Group("Body", root);
            dressing.Hide(Box("Post", body, new Vector3(0f, 0.43f, 0f), new Vector3(0.1f, 0.86f, 0.1f), Quaternion.identity, m.Wood).GetComponent<Renderer>());
            dressing.Hide(Box("Torso", body, new Vector3(0f, 1.17f, 0f), new Vector3(0.44f, 0.62f, 0.24f), Quaternion.identity, m.Wood).GetComponent<Renderer>());
            dressing.Hide(Box("Head", body, new Vector3(0f, 1.65f, 0f), new Vector3(0.22f, 0.26f, 0.23f), Quaternion.identity, m.Wood).GetComponent<Renderer>());
            CapeFigure cape = BuildCape(body, null, m);

            var eye = new GameObject("CapeView");
            eye.transform.SetParent(root, false);
            eye.transform.localPosition = new Vector3(0.75f, 1.45f, -1.75f);
            eye.transform.localRotation = Quaternion.LookRotation(new Vector3(-0.75f, -0.45f, 1.75f));
            var view = eye.AddComponent<Camera>();
            Graded(view);
            view.fieldOfView = 58f;
            view.nearClipPlane = 0.1f;
            view.farClipPlane = 10f;
            view.enabled = false;
            Light light = CreatePointLight("CapeLight", hub, new Vector3(0.6f, 2.5f, -4.2f), 3.5f, 1.6f);
            light.color = new Color(1f, 0.9f, 0.75f);

            var stand = root.gameObject.AddComponent<CapeStand>();
            stand.Configure(cape, view);
            return stand;
        }

        /// <summary>The board of records (0.5.4), on the south wall between the start and the quest board.</summary>
        private static void BuildRecordsBoard(Transform hub, HubController controller, LevelMaterials m)
        {
            GameObject board = Noticeboard("RecordsBoard", "Furniture/RecordsBoard", hub, new Vector3(1.85f, 0f, -5.85f), 1f, 2.5f, m);
            board.AddComponent<RecordsBoard>().Configure(controller, BuildCapeStand(hub, m));
            Light light = CreatePointLight("RecordsBoardLight", hub, new Vector3(1.8f, 2.4f, -5.2f), 3f, 1.1f);
            light.color = new Color(1f, 0.85f, 0.6f);
        }
    }
}

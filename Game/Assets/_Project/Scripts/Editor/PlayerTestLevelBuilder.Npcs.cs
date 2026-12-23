using Deepfall.Hub;
using Deepfall.Items;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    public static partial class PlayerTestLevelBuilder
    {
        /// <summary>A person beside a station, so it is clear who to deal with. Using them is the same as using it.</summary>
        private static void Npc(Transform hub, string name, string role, MonoBehaviour station, Vector3 position, float yaw, Material clothes, Material apron, LevelMaterials m)
        {
            Transform body = Figure(hub, name, clothes, apron, m);
            body.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var reach = body.gameObject.AddComponent<CapsuleCollider>();
            reach.center = Vector3.up * 0.93f;
            reach.height = 1.86f;
            reach.radius = 0.27f;
            body.gameObject.AddComponent<HubNpc>().Configure(name, role, station, null);
        }

        private static Transform Figure(Transform within, string name, Material clothes, Material apron, LevelMaterials m)
        {
            Transform body = Group($"Npc_{name.Replace(' ', '_')}", within);
            PrefabUtility.InstantiatePrefab(OwnTownsfolk.Find(OwnTownsfolk.Called(name)), body);
            return body;
        }
    }
}

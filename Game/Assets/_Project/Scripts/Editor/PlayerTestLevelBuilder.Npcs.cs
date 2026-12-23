using Deepfall.Hub;
using Deepfall.Items;
using UnityEngine;

namespace Deepfall.EditorTools
{
    public static partial class PlayerTestLevelBuilder
    {
        /// <summary>
        /// A greybox person beside each trader and the trainer, so it is clear who to deal with. Using them is
        /// the same as using their station.
        /// </summary>
        private static void BuildHubNpcs(Transform hub, LootContainer merchantCounter, Trainer trainer, LevelMaterials m)
        {
            LootContainer Counter(string name)
            {
                Transform counter = hub.Find($"{name}Counter");
                return counter != null ? counter.GetComponent<LootContainer>() : null;
            }

            Npc(hub, "Odo the Merchant", "Buys your finds, sells supplies", merchantCounter, new Vector3(7.35f, 0f, 4.95f), -90f, m.MerchantGreen, null, m);
            Npc(hub, "Hild the Blacksmith", "Weapons, powder and repairs", Counter("Blacksmith"), new Vector3(13.85f, 0f, 3.5f), -90f, m.Cloth, m.Leather, m);
            Npc(hub, "Bram the Armourer", "Armour and mending", Counter("Armourer"), new Vector3(13.85f, 0f, -3.5f), -90f, m.Cloth, m.Leather, m);
            Npc(hub, "Captain Vey", "Training: permanent upgrades", trainer, new Vector3(-2.95f, 0f, -5.6f), 0f, m.TrainerBlue, m.Metal, m);
        }

        private static void Npc(Transform hub, string name, string role, MonoBehaviour station, Vector3 position, float yaw, Material clothes, Material apron, LevelMaterials m)
        {
            var root = new GameObject($"Npc_{name.Replace(' ', '_')}");
            root.transform.SetParent(hub, false);
            root.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            Transform body = root.transform;

            Box("Leg_L", body, new Vector3(-0.1f, 0.43f, 0f), new Vector3(0.16f, 0.86f, 0.18f), Quaternion.identity, m.Cloth);
            Box("Leg_R", body, new Vector3(0.1f, 0.43f, 0f), new Vector3(0.16f, 0.86f, 0.18f), Quaternion.identity, m.Cloth);
            Box("Torso", body, new Vector3(0f, 1.17f, 0f), new Vector3(0.46f, 0.62f, 0.26f), Quaternion.identity, clothes);
            Box("Arm_L", body, new Vector3(-0.3f, 1.13f, 0.02f), new Vector3(0.12f, 0.58f, 0.14f), Quaternion.Euler(0f, 0f, -4f), clothes);
            Box("Arm_R", body, new Vector3(0.3f, 1.13f, 0.02f), new Vector3(0.12f, 0.58f, 0.14f), Quaternion.Euler(0f, 0f, 4f), clothes);
            Box("Hand_L", body, new Vector3(-0.32f, 0.79f, 0.03f), new Vector3(0.1f, 0.12f, 0.1f), Quaternion.identity, m.Skin);
            Box("Hand_R", body, new Vector3(0.32f, 0.79f, 0.03f), new Vector3(0.1f, 0.12f, 0.1f), Quaternion.identity, m.Skin);
            if (apron != null)
            {
                Box("Apron", body, new Vector3(0f, 0.98f, 0.145f), new Vector3(0.4f, 0.72f, 0.03f), Quaternion.identity, apron);
            }

            var neck = new GameObject("Head");
            neck.transform.SetParent(body, false);
            neck.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            Box("Face", neck.transform, new Vector3(0f, 0.15f, 0f), new Vector3(0.24f, 0.28f, 0.25f), Quaternion.identity, m.Skin);
            Box("Hair", neck.transform, new Vector3(0f, 0.3f, -0.02f), new Vector3(0.26f, 0.06f, 0.27f), Quaternion.identity, m.Cloth);

            var npc = root.AddComponent<HubNpc>();
            npc.Configure(name, role, station, neck.transform);
        }
    }
}

using Deepfall.Hub;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>The hub's hearth (0.4.6): a fire in the fireplace on the east wall that heals you while you stand by it.</summary>
    public static partial class PlayerTestLevelBuilder
    {
        private static void BuildHearth(Transform hub, LevelMaterials m)
        {
            var root = new GameObject("Hearth");
            root.transform.SetParent(hub, false);
            root.transform.position = new Vector3(7.45f, 0f, -3.8f);

            // Logs, then three tongues of flame on them.
            Box("Log_A", root.transform, new Vector3(0f, 0.08f, -0.15f), new Vector3(0.16f, 0.16f, 0.7f), Quaternion.Euler(0f, 20f, 0f), m.Wood);
            Box("Log_B", root.transform, new Vector3(0f, 0.08f, 0.15f), new Vector3(0.16f, 0.16f, 0.7f), Quaternion.Euler(0f, -20f, 0f), m.Wood);
            var flames = new Transform[3];
            for (int i = 0; i < flames.Length; i++)
            {
                GameObject flame = Box($"Flame_{i}", root.transform, new Vector3(0f, 0.38f, (i - 1) * 0.22f), new Vector3(0.14f, 0.5f - 0.1f * Mathf.Abs(i - 1), 0.14f), Quaternion.Euler(0f, 45f, 0f), m.Flame);
                Object.DestroyImmediate(flame.GetComponent<Collider>());
                flames[i] = flame.transform;
            }

            foreach (Collider log in root.GetComponentsInChildren<Collider>())
            {
                Object.DestroyImmediate(log);
            }

            Light glow = CreatePointLight("HearthLight", root.transform, new Vector3(-0.4f, 0.8f, 0f), 6f, 2.2f);
            glow.color = new Color(1f, 0.55f, 0.25f);
            var hearth = root.AddComponent<HubHearth>();
            Assign(hearth, "glow", glow);
            Assign(hearth, "flames", flames);
        }
    }
}

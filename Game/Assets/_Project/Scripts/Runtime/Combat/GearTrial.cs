using System;
using System.Collections;
using Deepfall.Items;
using Deepfall.Player;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>Pictures of held gear in the game's own places and light, plain and Exquisite (0.12.1): -deepfallUiShots -deepfallPart gear.</summary>
    public static class GearTrial
    {
        public static IEnumerator Run(Func<string, IEnumerator> snap, string place)
        {
            PlayerPresence player = Players.Local;
            ItemCatalogue[] catalogues = Resources.FindObjectsOfTypeAll<ItemCatalogue>();
            if (player == null || catalogues.Length == 0)
            {
                Debug.LogError("DEEPFALL: gear trial: no player or no items to try.");
                yield break;
            }

            var inventory = player.GetComponent<PlayerInventory>();
            inventory.Equipment.Unequip(EquipSlot.Sidearm);
            inventory.Equipment.Unequip(EquipSlot.Hands);
            var shown = new[]
            {
                ("Cutlass", Grades.Plain), ("Cutlass", Grades.Exquisite), ("FlintlockPistol", Grades.Plain), ("FlintlockPistol", Grades.Exquisite),
                ("Club", Grades.Plain), ("Widow'sDagger", Grades.Superior), ("Reaver'sCutlass", Grades.Fine), ("HallowedWarHammer", Grades.Exquisite),
                ("Double-barrelPistol", Grades.Fine), ("Musket", Grades.Plain), ("Marksman'sMusket", Grades.Superior), ("Blunderbuss", Grades.Fine),
            };
            foreach ((string name, int grade) in shown)
            {
                ItemDefinition item = catalogues[0].Find(name);
                if (item == null)
                {
                    Debug.LogError($"DEEPFALL: gear trial: there is no {name}.");
                    continue;
                }

                inventory.Equipment.Unequip(EquipSlot.Weapon);
                inventory.Equipment.Equip(new ItemStack(item) { Grade = grade }, EquipSlot.Weapon);
                yield return new WaitForSeconds(1.2f);
                yield return snap($"gear_{place}_{name}_{grade}");
            }

            inventory.Equipment.Unequip(EquipSlot.Weapon);
        }

        /// <summary>The same, beside the nearest torch.</summary>
        public static IEnumerator ByTorch(Func<string, IEnumerator> snap)
        {
            PlayerPresence player = Players.Local;
            Vector3 from = player.transform.position;
            Light nearest = null;
            foreach (Light light in UnityEngine.Object.FindObjectsByType<Light>())
            {
                if (light.type == LightType.Point && light.isActiveAndEnabled && !light.transform.IsChildOf(player.transform) && light.transform.position.y > from.y + 1f && light.color.r > light.color.b * 1.6f &&
                    // Not the room's own light, overhead.
                    Vector3.ProjectOnPlane(light.transform.position - from, Vector3.up).magnitude > 1.5f &&
                    !Physics.Linecast(from + Vector3.up * 1.6f, Vector3.MoveTowards(light.transform.position, from + Vector3.up * 1.6f, 0.4f), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                    (nearest == null || (light.transform.position - from).sqrMagnitude < (nearest.transform.position - from).sqrMagnitude))
                {
                    nearest = light;
                }
            }

            if (nearest == null)
            {
                Debug.LogWarning("DEEPFALL: gear trial: no torch to stand by.");
                yield break;
            }

            Vector3 away = Vector3.ProjectOnPlane(from - nearest.transform.position, Vector3.up).normalized;
            Vector3 beside = nearest.transform.position + away * 1.2f;
            beside.y = from.y;
            player.GetComponent<PlayerMotor>().Teleport(beside, Quaternion.LookRotation(away) * Quaternion.Euler(0f, 40f, 0f));
            Debug.Log($"DEEPFALL: gear trial: beside {nearest.name}, {nearest.transform.position - from}, {nearest.color}, intensity {nearest.intensity:0.0}.");
            yield return new WaitForSeconds(0.6f);
            yield return Run(snap, "torch");
        }
    }
}

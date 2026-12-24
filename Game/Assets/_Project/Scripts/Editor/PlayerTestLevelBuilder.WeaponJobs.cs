using System.Collections.Generic;
using Deepfall.Combat;
using Deepfall.Items;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// A job for every weapon (0.16.2). Weapons already made keep their data when the level is built, so the numbers
    /// that give each its job are handed to them here, once, from the same place new ones get them. How they are held,
    /// swung and timed is left alone.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        /// <summary>Named weapons that hit harder than the plain one, and by how much.</summary>
        private static float Edge(string weapon) => weapon switch
        {
            "Reaver's Cutlass" => 1.3f,
            "Widow's Dagger" => 1.35f,
            "Siegebreaker War Hammer" => 1.2f,
            _ => 1f,
        };

        public static void RefreshWeaponJobs()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:WeaponDefinition", new[] { Root + "/Data/Weapons" }))
            {
                var w = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                var fresh = ScriptableObject.CreateInstance<WeaponDefinition>();
                switch (w.visual)
                {
                    case WeaponVisual.Club: ConfigureClub(fresh); break;
                    case WeaponVisual.Hammer: ConfigureHammer(fresh); break;
                    case WeaponVisual.Dagger: ConfigureDagger(fresh); break;
                    case WeaponVisual.Cutlass: ConfigureCutlass(fresh); break;
                    case WeaponVisual.Pistol: ConfigurePistol(fresh); break;
                    case WeaponVisual.Musket: ConfigureMusket(fresh); break;
                    case WeaponVisual.Blunderbuss: ConfigureBlunderbuss(fresh); break;
                    default: continue;
                }

                w.purpose = fresh.purpose;
                if (!w.isFirearm)
                {
                    float edge = Edge(w.displayName);
                    (w.light.damage, w.light.impact) = (fresh.light.damage * edge, fresh.light.impact);
                    (w.heavy.damage, w.heavy.impact) = (fresh.heavy.damage * edge, fresh.heavy.impact);
                    w.againstArmour = fresh.againstArmour;
                    w.blockStaminaPerDamage = fresh.blockStaminaPerDamage;
                    w.perfectBlockWindow = fresh.perfectBlockWindow;
                }

                if (w.visual == WeaponVisual.Hammer)
                {
                    w.traitDescription = w.traitDescription.Replace("Ignores armour.", fresh.traitDescription);
                }

                if (w.displayName == "Weighted Club")
                {
                    w.impactMultiplier = 1.4f;
                    w.traitDescription = "Weighted: hits send an enemy reeling sooner still.";
                }

                Object.DestroyImmediate(fresh);
                EditorUtility.SetDirty(w);
            }

            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { Root + "/Data/Items" }))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (item.weapon != null && item.weapon.displayName == "Quick-loading Pistol")
                {
                    item.value = 1600;
                    EditorUtility.SetDirty(item);
                }
            }

            AssetDatabase.SaveAssets();
        }
    }
}

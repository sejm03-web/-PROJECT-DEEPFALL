using System.IO;
using Deepfall.Combat;
using Deepfall.Items;
using Deepfall.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Names each item and weapon after its own model, and has its picture taken.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        /// <summary>Where a catalogue piece's prefab lives.</summary>
        private static string PiecePath(string key) => PaintedPlaces.PathOf(key);

        /// <summary>Pictures each item, and names its model and each weapon's. Names only: no pack files are referenced.</summary>
        private static void AssignItemArt()
        {
            AssignArmourLooks();
            AssignHandMotions();
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { Root + "/Data/Items" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = Path.GetFileNameWithoutExtension(path);
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                string model = ItemModel.Prefix + name;
                if (item.worldModel != model)
                {
                    item.worldModel = model;
                    EditorUtility.SetDirty(item);
                }
            }

            foreach (string guid in AssetDatabase.FindAssets("t:WeaponDefinition", new[] { Root + "/Data/Weapons" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(path);
                if (weapon.visual == WeaponVisual.Fists)
                {
                    continue;
                }

                int look = System.Array.IndexOf(PaintedWeapons.Looks[weapon.visual], Path.GetFileNameWithoutExtension(path));
                if (look < 0)
                {
                    Debug.LogError($"DEEPFALL: no model has been made for {weapon.name}.");
                }

                weapon.look = Mathf.Max(0, look);
                EditorUtility.SetDirty(weapon);
            }

            AssetDatabase.SaveAssets();
            RenderItemPictures();
        }
    }
}

using System.Collections.Generic;
using System.IO;
using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.Items;
using Deepfall.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Recorded sounds from Asset Store packs: RPG Essentials Sound Effects (leohpaz) and Footsteps - Essentials. The packs are
    /// not in Git; without them those sounds are made in code.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        private const string RpgSoundPack = "Assets/Leohpaz/RPG_Essentials_Free";
        private const string FootstepPack = "Assets/Footsteps - Essentials";
        private const string RpgBattlePack = RpgSoundPack + "/10_Battle_SFX";
        /// <summary>Recorded sounds that replace generated ones: the sound, the pack folder, a part of the file name, and volume.</summary>
        private static (Sound sound, string folder, string name, float volume)[] PackSounds => new (Sound sound, string folder, string name, float volume)[]
        {
            (Sound.Footstep, FootstepPack + "/Footsteps_Rock/Footsteps_Rock_Walk", "Footsteps_Rock_Walk", 0.8f),
            (Sound.Jump, FootstepPack + "/Footsteps_Rock/Footsteps_Rock_Jump", "_Jump_Start_", 0.8f),
            (Sound.Land, FootstepPack + "/Footsteps_Rock/Footsteps_Rock_Jump", "_Jump_Land_", 1f),
            (Sound.Equip, RpgSoundPack, "070_Equip", 0.8f),
            (Sound.Unequip, RpgSoundPack, "071_Unequip", 0.8f),
            (Sound.Trade, RpgSoundPack, "079_Buy_sell", 0.8f),
            (Sound.UseItem, RpgSoundPack, "051_use_item", 0.8f),
            (Sound.PauseOpen, RpgSoundPack, "092_Pause", 0.7f),
            (Sound.PauseClose, RpgSoundPack, "098_Unpause", 0.7f),
            // Combat (0.4.6): the pack's heavier, less retro sounds; swings and the rest stay generated.
            (Sound.HitFlesh, RpgBattlePack, "15_Impact_flesh", 0.9f),
            (Sound.Block, RpgBattlePack, "39_Block", 0.9f),
            (Sound.EnemyDeath, RpgBattlePack, "69_Enemy_death", 0.9f),
        };

        /// <summary>Where a catalogue piece's prefab lives.</summary>
        private static string PiecePath(string key) => PaintedPlaces.PathOf(key);

        /// <summary>Recorded clips for the sounds the packs cover.</summary>
        private static List<DressingCatalogue.SoundEntry> BuildSoundEntries()
        {
            var sounds = new List<DressingCatalogue.SoundEntry>();
            foreach ((Sound sound, string folder, string name, float volume) in PackSounds)
            {
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    continue;
                }

                var clips = new List<AudioClip>();
                foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { folder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (Path.GetFileName(path).Contains(name))
                    {
                        clips.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(path));
                    }
                }

                if (clips.Count > 0)
                {
                    clips.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
                    sounds.Add(new DressingCatalogue.SoundEntry { sound = sound, clips = clips.ToArray(), volume = volume });
                }
            }

            return sounds;
        }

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

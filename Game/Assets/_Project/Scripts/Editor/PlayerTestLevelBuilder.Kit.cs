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
    /// Weapon models and recorded sounds from Asset Store packs: Low Poly Caribbean Pirate Weapons
    /// (Poly Ronin), RPG Essentials Sound Effects (leohpaz) and Footsteps - Essentials.
    /// Like the dungeon art, committed data only names them; the catalogue that finds them is Git-ignored, and
    /// anything missing falls back to greybox shapes, coloured squares and generated sounds.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        private const string PiratePrefabs = "Assets/PolyRonin/Caribbean Pirate Weapons Pack/Prefabs";
        private const string RpgSoundPack = "Assets/Leohpaz/RPG_Essentials_Free";
        private const string FootstepPack = "Assets/Footsteps - Essentials";
        private const string RpgBattlePack = RpgSoundPack + "/10_Battle_SFX";
        /// <summary>Items whose model comes from a pack, by asset name.</summary>
        private static Dictionary<string, string> ItemModels => new Dictionary<string, string>
        {
            ["AncientRelic"] = "Clutter/CrystalBall",
            ["BoneCharm"] = "Clutter/Skull",
            ["BrassCandlestick"] = "Lamps/Candlestick",
            ["DrownedLedger"] = "Clutter/Book_Big_Green",
            ["PowderHorn"] = "Clutter/Drinkinghorn",
            ["SilverChalice"] = "Clutter/Goblet",
            ["SmugglersChart"] = "Clutter/Scroll_Open",
            ["SmugglersSatchel"] = "Clutter/Bag",
        };

        /// <summary>Weapons that share a model are told apart by a tint, by weapon asset name.</summary>
        private static Dictionary<string, Color> WeaponTints => new Dictionary<string, Color>
        {
            ["Ashfall"] = new Color(0.6f, 0.32f, 0.25f),
            ["DoubleBarrelPistol"] = new Color(0.6f, 0.6f, 0.66f),
            ["QuickloadingPistol"] = new Color(0.9f, 0.78f, 0.55f),
            ["WardedCutlass"] = new Color(0.75f, 0.82f, 0.95f),
        };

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

        private static bool HasPiratePack => AssetDatabase.IsValidFolder(PiratePrefabs);

        /// <summary>Every pirate pack prefab as "Pirate/Name".</summary>
        private static void AddPirateEntries(List<DressingCatalogue.Entry> entries)
        {
            if (!HasPiratePack)
            {
                return;
            }

            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { PiratePrefabs }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                entries.Add(new DressingCatalogue.Entry
                {
                    key = "Pirate/" + Path.GetFileNameWithoutExtension(path),
                    prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path),
                });
            }
        }

        /// <summary>Where a catalogue piece's prefab lives: "Pirate/Name" in the pirate pack, "Folder/Name" in the dungeon pack.</summary>
        private static string PiecePath(string key) =>
            key.StartsWith("Pirate/") ? PiratePrefabs + "/" + key.Substring(7) + ".prefab" : PackPrefabs + "/" + key + ".prefab";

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

        /// <summary>Lays a pirate model over a greybox weapon in hand. The skin-coloured grip (the hand) stays.</summary>
        private static void DressHeldWeapon(Transform visual, string key, Vector3 position, float pitch, Vector3 scale, bool shadows = false)
        {
            if (visual == null)
            {
                return;
            }

            var dressing = visual.gameObject.AddComponent<Dressing>();
            dressing.Add(new Dressing.Placement(key, position, 0f, scale) { pitch = pitch, noShadows = !shadows });
            foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
            {
                dressing.Hide(renderer);
            }
        }

        /// <summary>Flintlock: 0.5 m long, muzzle along +z, grip down; scaled so its muzzle meets the greybox muzzle.</summary>
        private static void DressHeldPistol(Transform pistol) =>
            DressHeldWeapon(pistol, "Pirate/Flintlock", new Vector3(0f, 0f, -0.01f), 0f, Vector3.one * 0.8f);

        /// <summary>The pistol, cutlass and musket in hand, fitted to their greybox shapes and muzzles.</summary>
        private static void DressHeldWeapons(Transform hand)
        {
            DressHeldPistol(hand.Find("Pistol"));
            // Cutlass: blade along +y, knuckle bow towards +z; tipped forward so the blade points ahead, bow below.
            DressHeldWeapon(hand.Find("Cutlass"), "Pirate/Culass2", new Vector3(0f, 0f, 0f), 90f, Vector3.one * 1.15f);
            // Blunderbuss at its true shape. The musket has a model of its own (0.7.3).
            DressHeldWeapon(hand.Find("Blunderbuss"), "Pirate/Blunderbuss", new Vector3(0f, -0.02f, 0.04f), 0f, Vector3.one * 1.15f);
            // Clubs, daggers and hammers: the shapes in their pictures, as long as the greybox.
            DressHeldShape(hand.Find("Club"), WeaponVisual.Club, 0.377f);
            DressHeldShape(hand.Find("Dagger"), WeaponVisual.Dagger, 0.045f);
            DressHeldShape(hand.Find("WarHammer"), WeaponVisual.Hammer, 0.42f);
        }

        /// <summary>Pictures each item and names its model, and each shared-model weapon's tint. Names only: no pack files are referenced.</summary>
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
                Color tint = WeaponTints.TryGetValue(Path.GetFileNameWithoutExtension(path), out Color t) ? t : Color.white;
                bool fine = System.Array.IndexOf(FineWeapons, Path.GetFileNameWithoutExtension(path)) >= 0;
                if (weapon.modelTint != tint || weapon.fineModel != fine)
                {
                    weapon.modelTint = tint;
                    weapon.fineModel = fine;
                    EditorUtility.SetDirty(weapon);
                }
            }

            AssetDatabase.SaveAssets();
            RenderItemPictures();
        }
    }
}

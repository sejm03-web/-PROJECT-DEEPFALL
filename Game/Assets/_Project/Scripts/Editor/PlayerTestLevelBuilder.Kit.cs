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
    /// Weapon models, item icons and recorded sounds from Asset Store packs: Low Poly Caribbean Pirate Weapons
    /// (Poly Ronin), Fantasy Inventory Icons (Hippo), RPG Essentials Sound Effects (leohpaz) and Footsteps - Essentials.
    /// Like the dungeon art, committed data only names them; the catalogue that finds them is Git-ignored, and
    /// anything missing falls back to greybox shapes, coloured squares and generated sounds.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        private const string PiratePrefabs = "Assets/PolyRonin/Caribbean Pirate Weapons Pack/Prefabs";
        private const string IconPack = "Assets/FantasyIconsPackFree/Icons";
        private const string RpgSoundPack = "Assets/Leohpaz/RPG_Essentials_Free";
        private const string FootstepPack = "Assets/Footsteps - Essentials";
        private const string RpgBattlePack = RpgSoundPack + "/10_Battle_SFX";
        private const string RenderedIconFolder = DressingFolder + "/Icons";
        private const int IconSize = 192;

        /// <summary>The colour behind rendered icons: the inventory's dark icon square.</summary>
        private static readonly Color RenderedIconBack = new Color(0.07f, 0.06f, 0.05f);

        /// <summary>Models pictured as icons, for items the icon pack has nothing for: icon name, the piece, and whether it lies diagonally (long things) or stands upright.</summary>
        private static (string icon, string piece, bool diagonal)[] RenderedIcons => new (string icon, string piece, bool diagonal)[]
        {
            ("Flintlock", "Pirate/Flintlock", true),
            ("Blunderbuss", "Pirate/Blunderbuss", true),
            ("Cutlass", "Pirate/Culass2", true),
            ("CrystalBall", "Clutter/CrystalBall", false),
            ("Scroll", "Clutter/Scroll_Small", true),
            ("Skull", "Clutter/Skull", false),
            ("Bone", "Clutter/Bone", true),
            ("Candlestick", "Lamps/Candlestick", false),
            ("Ledger", "Clutter/Book_Big_Green", false),
            ("Jar", "Clutter/Jar_Full", false),
            ("Horn", "Clutter/Drinkinghorn", true),
            ("Flask", "Clutter/Flask_Small", false),
            ("Goblet", "Clutter/Goblet", false),
            ("Chart", "Clutter/Scroll_Open", false),
            ("Satchel", "Clutter/Bag", false),
        };

        /// <summary>Each item's icon, by item asset name. Items not listed keep their coloured square.</summary>
        private static Dictionary<string, string> ItemIcons => new Dictionary<string, string>
        {
            ["AncientRelic"] = "Render/CrystalBall",
            ["Ashfall"] = "Icons/MeleeWeapon1H/ManticoreSword",
            ["BalancedCutlass"] = "Icons/MeleeWeapon1H/BalancedSword [Paint]",
            ["Cutlass"] = "Render/Cutlass",
            ["WardedCutlass"] = "Render/Cutlass",
            ["Bandage"] = "Render/Scroll",
            ["HealthPotion"] = "Icons/Other/Misc/SmallPotion",
            ["CleaningKit"] = "Render/Flask",
            ["ArmourPatches"] = "Render/Satchel",
            ["BoneCharm"] = "Render/Skull",
            ["HoundFang"] = "Render/Bone",
            ["BrassCandlestick"] = "Render/Candlestick",
            ["Cat's-eyeStone"] = "Icons/Other/Ring/MagicSilverRing",
            ["Club"] = "Icons/MeleeWeapon1H/WoodenClub",
            ["WeightedClub"] = "Icons/MeleeWeapon2H/TwoHandedWoodenMace",
            ["Dagger"] = "Icons/MeleeWeapon1H/BronzeDagger",
            ["SerratedDagger"] = "Icons/MeleeWeapon1H/HunterKnife [Paint]",
            ["Double-barrelPistol"] = "Render/Flintlock",
            ["FlintlockPistol"] = "Render/Flintlock",
            ["Quick-loadingPistol"] = "Render/Flintlock",
            ["Musket"] = "Render/Blunderbuss",
            ["DrownedLedger"] = "Render/Ledger",
            ["Firebomb"] = "Icons/Other/Misc/HandBomb",
            ["ThrowingKnife"] = "Icons/MeleeWeapon1H/BronzeDagger",
            ["ThrowingAxe"] = "Icons/MeleeWeapon1H/WoodcutterAxe",
            ["Javelin"] = "Icons/MeleeWeapon1H/SwampWarriorSpear",
            ["HuntingSpear"] = "Icons/MeleeWeapon2H/Harpoon",
            ["EmptyBottle"] = "Icons/Other/Misc/Grog",
            ["GoldRing"] = "Icons/Other/Ring/GoldenRing",
            ["Grave-saltPouch"] = "Render/Jar",
            ["HallowedWarHammer"] = "Icons/MeleeWeapon2H/LongHammer",
            ["WarHammer"] = "Icons/MeleeWeapon1H/WarHammer",
            ["Iron-shodBoots"] = "Icons/Boots/GreyKnight",
            ["WornBoots"] = "Icons/Boots/Scout [Paint]",
            ["IronHelm"] = "Icons/Helmet/KnightHelm [Paint]",
            ["LeatherCap"] = "Icons/Helmet/ScoutHelm",
            ["MailCoif"] = "Icons/Helmet/HawkHelm",
            ["LeatherGloves"] = "Icons/Gloves/BanditLightArmor [Paint]",
            ["PlatedGauntlets"] = "Icons/Gloves/GreyKnight",
            ["MailShirt"] = "Icons/Armor/BattleguardArmor",
            ["PaddedJerkin"] = "Icons/Armor/RoyalTunic",
            ["Penitent'sMail"] = "Icons/Armor/DarkMountain",
            ["SteelCuirass"] = "Icons/Armor/GreyKnight",
            ["PowderHorn"] = "Render/Horn",
            ["PowderandShot"] = "Render/Flask",
            ["Prospector'sLodestone"] = "Icons/Other/Ring/MagicGoldenRing",
            ["SilverChalice"] = "Render/Goblet",
            ["SmugglersChart"] = "Render/Chart",
            ["SmugglersSatchel"] = "Render/Satchel",
            ["Wolf's-toothCharm"] = "Icons/Other/Ring/BronzeRing",
        };

        /// <summary>The model each item shows when lying in the world, by item asset name. Others stay boxes.</summary>
        private static Dictionary<string, string> ItemModels => new Dictionary<string, string>
        {
            ["FlintlockPistol"] = "Pirate/Flintlock",
            ["Double-barrelPistol"] = "Pirate/Flintlock",
            ["Quick-loadingPistol"] = "Pirate/Flintlock",
            ["Musket"] = "Pirate/Blunderbuss",
            ["Cutlass"] = "Pirate/Culass2",
            ["BalancedCutlass"] = "Pirate/Culass2",
            ["WardedCutlass"] = "Pirate/Culass2",
            ["Ashfall"] = "Pirate/Culass2",
            ["AncientRelic"] = "Clutter/CrystalBall",
            ["Bandage"] = "Clutter/Scroll_Small",
            ["BoneCharm"] = "Clutter/Skull",
            ["HoundFang"] = "Clutter/Bone",
            ["BrassCandlestick"] = "Lamps/Candlestick",
            ["DrownedLedger"] = "Clutter/Book_Big_Green",
            ["Grave-saltPouch"] = "Clutter/Jar_Full",
            ["PowderHorn"] = "Clutter/Drinkinghorn",
            ["PowderandShot"] = "Clutter/Flask_Small",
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
        private static bool HasIconPack => AssetDatabase.IsValidFolder(IconPack);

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

        /// <summary>The icon pack's pictures as "Icons/Folder/Name", plus pictures of models for the rest as "Render/Name".</summary>
        private static List<DressingCatalogue.SpriteEntry> BuildIconEntries(List<string> rendered)
        {
            var sprites = new List<DressingCatalogue.SpriteEntry>();
            if (HasIconPack)
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { IconPack }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    string relative = path.Substring(IconPack.Length + 1);
                    sprites.Add(new DressingCatalogue.SpriteEntry
                    {
                        key = "Icons/" + relative.Substring(0, relative.Length - Path.GetExtension(relative).Length),
                        sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path),
                    });
                }
            }

            foreach (string icon in rendered)
            {
                string path = $"{RenderedIconFolder}/{icon}.png";
                sprites.Add(new DressingCatalogue.SpriteEntry { key = "Render/" + icon, sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path) });
            }

            sprites.Sort((a, b) => string.CompareOrdinal(a.key, b.key));
            return sprites;
        }

        /// <summary>
        /// Pictures each model in a scene of its own, against the inventory's dark square: looking at its broad side,
        /// long things (weapons, scrolls) laid diagonally with their heavy end (grip, hilt) at the bottom left.
        /// </summary>
        private static List<string> RenderIcons()
        {
            var wanted = new List<(string icon, string path, bool diagonal)>();
            foreach ((string icon, string piece, bool diagonal) in RenderedIcons)
            {
                string path = PiecePath(piece);
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
                {
                    wanted.Add((icon, path, diagonal));
                }
            }

            var rendered = new List<string>();
            if (wanted.Count == 0)
            {
                return rendered;
            }

            EnsureFolder(DressingFolder, "Icons");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.42f, 0.4f);
            var lightObject = new GameObject("IconLight");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.92f, 0.8f);
            light.intensity = 1.3f;
            var cameraObject = new GameObject("IconCamera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = RenderedIconBack;
            camera.orthographic = true;
            var target = new RenderTexture(IconSize, IconSize, 24) { antiAliasing = 8 };
            camera.targetTexture = target;

            foreach ((string icon, string path, bool diagonal) in wanted)
            {
                GameObject model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                foreach (Light own in model.GetComponentsInChildren<Light>(true))
                {
                    own.enabled = false;
                }

                IconView(model.transform, diagonal, out Vector3 centre, out Vector3 right, out Vector3 up, out float halfSize);
                Vector3 forward = Vector3.Cross(right, up);
                camera.transform.SetPositionAndRotation(centre - forward * (halfSize * 6f + 1f), Quaternion.LookRotation(forward, up));
                camera.orthographicSize = halfSize * 1.12f;
                camera.nearClipPlane = 0.01f;
                camera.farClipPlane = halfSize * 12f + 2f;
                lightObject.transform.rotation = Quaternion.LookRotation(forward + up * -0.8f + right * 0.6f, up);
                camera.Render();

                RenderTexture.active = target;
                var picture = new Texture2D(IconSize, IconSize, TextureFormat.RGB24, false);
                picture.ReadPixels(new Rect(0, 0, IconSize, IconSize), 0, 0);
                picture.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes($"{RenderedIconFolder}/{icon}.png", picture.EncodeToPNG());
                Object.DestroyImmediate(picture);
                Object.DestroyImmediate(model);
            }

            camera.targetTexture = null;
            Object.DestroyImmediate(target);
            AssetDatabase.Refresh();
            foreach ((string icon, string _, bool _) in wanted)
            {
                rendered.Add(icon);
                var importer = (TextureImporter)AssetImporter.GetAtPath($"{RenderedIconFolder}/{icon}.png");
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return rendered;
        }

        /// <summary>Where a catalogue piece's prefab lives: "Pirate/Name" in the pirate pack, "Folder/Name" in the dungeon pack.</summary>
        private static string PiecePath(string key) =>
            key.StartsWith("Pirate/") ? PiratePrefabs + "/" + key.Substring(7) + ".prefab" : PackPrefabs + "/" + key + ".prefab";

        /// <summary>How to frame a model for its icon: the view's centre, right and up directions, and half its size on screen.</summary>
        private static void IconView(Transform model, bool diagonal, out Vector3 centre, out Vector3 right, out Vector3 up, out float halfSize)
        {
            var points = new List<Vector3>();
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh != null)
                {
                    foreach (Vector3 vertex in filter.sharedMesh.vertices)
                    {
                        points.Add(model.InverseTransformPoint(filter.transform.TransformPoint(vertex)));
                    }
                }
            }

            var bounds = new Bounds(points.Count > 0 ? points[0] : Vector3.zero, Vector3.zero);
            Vector3 mean = Vector3.zero;
            foreach (Vector3 point in points)
            {
                bounds.Encapsulate(point);
                mean += point;
            }

            mean /= Mathf.Max(1, points.Count);
            centre = bounds.center;

            // Sort the model's axes from longest to shortest.
            Vector3[] axes = { Vector3.right, Vector3.up, Vector3.forward };
            System.Array.Sort(axes, (a, b) => Vector3.Dot(bounds.size, b).CompareTo(Vector3.Dot(bounds.size, a)));
            Vector3 longAxis = axes[0];
            Vector3 midAxis = axes[1];
            if (diagonal)
            {
                // The heavy end (more detail: grip, hilt, stock) goes bottom left, the light end top right.
                if (Vector3.Dot(mean - centre, longAxis) > 0f)
                {
                    longAxis = -longAxis;
                }

                Vector3 side = midAxis == Vector3.up || midAxis == Vector3.forward || midAxis == Vector3.right ? midAxis : -midAxis;
                right = (longAxis - side).normalized;
                up = (longAxis + side).normalized;
            }
            else
            {
                // Upright things stay upright, seen from their broad side.
                up = longAxis == Vector3.up ? Vector3.up : (midAxis == Vector3.up ? Vector3.up : longAxis);
                Vector3 across = up == longAxis ? midAxis : longAxis;

                // A three-quarter view, turned a little towards the thin side, so a book shows its spine.
                right = up == Vector3.up
                    ? (across * Mathf.Cos(35f * Mathf.Deg2Rad) + axes[2] * Mathf.Sin(35f * Mathf.Deg2Rad)).normalized
                    : across;
                if (up != Vector3.up)
                {
                    // Flat things (a closed book) are seen from above at a slant, so their edge shows.
                    up = (up * Mathf.Cos(50f * Mathf.Deg2Rad) + Vector3.up * Mathf.Sin(50f * Mathf.Deg2Rad)).normalized;
                }
            }

            // Always look down on things, never up at them from underneath.
            if (Vector3.Cross(right, up).y > 0.01f)
            {
                right = -right;
            }

            halfSize = 0f;
            foreach (Vector3 point in points)
            {
                Vector3 offset = point - centre;
                halfSize = Mathf.Max(halfSize, Mathf.Abs(Vector3.Dot(offset, right)), Mathf.Abs(Vector3.Dot(offset, up)));
            }

            halfSize = Mathf.Max(halfSize, 0.01f);
        }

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
        private static void DressHeldWeapon(Transform visual, string key, Vector3 position, float pitch, Vector3 scale)
        {
            if (visual == null)
            {
                return;
            }

            var dressing = visual.gameObject.AddComponent<Dressing>();
            dressing.Add(new Dressing.Placement(key, position, 0f, scale) { pitch = pitch, noShadows = true });
            foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.name != "Grip")
                {
                    dressing.Hide(renderer);
                }
            }
        }

        /// <summary>The pistol, cutlass and musket in hand, fitted to their greybox shapes and muzzles.</summary>
        private static void DressHeldWeapons(Transform hand)
        {
            // Flintlock: 0.5 m long, muzzle along +z, grip down; scaled so its muzzle meets the greybox muzzle.
            DressHeldWeapon(hand.Find("Pistol"), "Pirate/Flintlock", new Vector3(0f, 0f, -0.01f), 0f, Vector3.one * 0.8f);
            // Cutlass: blade along +y, knuckle bow towards +z; tipped forward so the blade points ahead, bow below.
            DressHeldWeapon(hand.Find("Cutlass"), "Pirate/Culass2", new Vector3(0f, 0f, 0f), 90f, Vector3.one * 1.15f);
            // Blunderbuss, stretched into a long gun to stand in for the musket, stock to muzzle as the greybox.
            DressHeldWeapon(hand.Find("Musket"), "Pirate/Blunderbuss", new Vector3(0f, -0.02f, 0.14f), 0f, new Vector3(1.25f, 1.25f, 1.69f));
        }

        /// <summary>Names each item's icon and model, and each shared-model weapon's tint. Names only: no pack files are referenced.</summary>
        private static void AssignItemArt()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { Root + "/Data/Items" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = Path.GetFileNameWithoutExtension(path);
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                string icon = ItemIcons.TryGetValue(name, out string i) ? i : null;
                string model = ItemModels.TryGetValue(name, out string m) ? m : null;
                if (item.iconKey != icon || item.worldModel != model)
                {
                    item.iconKey = icon;
                    item.worldModel = model;
                    EditorUtility.SetDirty(item);
                }
            }

            foreach (string guid in AssetDatabase.FindAssets("t:WeaponDefinition", new[] { Root + "/Data/Weapons" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(path);
                Color tint = WeaponTints.TryGetValue(Path.GetFileNameWithoutExtension(path), out Color t) ? t : Color.white;
                if (weapon.modelTint != tint)
                {
                    weapon.modelTint = tint;
                    EditorUtility.SetDirty(weapon);
                }
            }

            AssetDatabase.SaveAssets();
        }
    }
}

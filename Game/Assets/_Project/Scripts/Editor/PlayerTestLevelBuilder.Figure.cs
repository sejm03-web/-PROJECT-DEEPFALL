using System.Collections.Generic;
using System.IO;
using Deepfall.Combat;
using Deepfall.Items;
using Deepfall.Player;
using Deepfall.UI;
using Deepfall.World;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// The body other players are seen as (0.6.10): the GanzSe modular character, trimmed to the pieces the game uses
    /// and kept in the ignored dressing folder, and a jointed greybox person with the same bones for when it is missing.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        private const string CharacterPrefab =
            "Assets/URP GanzSe Free Modular Character Pack/Prefabs/Modular Character/GanzSe Free Modular Character Update 1_1.prefab";
        private const string FigurePath = DressingFolder + "/Figures/Adventurer.prefab";

        private static bool HasCharacterPack => AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPrefab) != null;

        /// <summary>How each piece of armour looks when worn, by item asset name: the pack's type and colour.</summary>
        private static Dictionary<string, byte> ArmourLooks => new Dictionary<string, byte>
        {
            ["LeatherCap"] = FigureGear.Look(5, 1),
            ["MailCoif"] = FigureGear.Look(1, 1),
            ["IronHelm"] = FigureGear.Look(2, 1),
            ["PaddedJerkin"] = FigureGear.Look(6, 1),
            ["MailShirt"] = FigureGear.Look(4, 3),
            ["SteelCuirass"] = FigureGear.Look(2, 1),
            ["Penitent'sMail"] = FigureGear.Look(4, 1),
            ["LeatherGloves"] = FigureGear.Look(4, 2),
            ["PlatedGauntlets"] = FigureGear.Look(1, 1),
            ["LeatherTrousers"] = FigureGear.Look(4, 2),
            ["Greaves"] = FigureGear.Look(2, 1),
            ["WornBoots"] = FigureGear.Look(4, 1),
            ["Iron-shodBoots"] = FigureGear.Look(1, 1),
        };

        private static void AssignArmourLooks()
        {
            foreach (KeyValuePair<string, byte> look in ArmourLooks)
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>($"{Root}/Data/Items/{look.Key}.asset");
                if (item == null)
                {
                    Debug.LogError($"DEEPFALL: no armour called {look.Key} to give a look.");
                }
                else if (item.figureLook != look.Value)
                {
                    item.figureLook = look.Value;
                    EditorUtility.SetDirty(item);
                }
            }
        }

        /// <summary>The pack's character with only the pieces the game puts on it.</summary>
        private static void BuildFigurePrefab()
        {
            if (!HasCharacterPack)
            {
                return;
            }

            var figure = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPrefab));
            PrefabUtility.UnpackPrefabInstance(figure, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            figure.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (Behaviour script in figure.GetComponentsInChildren<Behaviour>(true))
            {
                Object.DestroyImmediate(script);
            }

            foreach (SkinnedMeshRenderer skin in figure.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!IsUsed(skin.name))
                {
                    Object.DestroyImmediate(skin.gameObject);
                    continue;
                }

                skin.updateWhenOffscreen = true;
                skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                skin.gameObject.SetActive(skin.name == "Base Character Mesh");
            }

            EnsureFolder(DressingFolder, "Figures");
            PrefabUtility.SaveAsPrefabAsset(figure, FigurePath);
            Object.DestroyImmediate(figure);
        }

        private static bool IsUsed(string piece)
        {
            if (piece.Contains("Armor"))
            {
                return !piece.StartsWith("Belt") || piece == "Belt Armor Type 5 Color 1";
            }

            bool choice = piece.StartsWith("Hair") || piece.StartsWith("Face Hair");
            return piece == "Base Character Mesh" || (choice ? piece.EndsWith("Color 1") : piece.Contains("Type 1") && (!piece.Contains("Color") || piece.EndsWith("Color 1")));
        }

        private static void AddFigureEntries(List<DressingCatalogue.Entry> entries)
        {
            var prefab = HasCharacterPack ? AssetDatabase.LoadAssetAtPath<GameObject>(FigurePath) : null;
            if (prefab != null)
            {
                entries.Add(new DressingCatalogue.Entry { key = PlayerFigure.ModelKey, prefab = prefab });
            }
        }

        /// <summary>A figure under <paramref name="root"/>: the greybox body, the weapons it can hold and its cape.</summary>
        private static PlayerFigure BuildFigure(GameObject root, LevelMaterials m, bool armed = true, Transform heldFrom = null)
        {
            Transform body = Group("Body", root.transform);
            Transform bones = Group("Greybox", body);
            var clothes = new List<Renderer>();

            Transform Joint(string name, Transform parent, float x, float y, float z)
            {
                Transform joint = new GameObject(name).transform;
                joint.SetParent(parent, false);
                joint.position = new Vector3(x, y, z);
                return joint;
            }

            void Part(string name, Transform joint, Vector3 at, Vector3 size, Material material, bool coloured = false)
            {
                GameObject part = Box(name, joint, joint.InverseTransformPoint(at), size, Quaternion.identity, material);
                if (coloured)
                {
                    clothes.Add(part.GetComponent<Renderer>());
                }
            }

            // Arms held straight out, as the character pack's are at rest.
            Transform hips = Joint("spine_01", bones, 0f, 0.86f, 0f);
            Part("Pelvis", hips, new Vector3(0f, 0.88f, 0f), new Vector3(0.36f, 0.2f, 0.24f), m.Cloth);
            Transform waist = Joint("spine_02", hips, 0f, 1.02f, 0f);
            Part("Belly", waist, new Vector3(0f, 1.06f, 0f), new Vector3(0.36f, 0.24f, 0.23f), m.Cloth, true);
            Transform chest = Joint("spine_04", waist, 0f, 1.22f, 0f);
            Part("Torso", chest, new Vector3(0f, 1.3f, 0f), new Vector3(0.44f, 0.34f, 0.26f), m.Cloth, true);
            Transform neck = Joint("neck", chest, 0f, 1.45f, 0f);
            Transform head = Joint("head", neck, 0f, 1.54f, 0f);
            Part("Face", head, new Vector3(0f, 1.65f, 0f), new Vector3(0.23f, 0.27f, 0.24f), m.Skin);
            Part("Hood", head, new Vector3(0f, 1.77f, -0.02f), new Vector3(0.27f, 0.1f, 0.28f), m.Cloth, true);
            GameObject cloak = Box("Cloak", chest, chest.InverseTransformPoint(new Vector3(0f, 1.05f, -0.16f)), new Vector3(0.46f, 0.8f, 0.05f), Quaternion.identity, m.Cloth);
            clothes.Add(cloak.GetComponent<Renderer>());
            foreach (int side in new[] { -1, 1 })
            {
                string end = side < 0 ? "_l" : "_r";
                Transform upper = Joint("upperarm" + end, chest, side * 0.22f, 1.39f, 0f);
                Part("UpperArm", upper, new Vector3(side * 0.36f, 1.39f, 0f), new Vector3(0.3f, 0.13f, 0.14f), m.Cloth, true);
                Transform fore = Joint("forearm" + end, upper, side * 0.51f, 1.39f, 0f);
                Part("Forearm", fore, new Vector3(side * 0.65f, 1.39f, 0f), new Vector3(0.28f, 0.11f, 0.12f), m.Cloth);
                Transform hand = Joint("hand" + end, fore, side * 0.8f, 1.39f, 0f);
                Part("Hand", hand, new Vector3(side * 0.86f, 1.39f, 0f), new Vector3(0.13f, 0.08f, 0.1f), m.Skin);

                Transform thigh = Joint("upperleg" + end, hips, side * 0.1f, 0.81f, 0f);
                Part("Thigh", thigh, new Vector3(side * 0.1f, 0.63f, 0f), new Vector3(0.16f, 0.38f, 0.17f), m.Cloth);
                Transform shin = Joint("shin" + end, thigh, side * 0.1f, 0.45f, 0f);
                Part("Shin", shin, new Vector3(side * 0.1f, 0.27f, 0f), new Vector3(0.13f, 0.38f, 0.14f), m.Cloth);
                Transform foot = Joint("foot" + end, shin, side * 0.1f, 0.09f, 0f);
                Part("Foot", foot, new Vector3(side * 0.1f, 0.05f, 0.05f), new Vector3(0.12f, 0.1f, 0.26f), m.Wood);
            }

            Transform grip = Group("Grip", body);
            GameObject[] weapons = armed ? CopyHeldWeapons(grip, heldFrom) : new GameObject[0];
            CapeFigure cape = BuildCape(body, cloak, m);
            foreach (Collider part in body.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(part);
            }

            var figure = root.AddComponent<PlayerFigure>();
            figure.Configure(body, bones, clothes.ToArray(), grip, weapons, cape, body.Find("Cape"), m.Cloth);
            GameObject pistol = armed ? weapons[(int)WeaponVisual.Pistol] : null;
            if (pistol != null)
            {
                Transform gripLeft = Group("GripLeft", body);
                GameObject second = Object.Instantiate(pistol, gripLeft, false);
                second.name = "Pistol";
                second.SetActive(false);
                figure.GiveSecondPistol(gripLeft, second);
            }

            return figure;
        }

        /// <summary>The player as others see them, under a lamp of their own, for the inventory screen (0.7.1).</summary>
        private static void BuildFigurePreview(GameObject player, PlayerInventory inventory, PlayerCombat combat, WeaponViewmodel held, LevelMaterials m)
        {
            var stage = new GameObject("FigurePreview");
            var stand = new GameObject("Figure");
            PlayerFigure figure = BuildFigure(stand, m, true, held.transform.Find("WeaponPivot/Hand"));
            stand.transform.SetParent(stage.transform, false);

            var eye = new GameObject("Eye").AddComponent<Camera>();
            eye.transform.SetParent(stage.transform, false);
            eye.transform.localPosition = new Vector3(0f, 1.02f, -4.6f);
            eye.fieldOfView = 26f;
            eye.nearClipPlane = 0.5f;
            eye.farClipPlane = 9f;
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = new Color(0.045f, 0.04f, 0.043f);
            eye.enabled = false;

            var lamp = new GameObject("Lamp").AddComponent<Light>();
            lamp.transform.SetParent(stage.transform, false);
            lamp.transform.localPosition = new Vector3(-1.5f, 2.3f, -2.6f);
            lamp.type = LightType.Point;
            lamp.range = 8f;
            lamp.intensity = 9f;
            lamp.color = new Color(1f, 0.88f, 0.72f);
            lamp.enabled = false;

            stage.transform.SetParent(player.transform, false);
            var preview = stage.AddComponent<FigurePreview>();
            Assign(preview, "figure", figure);
            Assign(preview, "eye", eye);
            Assign(preview, "lamp", lamp);
            Assign(preview, "inventory", inventory);
            Assign(preview, "combat", combat);
            Assign(player.GetComponentInChildren<InventoryScreen>(true), "preview", preview);
        }

        /// <summary>The weapons the player sees in their own hand, for the figure's: the same shapes and models.</summary>
        private static GameObject[] CopyHeldWeapons(Transform grip, Transform hand)
        {
            if (hand == null)
            {
                var player = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                hand = player != null ? player.GetComponentInChildren<WeaponViewmodel>(true).transform.Find("WeaponPivot/Hand") : null;
            }

            var weapons = new GameObject[System.Enum.GetValues(typeof(WeaponVisual)).Length];
            foreach (WeaponVisual visual in System.Enum.GetValues(typeof(WeaponVisual)))
            {
                string name = visual == WeaponVisual.Hammer ? "WarHammer" : visual.ToString();
                Transform held = hand != null && visual != WeaponVisual.Fists ? hand.Find(name) : null;
                if (held == null)
                {
                    if (visual != WeaponVisual.Fists)
                    {
                        Debug.LogError($"DEEPFALL: no {name} in the player's hand to copy for the figure.");
                    }

                    continue;
                }

                GameObject copy = Object.Instantiate(held.gameObject, grip, false);
                copy.name = name;
                foreach (Renderer part in copy.GetComponentsInChildren<Renderer>(true))
                {
                    part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                }

                copy.SetActive(false);
                weapons[(int)visual] = copy;
            }

            return weapons;
        }
    }
}

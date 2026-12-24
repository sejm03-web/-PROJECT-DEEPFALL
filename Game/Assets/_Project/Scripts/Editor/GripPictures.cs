using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Deepfall.Combat;
using Deepfall.Net;
using Deepfall.Player;
using Deepfall.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// How every weapon is held (0.14.6): the player's own view with each hand close up, and what friends see on both builds.
    /// Saved in Builds/Poses/Grips, with a list of what each picture shows.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class GripPictures
    {
        private const int Wide = 432;
        private const int High = 243;
        private const int Columns = 5;

        // The faces with the man's and the woman's build.
        private const int Man = 0;
        private const int Woman = 4;

        private static readonly string[] Melee = { "Dagger", "Cutlass", "Club", "WarHammer" };
        private static readonly string[] Guns = { "FlintlockPistol", "DoubleBarrelPistol", "Musket", "Blunderbuss" };

        private static StringBuilder _list;
        private static StringBuilder _bends;
        /// <summary>Words from only.txt, if it is there: just the pages with one in their name are pictured.</summary>
        private static string[] _only;
        private static string _folder;

        [MenuItem("DEEPFALL/Render Grips")]
        public static void Render()
        {
            _folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", "Poses", "Grips"));
            Directory.CreateDirectory(_folder);
            _list = new StringBuilder();
            _bends = new StringBuilder();
            string only = Path.Combine(_folder, "only.txt");
            _only = File.Exists(only) ? File.ReadAllText(only).Split(new[] { ' ', '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries) : null;
            Own();
            Friends();
            File.WriteAllText(Path.Combine(_folder, "bends.txt"), _bends.ToString());
            File.WriteAllText(Path.Combine(_folder, "list.txt"), _list.ToString());
            Debug.Log("DEEPFALL: grips pictured.");
        }

        private static WeaponDefinition Weapon(string name) => AssetDatabase.LoadAssetAtPath<WeaponDefinition>($"Assets/_Project/Data/Weapons/{name}.asset");

        /// <summary>A page of moments: each a column of pictures, in bands of <see cref="Columns"/>.</summary>
        private sealed class Page
        {
            private readonly string _name;
            private readonly int _deep;
            private readonly Texture2D _sheet;
            private readonly RenderTexture _target;
            private readonly Camera _camera;
            private readonly int _rows;
            private int _moment = -1;
            private int _row;

            public string Label { get; private set; }

            public Page(string name, Camera camera, int moments, int deep)
            {
                _name = name;
                _camera = camera;
                _deep = deep;
                _rows = (moments + Columns - 1) / Columns * deep;
                _sheet = new Texture2D(Wide * Columns, High * _rows, TextureFormat.RGB24, false);
                _sheet.SetPixels32(Enumerable.Repeat(new Color32(24, 24, 28, 255), Wide * Columns * High * _rows).ToArray());
                _target = new RenderTexture(Wide, High, 24) { antiAliasing = 4 };
            }

            public void Moment(string label)
            {
                Label = $"{_name} {label}";
                _moment++;
                _row = 0;
                _list.AppendLine($"{_name}|{_moment % Columns * Wide}|{_moment / Columns * _deep * High}|{label}");
            }

            public void Shoot(GameObject of)
            {
                if (_only != null && !_only.Any(_name.Contains))
                {
                    return;
                }

                foreach (SkinnedMeshRenderer skin in of.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    skin.forceMatrixRecalculationPerRender = true;
                }

                _camera.targetTexture = _target;
                _camera.Render();
                RenderTexture.active = _target;
                int y = _moment / Columns * _deep + _row++;
                _sheet.ReadPixels(new Rect(0, 0, Wide, High), _moment % Columns * Wide, (_rows - 1 - y) * High);
                RenderTexture.active = null;
            }

            public void Save()
            {
                if (_only != null && !_only.Any(_name.Contains))
                {
                    Object.DestroyImmediate(_target);
                    Object.DestroyImmediate(_sheet);
                    return;
                }

                _sheet.Apply();
                File.WriteAllBytes(Path.Combine(_folder, _name + ".png"), _sheet.EncodeToPNG());
                _camera.targetTexture = null;
                Object.DestroyImmediate(_target);
                Object.DestroyImmediate(_sheet);
            }
        }

        private static void Light(Vector3 turn)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(turn);
            RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.6f);
        }

        /// <summary>How each wrist is bent: towards the palm, towards the little finger, and the forearm's turn.</summary>
        private static void Measure(Page page, PlayerFigure figure)
        {
            figure.Wrists(out Vector3 r, out Vector3 l);
            _bends.AppendLine($"{page.Label} | R {r.x:0} {r.y:0} {r.z:0} | L {l.x:0} {l.y:0} {l.z:0}");
        }

        private static Camera Eye(string name, float view)
        {
            var camera = new GameObject(name).AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.2f, 0.21f, 0.24f);
            camera.fieldOfView = view;
            camera.nearClipPlane = 0.01f;
            return camera;
        }

        // ------------------------------------------------------------------ The player's own view

        private static void Own()
        {
            Light(new Vector3(50f, 25f, 0f));
            var player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab"));
            player.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (Dressing dressing in player.GetComponentsInChildren<Dressing>(true))
            {
                dressing.Apply(DressingCatalogue.Active);
            }

            player.GetComponentInChildren<Canvas>().gameObject.SetActive(false);
            // The inventory's figure stands here until the game moves it.
            player.transform.Find("FigurePreview").gameObject.SetActive(false);
            OwnBody body = player.GetComponentInChildren<OwnBody>();
            body.Bind(PlayerFigure.Person);
            PlayerFigure figure = body.Figure;
            WeaponViewmodel view = player.GetComponentInChildren<WeaponViewmodel>();
            Camera eyes = player.GetComponentInChildren<Camera>();
            eyes.transform.parent.parent.localPosition = new Vector3(0f, 1.65f, 0f);
            eyes.clearFlags = CameraClearFlags.SolidColor;
            eyes.backgroundColor = new Color(0.2f, 0.21f, 0.24f);
            Camera near = Eye("Near", 40f);

            void Take(Page page, string label, WeaponDefinition weapon, System.Action set, bool attacking = false, FigureStance stance = 0, float speed = 0f, bool pair = false, string item = null, FigureAct act = FigureAct.ThrowDraw, float time = 1f)
            {
                page.Moment(label);
                figure.Wear(new FigureGear { Weapon = (byte)weapon.visual, Model = (byte)weapon.look, Pair = (byte)(pair ? 1 : 0), LeftModel = (byte)weapon.look });
                set();
                var signal = new FigureSignal { Stance = stance };
                signal.Item = (ushort)DressingCatalogue.Active.NumberOf(item);
                signal.Begin(item != null ? act : attacking ? FigureAct.LightStrike : FigureAct.None, item != null ? 1f : 0.2f);
                figure.Preview(signal, FigureAct.None, time, Vector3.forward * speed, 0.15f);
                if (item != null)
                {
                    // The weapon is moved aside by the body, and the body then follows it.
                    set();
                    figure.Preview(signal, FigureAct.None, time, Vector3.forward * speed, 0.15f);
                }

                Measure(page, figure);
                near.CopyFrom(eyes);
                near.targetTexture = null;
                page.Shoot(player);
                figure.OwnPalms(out Vector3 right, out Vector3 left);
                Close(right, new Vector3(0.36f, 0.14f, 0.1f));
                page.Shoot(player);
                Close(left, new Vector3(-0.36f, 0.14f, 0.1f));
                page.Shoot(player);
            }

            void Close(Vector3 on, Vector3 from)
            {
                near.fieldOfView = 42f;
                near.nearClipPlane = 0.01f;
                near.transform.position = on + from;
                near.transform.LookAt(on);
            }

            foreach (string name in Melee)
            {
                WeaponDefinition w = Weapon(name);
                var page = new Page($"1_own_{name}", near, 4 + w.lightCombo.Length * 2, 3);
                Take(page, "At rest", w, () => view.Preview(w, w.Idle, false, false));
                Take(page, "Running", w, () => view.Preview(w, w.Idle, false, false), false, FigureStance.Sprinting, 5.6f);
                Take(page, "Blocking", w, () => view.Preview(w, w.Guard, false, false));
                int blow = 1;
                foreach (SwingPath swing in w.lightCombo)
                {
                    Take(page, $"Blow {blow}: drawn back", w, () => view.Preview(w, swing.startPose, swing.OffHand, true), true);
                    Take(page, $"Blow {blow}: half way", w, () => view.Preview(w, SwingMotion.At(swing, 0.5f), swing.OffHand, true), true);
                    blow++;
                }

                Take(page, "Heavy blow: raised", w, () => view.Preview(w, w.heavy.startPose, false, true), true);
                page.Save();
            }

            foreach (string name in Guns)
            {
                WeaponDefinition w = Weapon(name);
                var page = new Page($"2_own_{name}", near, 3 + w.firearm.reloadStages.Length * 2, 3);
                Take(page, "At rest", w, () => view.Preview(w, w.Idle, false, false));
                Take(page, "Running", w, () => view.Preview(w, w.Idle, false, false), false, FigureStance.Sprinting, 5.6f);
                Take(page, "Aiming", w, () => view.Preview(w, w.Guard, false, false));
                foreach (ReloadStage stage in w.firearm.reloadStages)
                {
                    foreach (float t in new[] { 0.35f, 0.65f })
                    {
                        Take(page, $"{stage.name} {t * 100f:0}%", w, () => view.Preview(w, default, false, false, stage.action, t));
                    }
                }

                page.Save();
            }

            WeaponDefinition pistol = Weapon("FlintlockPistol");
            string[] thrown = { "Firebomb", "ThrowingKnife", "SmokeBomb", "PowderGrenade", "HolyWater", "Rock", "ThrowingAxe", "EmptyBottle", "Javelin", "HuntingSpear" };
            WeaponDefinition blade = Weapon("Cutlass");
            var throwing = new Page("3_own_Throwing", near, thrown.Length + 5, 3);
            foreach (string name in thrown)
            {
                Take(throwing, name, blade, () => view.Preview(blade, blade.Idle, false, false), item: "Model/" + name);
            }

            foreach ((FigureAct act, float t) in new[] { (FigureAct.ThrowDraw, 0.3f), (FigureAct.ThrowDraw, 0.55f), (FigureAct.ThrowLoose, 0.1f), (FigureAct.ThrowLoose, 0.26f), (FigureAct.ThrowLoose, 0.5f) })
            {
                Take(throwing, $"Firebomb: {act} {t * 100f:0}%", blade, () => view.Preview(blade, blade.Idle, false, false), item: "Model/Firebomb", act: act, time: t);
            }

            throwing.Save();

            // Drinking, winding and pressing, and the tools of the inventory for good measure (0.15.2).
            string[] used = { "HealthPotion", "StrongPotion", "Bandage", "Cloth", "ArmourPatches", "CleaningKit", "Whetstone" };
            var using_ = new Page("3_own_Using", near, 5 + 5 + used.Length - 2, 3);
            foreach (string name in used)
            {
                foreach (float t in name == "HealthPotion" || name == "Bandage" ? new[] { 0.16f, 0.24f, 0.34f, 0.5f, 0.7f } : new[] { 0.45f })
                {
                    Take(using_, $"{name} {t * 100f:0}%", blade, () => view.Preview(blade, blade.Idle, false, false), item: "Model/" + name, act: FigureAct.UseItem, time: t);
                }
            }

            using_.Save();

            var mending = new Page("3_own_Mending", near, 8, 3);
            foreach ((string held, string with, float t) in new[] { ("Cutlass", "Whetstone", 0.33f), ("Cutlass", "Whetstone", 0.45f), ("Dagger", "Whetstone", 0.4f), ("WarHammer", "CleaningKit", 0.4f), ("FlintlockPistol", "CleaningKit", 0.4f), ("Musket", "CleaningKit", 0.33f), ("Musket", "CleaningKit", 0.45f), ("Musket", "Bandage", 0.4f) })
            {
                WeaponDefinition w = Weapon(held);
                Take(mending, $"{held}, {with} {t * 100f:0}%", w, () => view.Preview(w, w.Idle, false, false), item: "Model/" + with, act: FigureAct.UseItem, time: t);
            }

            mending.Save();

            var both = new Page("3_own_TwoPistols", near, 1 + pistol.firearm.reloadStages.Length * 2, 3);
            Take(both, "At rest", pistol, () => view.PreviewPair(pistol), pair: true);
            foreach (bool leftGun in new[] { false, true })
            {
                foreach (ReloadStage stage in pistol.firearm.reloadStages)
                {
                    Take(both, $"{(leftGun ? "Left" : "Right")} gun: {stage.name}", pistol, () => view.PreviewPair(pistol, leftGun, stage.action, 0.55f), pair: true);
                }
            }

            both.Save();

            // Every other weapon at rest, since each has a grip of its own shape.
            string[] others = AssetDatabase.FindAssets("t:WeaponDefinition", new[] { "Assets/_Project/Data/Weapons" })
                .Select(guid => Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(name => !Melee.Contains(name) && !Guns.Contains(name)).OrderBy(name => name).ToArray();
            var rest = new Page("4_own_Others", near, others.Length, 3);
            foreach (string name in others)
            {
                WeaponDefinition w = Weapon(name);
                Take(rest, name, w, () => view.Preview(w, w.Idle, false, false));
            }

            rest.Save();
        }

        // ------------------------------------------------------------------ What friends see

        private static void Friends()
        {
            Light(new Vector3(45f, -150f, 0f));
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(20f, 1f, 20f);
            var avatar = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/CoopAvatar.prefab"));
            PlayerFigure figure = avatar.GetComponent<PlayerFigure>();
            figure.Bind(PlayerFigure.Person);
            foreach (Dressing dressing in avatar.GetComponentsInChildren<Dressing>(true))
            {
                dressing.Apply(DressingCatalogue.Active);
            }

            Camera camera = Eye("Camera", 40f);

            void Take(Page page, string label, FigureAct act, float time, FigureAct before = FigureAct.None, FigureStance stance = 0, float speed = 0f, ReloadAction step = ReloadAction.Powder, string item = null)
            {
                page.Moment(label);
                var signal = new FigureSignal { Stance = stance, Step = (byte)step, Item = (ushort)DressingCatalogue.Active.NumberOf(item) };
                signal.Begin(act, act == FigureAct.None ? 0.2f : 1f);
                figure.Preview(signal, before, time, Vector3.forward * speed, 0.15f);
                Measure(page, figure);
                figure.Cape.Settle();
                Look(new Vector3(1.1f, 1.35f, 2.4f), new Vector3(0f, 1.1f, 0f));
                page.Shoot(avatar);
                Look(new Vector3(2.6f, 1.35f, 0.3f), new Vector3(0f, 1.1f, 0.1f));
                page.Shoot(avatar);
                Look(figure.RightHand + new Vector3(0.42f, 0.16f, 0.26f), figure.RightHand);
                page.Shoot(avatar);
                Look(figure.LeftHand + new Vector3(-0.42f, 0.16f, 0.26f), figure.LeftHand);
                page.Shoot(avatar);
            }

            void Look(Vector3 from, Vector3 to)
            {
                camera.transform.position = from;
                camera.transform.LookAt(to);
            }

            var others = new Page("5_friend_Using", camera, 10, 4);
            figure.Colour(CoopAvatar.Colours[1], Man);
            figure.Cape.Show(null);
            foreach ((string held, string with, FigureAct act, float t) in new[]
                     {
                         ("Cutlass", "HealthPotion", FigureAct.UseItem, 0.24f), ("Cutlass", "HealthPotion", FigureAct.UseItem, 0.48f), ("Cutlass", "Bandage", FigureAct.UseItem, 0.34f), ("Cutlass", "ArmourPatches", FigureAct.UseItem, 0.45f),
                         ("Cutlass", "Whetstone", FigureAct.UseItem, 0.4f), ("Musket", "CleaningKit", FigureAct.UseItem, 0.4f), ("FlintlockPistol", "CleaningKit", FigureAct.UseItem, 0.4f),
                         ("Cutlass", "ThrowingAxe", FigureAct.ThrowDraw, 1f), ("Cutlass", "Javelin", FigureAct.ThrowDraw, 1f), ("Cutlass", "Rock", FigureAct.ThrowLoose, 0.15f),
                     })
            {
                WeaponDefinition w = Weapon(held);
                figure.Wear(new FigureGear { Weapon = (byte)w.visual, Model = (byte)w.look });
                Take(others, $"{held}, {with} {act} {t * 100f:0}%", act, t, item: "Model/" + with);
            }

            others.Save();

            foreach ((int face, string build) in new[] { (Man, "man"), (Woman, "woman") })
            {
                figure.Colour(CoopAvatar.Colours[1], face);
                figure.Cape.Show(null);
                foreach (string name in Melee.Concat(Guns).Append("TwoPistols"))
                {
                    bool pair = name == "TwoPistols", gun = pair || Guns.Contains(name);
                    WeaponDefinition w = Weapon(pair ? "FlintlockPistol" : name);
                    figure.Wear(new FigureGear { Weapon = (byte)w.visual, Model = (byte)w.look, Pair = (byte)(pair ? 1 : 0), LeftModel = (byte)w.look });
                    var page = new Page($"5_friend_{build}_{name}", camera, pair ? 12 : gun ? 4 + w.firearm.reloadStages.Length * 2 : 10, 4);
                    Take(page, "At rest", FigureAct.None, 1f);
                    Take(page, "Running", FigureAct.None, 1f, stance: FigureStance.Sprinting, speed: 5.6f);
                    if (gun)
                    {
                        if (!pair)
                        {
                            Take(page, "Aiming", FigureAct.Aim, 1f);
                        }

                        Take(page, "Firing", FigureAct.Fire, 0.07f, FigureAct.Aim);
                        if (pair)
                        {
                            Take(page, "Firing the left", FigureAct.FireLeft, 0.07f);
                        }

                        foreach (ReloadStage stage in w.firearm.reloadStages)
                        {
                            foreach (float t in pair ? new[] { 0.55f } : new[] { 0.35f, 0.65f })
                            {
                                Take(page, $"{stage.name} {t * 100f:0}%", FigureAct.Reload, t, FigureAct.Reload, step: stage.action);
                            }
                        }

                        if (pair)
                        {
                            foreach (ReloadStage stage in w.firearm.reloadStages)
                            {
                                Take(page, $"Left: {stage.name}", FigureAct.ReloadLeft, 0.55f, FigureAct.ReloadLeft, step: stage.action);
                            }
                        }
                    }
                    else
                    {
                        Take(page, "Blocking", FigureAct.Block, 1f);
                        Take(page, "Light blow: drawn back", FigureAct.LightWindUp, 1f);
                        Take(page, "Light blow: half way", FigureAct.LightStrike, 0.5f, FigureAct.LightWindUp);
                        Take(page, "Light blow: end", FigureAct.LightStrike, 1f, FigureAct.LightWindUp);
                        Take(page, "Heavy blow: raised", FigureAct.HeavyWindUp, 1f);
                        Take(page, "Heavy blow: half way", FigureAct.HeavyStrike, 0.5f, FigureAct.HeavyWindUp);
                        Take(page, "Throwing: drawn back", FigureAct.ThrowDraw, 1f, item: "Model/Firebomb");
                        Take(page, "Using an item", FigureAct.UseItem, 0.5f, item: "Model/Bandage");
                    }

                    page.Save();
                }
            }
        }
    }
}

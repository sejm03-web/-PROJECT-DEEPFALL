using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Deepfall.Combat;
using Deepfall.Enemies;
using Deepfall.Hub;
using Deepfall.Player;
using Deepfall.Progression;
using Deepfall.UI;
using Deepfall.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// The pictures the hub's menus show (0.19.5): every area at each of its levels, the portals broken and mended, each
    /// decoration in its place, the foes of the ring and who keeps a table. Taken from the built hub and the built enemies,
    /// so they always match what stands there. Saved in Resources/UI/Places, under the names in <see cref="PlaceArt"/>.
    /// </summary>
    public static class MenuPictures
    {
        private const string Folder = "Assets/_Project/Resources/UI/Places";
        private const string Hub = "Assets/_Project/Scenes/Hub.unity";

        private static Camera _camera;

        /// <summary>Takes them all. The hub and the enemies must have been built.</summary>
        public static void Take()
        {
            Directory.CreateDirectory(Folder);
            var taken = new HashSet<string>();
            TakeHub(taken);
            TakeFoes(taken);
            foreach (string old in Directory.GetFiles(Folder, "*.jpg").Where(f => !taken.Contains(Path.GetFileNameWithoutExtension(f))))
            {
                AssetDatabase.DeleteAsset($"{Folder}/{Path.GetFileName(old)}");
            }

            AssetDatabase.Refresh();
            Debug.Log($"DEEPFALL: {taken.Count} pictures for the menus.");
        }

        private static void TakeHub(HashSet<string> taken)
        {
            EditorSceneManager.OpenScene(Hub, OpenSceneMode.Single);
            var catalogue = Resources.Load<DressingCatalogue>(DressingCatalogue.ResourcePath);
            foreach (Dressing dressing in All<Dressing>())
            {
                dressing.Apply(catalogue);
            }

            foreach (Camera other in All<Camera>())
            {
                other.enabled = false;
            }

            // The player's own hands and lantern would be in the way.
            All<PlayerMotor>().First().gameObject.SetActive(false);
            All<CaveStage>().First().Show(8, 0f);
            CavernSky sky = All<CavernSky>().First();
            foreach (HubPerson person in All<HubPerson>())
            {
                Loosen(person);
                person.Pose(1.1f, 0f, person.transform.TransformPoint(new Vector3(0f, 1.6f, -30f)));
            }

            Ready(RenderSettings.fogColor);
            void Shoot(string name, int wide, int high, Vector3 from, Vector3 to, float view)
            {
                sky.transform.position = from;
                Take(taken, name, wide, high, from, to, view);
            }

            AreaSite[] sites = All<AreaSite>();
            StationLook[] stations = All<StationLook>();
            TrophyMount[] trophies = All<TrophyMount>();
            void Level(int level)
            {
                Array.ForEach(sites, site => site.Show(level, false));
                Array.ForEach(stations, look => look.Show(level));
                Array.ForEach(trophies, mount => mount.Show(level));
            }

            for (int level = 0; level <= AreaRules.MaxLevel; level++)
            {
                Level(level);
                foreach (AreaSite site in sites.Where(site => PlaceArt.IsShown(site.Area, level)))
                {
                    Bounds bounds = Round(level == 0 ? site.Ruin : site.gameObject);
                    Vector3 middle = bounds.center, way = new Vector3(middle.x, 0f, middle.z).normalized;
                    float foot = site.transform.position.y;
                    if (level == 0)
                    {
                        var heap = new Vector3(middle.x, foot, middle.z);
                        Shoot(PlaceArt.Area(site.Area, level), 896, 588, heap - way * 6.2f + Vector3.up * 1.7f, heap + Vector3.up * 1.9f, 62f);
                        continue;
                    }

                    // From just before its doorway, which stands at the same place in each.
                    float side = Mathf.Sign(site.transform.InverseTransformPoint(middle).x);
                    Shoot(PlaceArt.Area(site.Area, level), 896, 588, site.transform.TransformPoint(new Vector3(side * 6.1f, 2.1f, 0f)), site.transform.TransformPoint(new Vector3(side * 12f, 1.35f, 0f)), 72f);
                }
            }

            // The board of records stands right before one of the portals.
            foreach (Transform board in All<Transform>().Where(t => t.name.Contains("RecordsBoard")).ToArray())
            {
                board.gameObject.SetActive(false);
            }

            foreach (Expedition expedition in ExpeditionRules.All)
            {
                Transform gate = All<Transform>().First(t => t.name == "Gate_" + expedition.Name && t.Find("Open") != null);
                foreach (bool open in new[] { false, true })
                {
                    gate.Find("Open").gameObject.SetActive(open);
                    gate.Find("Broken").gameObject.SetActive(!open);
                    if (open || expedition.Cost != null)
                    {
                        Shoot(PlaceArt.Gate(expedition.Name, open), 896, 588, gate.TransformPoint(new Vector3(-0.7f, 1.7f, -3.7f)), gate.TransformPoint(new Vector3(0f, 1.85f, 0f)), 64f);
                    }
                }
            }

            foreach (string name in PlaceArt.People)
            {
                // At their own place, not while they waited for it to be restored.
                HubPerson person = All<HubPerson>().Where(p => p.GetComponentsInParent<Transform>(true).Any(t => t.name.StartsWith("Npc_") && t.name.Contains(name)))
                    .OrderBy(p => p.GetComponentInParent<HubNpc>(true)?.Station is AreaSign ? 1 : 0).First();
                foreach (Transform above in person.GetComponentsInParent<Transform>(true))
                {
                    above.gameObject.SetActive(true);
                }

                Transform t = person.transform;
                Vector3 eye = t.TransformPoint(new Vector3(0.42f, 1.62f, 1.35f));
                person.Pose(1.1f, 0f, eye);
                Transform head = person.GetComponentsInChildren<Transform>().First(b => b.name == "spine.005");
                Shoot(PlaceArt.Person(name), 512, 672, eye, head.position - Vector3.up * 0.12f, 42f);
            }

            Transform[] crates = All<Transform>().Where(t => t.name == "SealedCrate").OrderBy(t => t.localPosition.x).ToArray();
            for (int i = 0; i < crates.Length; i++)
            {
                Transform den = crates[i].parent;
                Vector3 at = crates[i].localPosition + Vector3.up * 0.12f;
                Shoot(PlaceArt.Crate(i), 512, 336, den.TransformPoint(at + new Vector3(0.12f - i * 0.12f, 0.24f, -0.78f)), den.TransformPoint(at), 42f);
            }

            TakeDecor(Shoot);
        }

        /// <summary>Each decoration where it stands, in the first area that has a place for it.</summary>
        private static void TakeDecor(Action<string, int, int, Vector3, Vector3, float> shoot)
        {
            foreach (DecorKind kind in Enum.GetValues(typeof(DecorKind)))
            {
                Area? area = kind == DecorKind.Standards ? Area.Training : kind == DecorKind.Doorway || kind == DecorKind.Rug || kind == DecorKind.Lamp ? Area.TrophyHall : (Area?)null;
                DecorSite site = All<DecorSite>().First(s => s.Place == DecorRules.PlaceOf(area, kind));
                Transform of = area == null ? null : All<AreaSite>().First(s => s.Area == area).transform;
                (Vector3 at, Vector3 to, float view) = kind switch
                {
                    DecorKind.Doorway => (new Vector3(2.6f, 1.9f, 0f), new Vector3(8.5f, 1.7f, 0f), 66f),
                    DecorKind.Rug => (new Vector3(7.9f, 2.5f, 0f), new Vector3(10.6f, 0f, 0f), 62f),
                    DecorKind.Lamp => (new Vector3(8.4f, 1.8f, 0.3f), new Vector3(10.9f, 3.1f, 0f), 52f),
                    DecorKind.Standards => (new Vector3(9.5f, 1.8f, 0f), new Vector3(18f, 3.2f, 0f), 56f),
                    DecorKind.Paving => (new Vector3(0f, 8.6f, -8.6f), new Vector3(0f, 0f, -0.6f), 60f),
                    DecorKind.Strings => (new Vector3(0.6f, 2.6f, -8f), new Vector3(0f, 5.2f, 1f), 74f),
                    _ => (new Vector3(0.8f, 1.9f, -7.6f), new Vector3(0f, 2.3f, 0f), 50f),
                };
                for (int style = 0; style <= DecorRules.Of(kind).Length; style++)
                {
                    site.Show(style);
                    shoot(PlaceArt.Decor(kind, style), 512, 336, of != null ? of.TransformPoint(at) : at, of != null ? of.TransformPoint(to) : to, view);
                }

                site.Show(0);
            }
        }

        /// <summary>Those who can be fought in the ring, close to and by firelight.</summary>
        private static void TakeFoes(HashSet<string> taken)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientLight = new Color(0.3f, 0.33f, 0.4f);
            foreach ((Vector3 angles, Color colour, float bright) in new[]
                     {
                         (new Vector3(32f, 215f, 0f), new Color(1f, 0.78f, 0.55f), 1.9f),
                         (new Vector3(25f, 20f, 0f), new Color(0.5f, 0.68f, 1f), 1.1f),
                     })
            {
                Light light = new GameObject("Light").AddComponent<Light>();
                light.type = LightType.Directional;
                light.color = colour;
                light.intensity = bright;
                light.transform.rotation = Quaternion.Euler(angles);
            }

            Ready(new Color(0.045f, 0.045f, 0.055f));
            foreach ((string enemy, _, _) in SparringRules.Foes)
            {
                GameObject foe = Stand(enemy, out Vector3 face);
                (float up, float away, float turn) = enemy switch
                {
                    "TunnelHound" => (0.02f, 1.5f, 40f),
                    "BloatedCrawler" => (0f, 2f, 28f),
                    "GraveWarden" => (0.02f, 1.75f, 24f),
                    "BarrowKnight" => (-0.06f, 1.3f, 24f),
                    "CarrionAbbot" => (0.08f, 1.7f, 24f),
                    _ => (-0.05f, 1.15f, 24f),
                };
                face += Vector3.up * up;
                Take(taken, PlaceArt.Foe(enemy), 384, 384, face + Quaternion.Euler(-4f, turn, 0f) * Vector3.forward * away, face, 35f);
                Object.DestroyImmediate(foe);
            }
        }

        /// <summary>An enemy as it stands in the game, with its eyes lit. In the game it puts on its painted body only as it wakes.</summary>
        private static GameObject Stand(string enemy, out Vector3 face)
        {
            var foe = new GameObject(enemy);
            var painted = AssetDatabase.LoadAssetAtPath<GameObject>(OwnMonsters.PrefabPath(enemy));
            var definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"Assets/_Project/Data/Enemies/{enemy}.asset");
            (float tall, float eyes) = enemy switch
            {
                "Brigand" => (1.93f, 1.66f), "GraveWarden" => (2.32f, 2.02f), "CarrionAbbot" => (2.62f, 2.28f), "BarrowKnight" => (2.05f, 1.86f),
                "TunnelHound" => (PlayerTestLevelBuilder.HoundHeight, 0.7f), _ => (1.8f, 1.62f),
            };
            if (enemy == "BloatedCrawler" || painted == null || definition == null)
            {
                GameObject whole = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/{enemy}.prefab"), foe.transform);
                foreach (Dressing dressing in whole.GetComponentsInChildren<Dressing>())
                {
                    dressing.Apply(DressingCatalogue.Active);
                }

                new Embers(Array.FindAll(whole.GetComponentsInChildren<Renderer>(), Embers.IsEye), enemy).Show(Embers.Roused);
                face = new Vector3(0f, 0.42f, 0.35f);
                return foe;
            }

            Transform body = new GameObject("Body").transform;
            body.SetParent(foe.transform, false);
            Transform model = Object.Instantiate(painted, body, false).transform;
            var sockets = model.GetComponent<MonsterEyes>();
            if (sockets != null && sockets.Height > 0.1f)
            {
                model.localScale *= tall / sockets.Height;
            }

            foreach (SkinnedMeshRenderer skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                skin.forceMatrixRecalculationPerRender = true;
            }

            bool prowls = enemy == "TunnelHound";
            Transform look = new GameObject("Eyes").transform;
            look.SetParent(body, false);
            look.localPosition = new Vector3(0f, eyes, prowls ? 0.55f : 0f);
            Transform pivot = new GameObject("WeaponPivot").transform;
            pivot.SetParent(look, false);
            pivot.localPosition = definition.weapon.pivotOffset + definition.idlePose.offset;
            pivot.localRotation = Quaternion.Euler(definition.idlePose.pitch, definition.idlePose.yaw, definition.idlePose.roll);
            Transform grip = new GameObject("Hand").transform;
            grip.SetParent(pivot, false);
            grip.localPosition = new Vector3(0f, 0f, definition.idlePose.extension);
            EnemyRig rig = EnemyRig.Attach(null, body, grip, model, foe);
            if (rig != null)
            {
                rig.Prowl = prowls;
                rig.HoldsPistol = definition.hasFirearm;
                rig.SupportHand = definition.idlePose.supportHand;
                rig.ProwlShift = prowls ? PlayerTestLevelBuilder.HoundShift : 0f;
                rig.Preview(EnemyState.Idle, AttackPhase.None, 0f, 0f, 0f, false, 0f, 0.18f);
            }

            face = look.position;
            if (sockets != null && sockets.Head != null)
            {
                var glow = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Greybox_HollowEyes.mat");
                var lit = new List<Renderer>();
                foreach (Vector3 socket in new[] { sockets.Left, sockets.Right })
                {
                    GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    eye.name = "Eye_" + lit.Count;
                    lit.Add(eye.GetComponent<Renderer>());
                    lit[lit.Count - 1].sharedMaterial = glow;
                    eye.transform.SetParent(sockets.Head, false);
                    eye.transform.localPosition = socket;
                    eye.transform.rotation = body.rotation;
                    Vector3 lossy = sockets.Head.lossyScale;
                    float size = sockets.Size * model.localScale.x;
                    eye.transform.localScale = new Vector3(size / lossy.x, size / lossy.y, size / lossy.z);
                }

                new Embers(lit.ToArray(), enemy).Show(Embers.Roused);
                face = sockets.Head.TransformPoint((sockets.Left + sockets.Right) * 0.5f);
            }

            return foe;
        }

        private static void Loosen(HubPerson person)
        {
            foreach (SkinnedMeshRenderer skin in person.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                skin.forceMatrixRecalculationPerRender = true;
            }
        }

        private static T[] All<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Include);

        private static Bounds Round(GameObject thing)
        {
            Renderer[] parts = thing.GetComponentsInChildren<Renderer>();
            Bounds bounds = parts[0].bounds;
            foreach (Renderer part in parts)
            {
                bounds.Encapsulate(part.bounds);
            }

            return bounds;
        }

        private static void Ready(Color behind)
        {
            _camera = new GameObject("Camera").AddComponent<Camera>();
            _camera.nearClipPlane = 0.05f;
            _camera.farClipPlane = 400f;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = behind;
            PlayerTestLevelBuilder.Graded(_camera);
        }

        private static void Take(HashSet<string> taken, string name, int wide, int high, Vector3 from, Vector3 to, float view)
        {
            var target = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
            _camera.targetTexture = target;
            _camera.fieldOfView = view;
            _camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
            _camera.Render();
            if (taken.Count == 0)
            {
                DynamicGI.UpdateEnvironment();
                _camera.Render();
            }

            RenderTexture.active = target;
            var picture = new Texture2D(wide, high, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, wide, high), 0, 0);
            RenderTexture.active = null;
            _camera.targetTexture = null;
            File.WriteAllBytes($"{Folder}/{name}.jpg", picture.EncodeToJPG(90));
            taken.Add(name);
            Object.DestroyImmediate(picture);
            Object.DestroyImmediate(target);
        }
    }
}

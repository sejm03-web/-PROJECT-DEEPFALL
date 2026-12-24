using System.Collections.Generic;
using System.IO;
using Deepfall.Combat;
using Deepfall.Items;
using Deepfall.Player;
using Deepfall.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Pictures of every item for the inventory, hotbar and tooltips (0.6.16), taken of what the player really sees:
    /// armour from the pieces worn on the body, weapons as held (with their tint), treasure from its model in the
    /// dungeon, and simple shapes (<see cref="ItemShapes"/>) for the rest. See-through behind, and cut close to the item;
    /// long things stand upright or lie flat as they do in the grid. Saved in the ignored dressing folder.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        private const string PictureFolder = DressingFolder + "/Items";
        private const string PictureKey = "Item/";
        private const int PictureSize = 512;

        /// <summary>How models are turned to face the viewer, by item: degrees applied to the model as it stands.</summary>
        private static Dictionary<string, Vector3> PictureTurns => new Dictionary<string, Vector3>
        {
            ["AncientRelic"] = new Vector3(-12f, 20f, 0f),
            ["BoneCharm"] = new Vector3(-8f, 205f, 0f),
            ["ExpeditionJournal"] = new Vector3(-10f, 125f, 0f),
            ["WaterloggedHymnal"] = new Vector3(-10f, 125f, 0f),
            ["GarrisonRoll"] = new Vector3(-62f, 0f, 0f),
            ["DrownedLedger"] = new Vector3(-10f, 125f, 0f),
            ["SmugglersChart"] = new Vector3(-62f, 0f, 0f),
        };

        [MenuItem("DEEPFALL/Render Item Pictures")]
        public static void RenderItemPictures()
        {
            var catalogue = AssetDatabase.LoadAssetAtPath<DressingCatalogue>(DressingCataloguePath);
            if (catalogue == null)
            {
                Debug.Log("DEEPFALL: no art packs, so items keep their colours instead of pictures.");
                return;
            }

            // Wait for each shader, or the first picture to use it comes out blank.
            ShaderUtil.allowAsyncCompilation = false;
            EnsureFolder(DressingFolder, "Items");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            catalogue = AssetDatabase.LoadAssetAtPath<DressingCatalogue>(DressingCataloguePath);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.36f, 0.35f, 0.38f);
            PictureLight(new Vector3(38f, 32f, 0f), new Color(1f, 0.9f, 0.76f), 1.7f);
            PictureLight(new Vector3(-12f, -128f, 0f), new Color(0.6f, 0.72f, 1f), 1.1f);
            var camera = new GameObject("PictureCamera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.orthographic = true;
            camera.allowHDR = false;
            camera.nearClipPlane = 0.01f;

            // The first picture an empty scene takes has the wrong colours: take one of nothing much and throw it away.
            GameObject trial = ItemShapes.Build("Rock");
            Object.DestroyImmediate(TakePicture(camera, trial));
            Object.DestroyImmediate(trial);

            // Pictures from before 0.6.16.
            AssetDatabase.DeleteAsset(DressingFolder + "/Icons");

            EnsureFolder(DressingFolder, "Models");
            MakeHollowWeapons();
            MakeHeldItems();
            var names = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { Root + "/Data/Items" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = Path.GetFileNameWithoutExtension(path);
                GameObject subject = PictureSubject(AssetDatabase.LoadAssetAtPath<ItemDefinition>(path), name, catalogue);
                if (subject == null)
                {
                    Debug.LogError($"DEEPFALL: nothing to picture {name} with.");
                    continue;
                }

                Texture2D picture = TakePicture(camera, subject);
                File.WriteAllBytes($"{PictureFolder}/{name}.png", picture.EncodeToPNG());
                Object.DestroyImmediate(picture);
                Object.DestroyImmediate(subject);
                MakeItemModel(AssetDatabase.LoadAssetAtPath<ItemDefinition>(path), name, catalogue);
                names.Add(name);
            }

            AssetDatabase.Refresh();
            foreach (string name in names)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath($"{PictureFolder}/{name}.png");
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.textureType = TextureImporterType.Sprite;
                settings.spriteMode = (int)SpriteImportMode.Single;
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.npotScale = TextureImporterNPOTScale.None;
                settings.alphaIsTransparency = true;
                // Shown far smaller than taken: mipmaps keep the edges clean.
                settings.mipmapEnabled = true;
                settings.filterMode = FilterMode.Trilinear;
                settings.wrapMode = TextureWrapMode.Clamp;
                importer.SetTextureSettings(settings);
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }

            catalogue = AssetDatabase.LoadAssetAtPath<DressingCatalogue>(DressingCataloguePath);
            catalogue.SetSprites(BuildPictureEntries().ToArray());
            var entries = new List<DressingCatalogue.Entry>(catalogue.Entries);
            AddModelEntries(entries);
            catalogue.SetEntries(entries.ToArray());
            EditorUtility.SetDirty(catalogue);
            foreach (string name in names)
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>($"{Root}/Data/Items/{name}.asset");
                if (item.iconKey != PictureKey + name)
                {
                    item.iconKey = PictureKey + name;
                    EditorUtility.SetDirty(item);
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"DEEPFALL: pictured {names.Count} items.");
        }

        /// <summary>The pictures already taken, as "Item/Name".</summary>
        private static List<DressingCatalogue.SpriteEntry> BuildPictureEntries()
        {
            var sprites = new List<DressingCatalogue.SpriteEntry>();
            if (AssetDatabase.IsValidFolder(PictureFolder))
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { PictureFolder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    sprites.Add(new DressingCatalogue.SpriteEntry
                    {
                        key = PictureKey + Path.GetFileNameWithoutExtension(path),
                        sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path),
                    });
                }
            }

            sprites.Sort((a, b) => string.CompareOrdinal(a.key, b.key));
            return sprites;
        }

        private static void PictureLight(Vector3 turn, Color colour, float strength)
        {
            var light = new GameObject("PictureLight").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(turn);
            light.color = colour;
            light.intensity = strength;
            light.shadows = LightShadows.None;
        }

        // ------------------------------------------------------------ What is pictured

        private static GameObject PictureSubject(ItemDefinition item, string name, DressingCatalogue catalogue)
        {
            var stand = new GameObject(name);
            GameObject model = item.figureLook != 0 ? WornPiece(item) : null;
            if (model == null)
            {
                model = ItemShapes.Build(name);
            }

            if (model == null && item.weapon != null)
            {
                model = HeldModel(item.weapon, item.width > item.height);
            }

            if (model == null)
            {
                GameObject prefab = ModelFor(name, catalogue);
                if (prefab != null)
                {
                    model = Object.Instantiate(prefab);
                    model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    model = Turned(model, Quaternion.Euler(PictureTurns.TryGetValue(name, out Vector3 turn) ? turn : new Vector3(-14f, 28f, 0f)));
                }
            }

            if (model == null)
            {
                Object.DestroyImmediate(stand);
                return null;
            }

            model.transform.SetParent(stand.transform, true);
            foreach (Light own in stand.GetComponentsInChildren<Light>(true))
            {
                own.enabled = false;
            }

            return stand;
        }

        private static GameObject ModelFor(string item, DressingCatalogue catalogue)
        {
            return item == "HealthPotion" ? catalogue.Find("Clutter/Potion_Red") : null;
        }

        private static GameObject Turned(GameObject model, Quaternion turn)
        {
            var holder = new GameObject("Turned");
            model.transform.SetParent(holder.transform, true);
            holder.transform.rotation = turn;
            return holder;
        }

        /// <summary>A weapon as it looks in the player's hand: upright, or lying with its muzzle to the right.</summary>
        private static GameObject HeldModel(WeaponDefinition weapon, bool lying, bool plain = false)
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Transform held = player != null ? player.GetComponentInChildren<WeaponViewmodel>(true).transform.Find("WeaponPivot/Hand/" + (weapon.visual == WeaponVisual.Hammer ? "WarHammer" : weapon.visual.ToString())) : null;
            if (held == null)
            {
                return null;
            }

            GameObject model = Object.Instantiate(held.gameObject);
            model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            model.SetActive(true);
            Combat.HeldModel.Show(model, weapon.look, 0);

            if (plain)
            {
                return model;
            }

            // Held things point ahead (+z); their flat side is to the right.
            return Turned(model, lying ? Quaternion.Euler(-6f, 0f, 0f) * Quaternion.Euler(0f, 90f, 0f) : Quaternion.Euler(0f, 14f, 0f) * Quaternion.LookRotation(Vector3.up, Vector3.left));
        }

        /// <summary>The pictures a worn piece has of its own, one for each grade, or none (0.15.3).</summary>
        private static Material[] WornPictures(ItemDefinition item)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(OwnPeople.PrefabPath);
            if (prefab == null || item.equipSlot != EquipSlot.Hands)
            {
                return null;
            }

            string wanted = FigureGear.PieceOf(FigurePart.Hands, item.figureLook);
            foreach (PaintedModel each in prefab.GetComponentsInChildren<PaintedModel>(true))
            {
                if (each.name == wanted)
                {
                    return System.Linq.Enumerable.ToArray(each.Own);
                }
            }

            return null;
        }

        /// <summary>The piece of armour as worn, taken off the body: the same shape and colour the player and their friends see.</summary>
        private static GameObject WornPiece(ItemDefinition item, bool plain = false)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(OwnPeople.PrefabPath);
            FigurePart? part = item.equipSlot switch
            {
                EquipSlot.Head => FigurePart.Head,
                EquipSlot.Chest => FigurePart.Chest,
                EquipSlot.Hands => FigurePart.Hands,
                EquipSlot.Legs => FigurePart.Legs,
                EquipSlot.Boots => FigurePart.Boots,
                _ => (FigurePart?)null,
            };
            if (prefab == null || part == null)
            {
                return null;
            }

            GameObject figure = Object.Instantiate(prefab);
            figure.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            string wanted = FigureGear.PieceOf(part.Value, item.figureLook);
            SkinnedMeshRenderer skin = null;
            foreach (SkinnedMeshRenderer each in figure.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                skin = each.name == wanted ? each : skin;
            }

            if (skin == null)
            {
                Object.DestroyImmediate(figure);
                return null;
            }

            skin.gameObject.SetActive(true);
            if (item.equipSlot == EquipSlot.Chest)
            {
                // The body rests with its arms held out; let the sleeves hang.
                foreach (Transform bone in figure.GetComponentsInChildren<Transform>(true))
                {
                    if (bone.name == "upperarm_l" || bone.name == "upperarm_r")
                    {
                        bone.rotation = Quaternion.AngleAxis(bone.position.x > 0f ? -58f : 58f, Vector3.forward) * bone.rotation;
                    }
                }
            }

            var mesh = new Mesh { hideFlags = HideFlags.DontSave };
            skin.BakeMesh(mesh, true);
            if (item.equipSlot == EquipSlot.Hands)
            {
                KeepRightHand(mesh, skin.transform.localToWorldMatrix);
            }

            var piece = new GameObject(wanted, typeof(MeshFilter), typeof(MeshRenderer));
            piece.transform.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
            piece.transform.localScale = skin.transform.lossyScale;
            piece.GetComponent<MeshFilter>().sharedMesh = mesh;
            piece.GetComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
            Object.DestroyImmediate(figure);
            if (plain)
            {
                return piece;
            }

            Quaternion turn = item.equipSlot switch
            {
                // Held out to the right, palm down: stood up fingers down, its back to the viewer.
                EquipSlot.Hands => Quaternion.Euler(0f, 24f, 0f) * Quaternion.LookRotation(Vector3.right, Vector3.back),
                EquipSlot.Boots => Quaternion.Euler(-16f, 0f, 0f) * Quaternion.Euler(0f, 142f, 0f),
                // The great helm is nearly closed: seen from in front, or its face is lost.
                EquipSlot.Head => Quaternion.Euler(-6f, 0f, 0f) * Quaternion.Euler(0f, FigureGear.HidesFace(item.figureLook) ? 160f : 150f, 0f),
                _ => Quaternion.Euler(-4f, 0f, 0f) * Quaternion.Euler(0f, 164f, 0f),
            };
            return Turned(piece, turn);
        }

        private static void KeepRightHand(Mesh mesh, Matrix4x4 toWorld)
        {
            Vector3[] points = mesh.vertices;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                int[] all = mesh.GetTriangles(s);
                var kept = new List<int>();
                for (int i = 0; i < all.Length; i += 3)
                {
                    if (toWorld.MultiplyPoint3x4(points[all[i]]).x > 0f)
                    {
                        kept.Add(all[i]);
                        kept.Add(all[i + 1]);
                        kept.Add(all[i + 2]);
                    }
                }

                mesh.SetTriangles(kept, s);
            }
        }

        // ------------------------------------------------------------ Taking the picture

        private static Texture2D TakePicture(Camera camera, GameObject subject)
        {
            var low = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            var high = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            foreach (MeshFilter filter in subject.GetComponentsInChildren<MeshFilter>())
            {
                var renderer = filter.GetComponent<Renderer>();
                if (filter.sharedMesh == null || renderer == null || !renderer.enabled)
                {
                    continue;
                }

                Vector3[] points = filter.sharedMesh.vertices;
                for (int s = 0; s < filter.sharedMesh.subMeshCount; s++)
                {
                    foreach (int index in filter.sharedMesh.GetTriangles(s))
                    {
                        Vector3 at = filter.transform.TransformPoint(points[index]);
                        low = Vector3.Min(low, at);
                        high = Vector3.Max(high, at);
                    }
                }
            }

            Vector3 size = high - low;
            float longest = Mathf.Max(size.x, size.y, 0.001f);
            float room = longest * 0.012f;
            float wide = size.x + room * 2f, tall = size.y + room * 2f;
            float perUnit = PictureSize / Mathf.Max(wide, tall);
            // Whole blocks of four, as compressed textures need.
            int w = Mathf.Max(8, Mathf.CeilToInt(wide * perUnit / 4f) * 4), h = Mathf.Max(8, Mathf.CeilToInt(tall * perUnit / 4f) * 4);
            Vector3 centre = (low + high) * 0.5f;
            camera.orthographicSize = h / perUnit * 0.5f;
            camera.aspect = w / (float)h;
            camera.transform.SetPositionAndRotation(new Vector3(centre.x, centre.y, low.z - longest - 0.1f), Quaternion.identity);
            camera.farClipPlane = size.z + longest * 2f + 1f;

            // Taken against black and against white: what differs is what can be seen through.
            Color32[] dark = Expose(camera, w, h, Color.black);
            Color32[] light = Expose(camera, w, h, Color.white);
            var pixels = new Color32[dark.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                int through = Mathf.Max(light[i].r - dark[i].r, light[i].g - dark[i].g, light[i].b - dark[i].b);
                int solid = Mathf.Clamp(255 - through, 0, 255);
                float back = solid > 0 ? 255f / solid : 0f;
                pixels[i] = new Color32((byte)Mathf.Min(255f, dark[i].r * back), (byte)Mathf.Min(255f, dark[i].g * back), (byte)Mathf.Min(255f, dark[i].b * back), (byte)solid);
            }

            var picture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            picture.SetPixels32(pixels);
            picture.Apply();
            return picture;
        }

        private static Color32[] Expose(Camera camera, int width, int height, Color back)
        {
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
            camera.backgroundColor = back;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var shot = new Texture2D(width, height, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            Color32[] pixels = shot.GetPixels32();
            RenderTexture.active = null;
            camera.targetTexture = null;
            Object.DestroyImmediate(shot);
            Object.DestroyImmediate(target);
            return pixels;
        }

        /// <summary>For checking: draws every picture, taken afresh, on one sheet in Builds/Poses.</summary>
        public static void ItemPictureSheet()
        {
            RenderItemPictures();
            const int Tile = 200;
            const int Columns = 10;
            string[] files = Directory.GetFiles(PictureFolder, "*.png");
            int rows = Mathf.CeilToInt(files.Length / (float)Columns);
            var sheet = new Texture2D(Tile * Columns, Tile * rows, TextureFormat.RGB24, false);
            var fill = new Color[sheet.width * sheet.height];
            for (int i = 0; i < fill.Length; i++)
            {
                bool edge = i % sheet.width % Tile < 2 || i / sheet.width % Tile < 2;
                fill[i] = edge ? new Color(0.3f, 0.28f, 0.27f) : new Color(0.06f, 0.055f, 0.06f);
            }

            sheet.SetPixels(fill);
            for (int i = 0; i < files.Length; i++)
            {
                var picture = new Texture2D(2, 2);
                picture.LoadImage(File.ReadAllBytes(files[i]));
                float scale = (Tile - 20f) / Mathf.Max(picture.width, picture.height);
                int w = Mathf.Max(1, (int)(picture.width * scale)), h = Mathf.Max(1, (int)(picture.height * scale));
                int left = i % Columns * Tile + (Tile - w) / 2, bottom = (rows - 1 - i / Columns) * Tile + (Tile - h) / 2;
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        Color c = picture.GetPixelBilinear((x + 0.5f) / w, (y + 0.5f) / h);
                        sheet.SetPixel(left + x, bottom + y, Color.Lerp(sheet.GetPixel(left + x, bottom + y), c, c.a));
                    }
                }

                Object.DestroyImmediate(picture);
            }

            Directory.CreateDirectory("../Builds/Poses");
            File.WriteAllBytes("../Builds/Poses/Item_pictures.png", sheet.EncodeToPNG());
        }
    }
}

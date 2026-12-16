using System.Collections.Generic;
using Deepfall.World;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Art dressing from the Ultimate Low Poly Dungeon pack (Broken Vector), laid over the greybox.
    /// Scenes and prefabs only name pieces (see <see cref="Dressing"/>); the catalogue that finds them lives
    /// in a folder Git ignores, because the pack may not be redistributed. Without the pack, the greybox stays.
    /// The pack is built on a 4 m grid; its walls stand 5.18 m tall and face +z, with their face 1.83 m in front of the pivot.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        private const string PackPrefabs = "Assets/BrokenVector/LowPolyDungeon/Prefabs";
        private const string DressingFolder = "Assets/_PackDressing";
        private const string DressingCataloguePath = DressingFolder + "/Resources/" + DressingCatalogue.ResourcePath + ".asset";

        private const float PackWallFace = 1.83f;
        private const float PackWallWidth = 4f;
        private const float PackWallHeight = 5.18f;
        private const float PackWallBase = 0.2f;

        // The pack's archway opening is 1.35 m wide and 2.25 m high; stretched to clear our 2 m by 2.6 m doorways.
        private const float ArchWidth = 4.08f * 1.55f;
        private static readonly Vector3 ArchScale = new Vector3(1.55f, 1.25f, 0.67f);

        /// <summary>
        /// Lists what the art packs in the project offer: dungeon pieces as "Folder/Name", pirate weapons as "Pirate/Name",
        /// icons and recorded sounds. Removes the catalogue if no pack is present.
        /// </summary>
        private static void BuildDressingCatalogue()
        {
            bool dungeon = AssetDatabase.IsValidFolder(PackPrefabs);
            List<DressingCatalogue.SoundEntry> sounds = BuildSoundEntries();
            if (!dungeon && !HasPiratePack && !HasIconPack && !HasMonsterPack && sounds.Count == 0)
            {
                if (AssetDatabase.LoadAssetAtPath<DressingCatalogue>(DressingCataloguePath) != null)
                {
                    AssetDatabase.DeleteAsset(DressingCataloguePath);
                }

                Debug.Log("DEEPFALL: no art packs found; building greybox only.");
                return;
            }

            if (!AssetDatabase.IsValidFolder(DressingFolder))
            {
                AssetDatabase.CreateFolder("Assets", "_PackDressing");
            }

            ConvertPackMaterials(System.IO.Path.GetDirectoryName(PackPrefabs));
            ConvertPackMaterials(System.IO.Path.GetDirectoryName(PiratePrefabs));
            BuildMonsterPrefabs();
            AssetDatabase.SaveAssets();

            // Pictures are taken first: that opens a scene of its own, which unloads assets loaded before it.
            List<string> rendered = RenderIcons();
            sounds = BuildSoundEntries();
            EnsureFolder(DressingFolder, "Resources");
            var catalogue = AssetDatabase.LoadAssetAtPath<DressingCatalogue>(DressingCataloguePath);
            if (catalogue == null)
            {
                catalogue = ScriptableObject.CreateInstance<DressingCatalogue>();
                AssetDatabase.CreateAsset(catalogue, DressingCataloguePath);
            }

            var entries = new List<DressingCatalogue.Entry>();
            foreach (string guid in dungeon ? AssetDatabase.FindAssets("t:Prefab", new[] { PackPrefabs }) : new string[0])
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string folder = System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(path));
                entries.Add(new DressingCatalogue.Entry
                {
                    key = folder + "/" + System.IO.Path.GetFileNameWithoutExtension(path),
                    prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path),
                });
            }

            AddPirateEntries(entries);
            AddMonsterEntries(entries);
            entries.Sort((a, b) => string.CompareOrdinal(a.key, b.key));
            catalogue.SetEntries(entries.ToArray());
            List<DressingCatalogue.SpriteEntry> sprites = BuildIconEntries(rendered);
            catalogue.SetSprites(sprites.ToArray());
            catalogue.SetSounds(sounds.ToArray());
            EditorUtility.SetDirty(catalogue);
            AssetDatabase.SaveAssets();
            Debug.Log($"DEEPFALL: art packs found; catalogue lists {entries.Count} pieces, {sprites.Count} icons and {sounds.Count} recorded sounds.");
        }

        /// <summary>Packs made for Unity's Built-in renderer: their materials move to URP Lit, keeping colour, texture and shine.</summary>
        private static void ConvertPackMaterials(string folder)
        {
            string packRoot = folder.Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(packRoot))
            {
                return;
            }

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            int converted = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { packRoot }))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (material.shader.name != "Standard")
                {
                    continue;
                }

                Texture texture = material.GetTexture("_MainTex");
                Color colour = material.GetColor("_Color");
                float smoothness = material.GetFloat("_Glossiness");
                float metallic = material.GetFloat("_Metallic");
                bool emits = material.IsKeywordEnabled("_EMISSION");
                Color emission = material.GetColor("_EmissionColor");
                material.shader = lit;
                material.SetTexture("_BaseMap", texture);
                material.SetColor("_BaseColor", colour);
                material.SetFloat("_Smoothness", smoothness);
                material.SetFloat("_Metallic", metallic);
                if (emits)
                {
                    material.EnableKeyword("_EMISSION");
                    material.SetColor("_EmissionColor", emission);
                }

                EditorUtility.SetDirty(material);
                converted++;
            }

            if (converted > 0)
            {
                Debug.Log($"DEEPFALL: converted {converted} art pack materials to URP.");
            }
        }

        // ---------------------------------------------------------------- Helpers

        private static float Yaw(Vector3 facing) => Quaternion.LookRotation(facing).eulerAngles.y;

        private static Dressing DressingFor(Component within) => within.GetComponentInParent<Dressing>();

        private static void Piece(Dressing d, string key, Vector3 position, float yaw, Vector3 scale, bool solid = false, bool lit = false)
        {
            d.Add(new Dressing.Placement(key, position, yaw, scale, solid, lit));
        }

        private static void Prop(Transform within, string key, Vector3 position, float yaw, float scale = 1f, bool solid = false, bool lit = false)
        {
            Piece(DressingFor(within), key, position, yaw, Vector3.one * scale, solid, lit);
        }

        /// <summary>A pack wall whose face runs from <paramref name="from"/> to <paramref name="to"/> on the floor, facing <paramref name="facing"/>.</summary>
        private static void WallFace(Dressing d, Vector3 from, Vector3 to, Vector3 facing, float bottom = 0f, float top = -1f)
        {
            Vector3 middle = (from + to) * 0.5f;
            middle.y = 0f;
            float width = Vector3.Distance(new Vector3(from.x, 0f, from.z), new Vector3(to.x, 0f, to.z));

            // Three slightly different walls, picked by position so a room looks the same every time.
            int variant = 1 + Mathf.Abs(Mathf.RoundToInt(middle.x * 7f + middle.z * 13f)) % 3;
            if (top < 0f)
            {
                Piece(d, $"Tiles/Dungeon_Wall_Var{variant}", middle + facing * PackWallFace, Yaw(facing), new Vector3(width / PackWallWidth, 1f, 1f));
                return;
            }

            // A band of wall from bottom to top (such as a lintel over a doorway): the pack wall squashed to fit, its base at -0.2.
            float squash = (top - bottom) / PackWallHeight;
            Vector3 at = middle + facing * PackWallFace + Vector3.up * (bottom + PackWallBase * squash);
            Piece(d, $"Tiles/Dungeon_Wall_Var{variant}", at, Yaw(facing), new Vector3(width / PackWallWidth, squash, 1f));
        }

        /// <summary>Replaces a greybox block with a pack model stretched to fill it. <paramref name="model"/> is the model's size at yaw 0.</summary>
        private static void DressBlock(GameObject block, string key, Vector3 model, float yaw, bool solid = false, bool lit = false)
        {
            Dressing d = DressingFor(block.transform.parent);
            Vector3 size = block.transform.localScale;
            Vector3 position = block.transform.localPosition;
            bool sideways = Mathf.Abs(Mathf.Repeat(yaw, 180f) - 90f) < 1f;
            Vector3 scale = sideways
                ? new Vector3(size.z / model.x, size.y / model.y, size.x / model.z)
                : new Vector3(size.x / model.x, size.y / model.y, size.z / model.z);
            Piece(d, key, new Vector3(position.x, position.y - size.y * 0.5f, position.z), yaw, scale, solid, lit);
            d.Hide(block.GetComponent<Renderer>());
        }

        private static void DressPillar(GameObject block)
        {
            DressBlock(block, "Tiles/Pillar", new Vector3(0.81f, 5f, 0.81f), 0f);
        }

        /// <summary>Floor tiles over every cell, a 4 m pack tile to each square.</summary>
        private static void DressFloor(Dressing d, GameObject floor, float width, float depth, Vector3 origin)
        {
            for (float x = 2f; x < width; x += 4f)
            {
                for (float z = 2f; z < depth; z += 4f)
                {
                    Piece(d, "Tiles/FloorTIle", origin + new Vector3(x, 0f, z), 0f, Vector3.one);
                }
            }

            d.Hide(floor.GetComponent<Renderer>());
        }

        /// <summary>
        /// One cell edge: pack walls either side, an archway over the doorway, a torch, and a bricked-up
        /// arch that shows while the doorway is plugged.
        /// </summary>
        private static void DressEdge(Dressing room, Transform roomRoot, GameObject plug, Vector3 centre, Vector3 across, Vector3 inward, bool torch,
            float low, float high, float corridorHalfWidth)
        {
            float arch = ArchWidth * 0.5f;
            float gap = DoorwayWidth * 0.5f;
            Vector3 face = centre + inward * WallThickness;
            if (corridorHalfWidth > 0f)
            {
                // A narrow corridor: only its own width shows, between solid corners.
                low = Mathf.Min(low, corridorHalfWidth);
                high = Mathf.Min(high, corridorHalfWidth);
            }

            var bricked = plug.AddComponent<Dressing>();
            bricked.SetAnchor(roomRoot);
            HideBehindArt(bricked, plug, inward);

            if (arch <= Mathf.Min(low, high))
            {
                // Room enough for the pack's archway: walls either side of it, bricked up inside it while closed.
                WallFace(room, face - across * low, face - across * arch, inward);
                WallFace(room, face + across * arch, face + across * high, inward);
                Piece(room, "Tiles/Dungeon_Passage", centre + inward * (WallThickness * 0.5f), Yaw(inward), ArchScale);
                if (torch)
                {
                    float side = (low + arch) * 0.5f;
                    Piece(room, "Lamps/Torch_Wall", face - across * side + Vector3.up * 2.4f, Yaw(inward), Vector3.one, lit: true);
                }

                WallFace(bricked, face - across * arch, face + across * arch, inward);
                return;
            }

            // Too narrow for the archway (it would poke into the walls beside it): a plain stone doorway with a lintel.
            if (low > gap)
            {
                WallFace(room, face - across * low, face - across * gap, inward);
            }

            if (high > gap)
            {
                WallFace(room, face + across * gap, face + across * high, inward);
            }

            WallFace(room, face - across * gap, face + across * gap, inward, DoorwayHeight, RoomHeight);
            WallFace(bricked, face - across * gap, face + across * gap, inward, 0f, DoorwayHeight);
        }

        /// <summary>
        /// Hides a greybox wall under its art but leaves a backing of plain stone a few centimetres behind its faces,
        /// so any seam between art pieces (at corners, beside arches, over doors) shows stone rather than the void.
        /// Without the packs the backing sits inside the wall, unseen.
        /// </summary>
        /// Only the faces that look into a room are set back (the given facings, or a thin wall's two sides), so the
        /// backing still meets doorways and neighbouring walls end to end.
        private static void HideBehindArt(Dressing d, GameObject wall, params Vector3[] faces)
        {
            const float recess = 0.04f;
            Renderer renderer = wall.GetComponent<Renderer>();
            d.Hide(renderer);
            Vector3 s = wall.transform.localScale;
            bool alongX = false, alongZ = false;
            if (faces == null || faces.Length == 0)
            {
                alongX = s.x <= s.z;
                alongZ = s.z <= s.x;
            }
            else
            {
                foreach (Vector3 f in faces)
                {
                    alongX |= Mathf.Abs(f.x) > 0.5f;
                    alongZ |= Mathf.Abs(f.z) > 0.5f;
                }
            }

            GameObject back = GameObject.CreatePrimitive(PrimitiveType.Cube);
            back.name = "Backing";
            Object.DestroyImmediate(back.GetComponent<Collider>());
            back.transform.SetParent(wall.transform, false);
            back.transform.localScale = new Vector3(alongX ? Mathf.Max(0.05f, 1f - 2f * recess / s.x) : 1f, 1f, alongZ ? Mathf.Max(0.05f, 1f - 2f * recess / s.z) : 1f);
            var backRenderer = back.GetComponent<Renderer>();
            backRenderer.sharedMaterial = renderer.sharedMaterial;
            backRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Pack walls on the faces of a solid block that look into the room.</summary>
        private static void DressBlockFaces(GameObject block, params Vector3[] facings)
        {
            Dressing d = DressingFor(block.transform.parent);
            Vector3 c = block.transform.localPosition;
            Vector3 e = block.transform.localScale * 0.5f;
            foreach (Vector3 f in facings)
            {
                Vector3 side = new Vector3(f.z, 0f, -f.x);
                float reach = Mathf.Abs(side.x) > 0.5f ? e.x : e.z;
                float out_ = Mathf.Abs(f.x) > 0.5f ? e.x : e.z;
                Vector3 faceCentre = new Vector3(c.x, 0f, c.z) + f * out_;
                WallFace(d, faceCentre - side * reach, faceCentre + side * reach, f);
            }

            // Where two dressed faces meet at an outside corner, the pack walls' cut ends would show (as patches of
            // palette colour): a slim stone pillar covers them. Corners close together (the end of a thin divider) share one.
            var corners = new List<Vector3>();
            for (int i = 0; i < facings.Length; i++)
            {
                for (int j = i + 1; j < facings.Length; j++)
                {
                    Vector3 a = facings[i], b = facings[j];
                    if (Mathf.Abs(Vector3.Dot(a, b)) > 0.1f)
                    {
                        continue;
                    }

                    corners.Add(new Vector3(c.x, 0f, c.z) + a * (Mathf.Abs(a.x) > 0.5f ? e.x : e.z) + b * (Mathf.Abs(b.x) > 0.5f ? e.x : e.z));
                }
            }

            var capped = new List<Vector3>();
            foreach (Vector3 corner in corners)
            {
                Vector3 mate = corners.Find(o => o != corner && Vector3.Distance(o, corner) < 1f);
                bool paired = corners.Exists(o => o != corner && Vector3.Distance(o, corner) < 1f);
                Vector3 at = paired ? (corner + mate) * 0.5f : corner;
                if (capped.Exists(o => Vector3.Distance(o, at) < 0.01f))
                {
                    continue;
                }

                capped.Add(at);
                float width = paired ? Vector3.Distance(corner, mate) + 0.3f : 0.5f;
                Piece(d, "Tiles/Pillar", at, 0f, new Vector3(width / 0.81f, e.y * 2f / 5f, width / 0.81f), solid: true);
            }

            HideBehindArt(d, block, facings);
        }

        // ---------------------------------------------------------------- Hub

        private static void DressHubShell(Dressing d, GameObject floor, GameObject south, GameObject north, GameObject west, GameObject east)
        {
            DressFloor(d, floor, 16f, 12f, new Vector3(-8f, 0f, -6f));
            for (float x = -8f; x < 8f; x += 4f)
            {
                WallFace(d, new Vector3(x, 0f, -6f), new Vector3(x + 4f, 0f, -6f), Vector3.forward);
                WallFace(d, new Vector3(x, 0f, 6f), new Vector3(x + 4f, 0f, 6f), Vector3.back);
            }

            for (float z = -6f; z < 6f; z += 4f)
            {
                WallFace(d, new Vector3(-8f, 0f, z), new Vector3(-8f, 0f, z + 4f), Vector3.right);
                WallFace(d, new Vector3(8f, 0f, z), new Vector3(8f, 0f, z + 4f), Vector3.left);
            }

            foreach (GameObject wall in new[] { south, north, west, east })
            {
                HideBehindArt(d, wall);
            }

            Piece(d, "Lamps/Torch_Wall", new Vector3(-1.5f, 2.4f, -6f), 0f, Vector3.one, lit: true);
            Piece(d, "Lamps/Torch_Wall", new Vector3(1.5f, 2.4f, -6f), 0f, Vector3.one, lit: true);
            Piece(d, "Lamps/Torch_Wall", new Vector3(-8f, 2.4f, -4.5f), 90f, Vector3.one, lit: true);
            Piece(d, "Furniture/Fireplace", new Vector3(8f, 0f, -3.8f), -90f, Vector3.one, solid: true, lit: true);
            Piece(d, "Furniture/Carpet_Red", new Vector3(0f, 0.01f, -0.5f), 0f, Vector3.one);
            Piece(d, "Lamps/Chandelier", new Vector3(0f, 5f, 0f), 0f, Vector3.one);
            // The north corners are where the blacksmith and armourer stand, so these barrels sit in the south corners.
            Piece(d, "Furniture/Barrel_Closed", new Vector3(6.5f, 0f, -5.5f), 0f, Vector3.one, solid: true);
            Piece(d, "Furniture/Barrel_Open", new Vector3(-6.4f, 0f, -5.5f), 0f, Vector3.one, solid: true);
            Piece(d, "Furniture/Barrel_Closed", new Vector3(7.4f, 0f, -5.4f), 0f, Vector3.one, solid: true);
            Piece(d, "Furniture/Barrel_Closed", new Vector3(-7.3f, 0f, -5.4f), 0f, Vector3.one, solid: true);
        }

        /// <summary>The stash: two chests side by side against the west wall.</summary>
        private static void DressStash(Dressing d, GameObject box)
        {
            Vector3 c = box.transform.localPosition;
            Piece(d, "Furniture/Chest", new Vector3(c.x, 0f, c.z - 0.7f), 90f, Vector3.one * 1.35f);
            Piece(d, "Furniture/Chest", new Vector3(c.x, 0f, c.z + 0.7f), 90f, Vector3.one * 1.35f);
            d.Hide(box.GetComponent<Renderer>());
        }

        private static void DressCounter(GameObject counter)
        {
            DressBlock(counter, "Furniture/Table_Small", new Vector3(2.86f, 0.86f, 1.43f), 90f);
        }

        // ---------------------------------------------------------------- Containers and doors

        /// <summary>Swaps a greybox heap of bones for a skull and loose bones.</summary>
        private static void ScatterBones(GameObject block)
        {
            Dressing d = DressingFor(block.transform.parent);
            Vector3 c = block.transform.localPosition;
            c.y = 0f;
            Piece(d, "Clutter/Skull", c, 30f, Vector3.one * 1.3f);
            Piece(d, "Clutter/Bone", c + new Vector3(0.3f, 0f, 0.15f), 70f, Vector3.one * 1.3f);
            Piece(d, "Clutter/Bone", c + new Vector3(-0.25f, 0f, -0.1f), 150f, Vector3.one * 1.3f);
            d.Hide(block.GetComponent<Renderer>());
        }

        private static void DressContainer(GameObject root, GameObject box, string key, Vector3 model)
        {
            var d = root.AddComponent<Dressing>();
            Vector3 size = box.transform.localScale;
            Piece(d, key, Vector3.zero, 0f, new Vector3(size.x / model.x, size.y / model.y, size.z / model.z));
            d.Hide(box.GetComponent<Renderer>());
        }

        private static void DressDoor(Transform hinge, float width)
        {
            Transform panel = hinge.Find("Panel");
            var d = hinge.gameObject.AddComponent<Dressing>();
            // The round-topped door stands a little taller than its doorway, so its shoulders meet the lintel and its
            // top tucks into the stone above: no gap shows between the door and the arch.
            // It is also a touch wider than the doorway at both edges, so no light shows down its sides.
            Piece(d, "Tiles/Door_Wooden_Round_Right", new Vector3(-0.06f, 0f, 0f), 0f, new Vector3(width * 1.12f / 1.34f, DoorwayHeight * 1.2f / 2.17f, 0.5f));
            d.Hide(panel.GetComponent<Renderer>());
        }
    }
}

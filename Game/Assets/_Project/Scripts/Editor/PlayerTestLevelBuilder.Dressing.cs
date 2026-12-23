using System.Collections.Generic;
using Deepfall.Dungeon;
using Deepfall.World;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// What stands in rooms. Scenes and prefabs only name pieces (see <see cref="Dressing"/>); the catalogue finds them. Since
    /// 0.12.8 every one is the game's own, and lives with the project.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        private const string DressingFolder = Root + "/Made";
        private const string DressingCataloguePath = DressingFolder + "/Resources/" + DressingCatalogue.ResourcePath + ".asset";

        // How far from a doorway's middle its torch keeps clear.
        private const float ArchHalf = 3.16f;

        /// <summary>Lists every piece, monster, item model, picture and recorded sound the game has.</summary>
        private static void BuildDressingCatalogue()
        {
            OwnPeople.Build();
            OwnMonsters.Build();
            PaintedPlaces.Begin();
            PaintedPlaces.BuildPieces();
            // Every sound is a recording of our own now (0.14.5): none is taken from a store pack.
            var sounds = new List<DressingCatalogue.SoundEntry>();
            EnsureFolder(Root, "Made");
            EnsureFolder(DressingFolder, "Resources");
            var catalogue = AssetDatabase.LoadAssetAtPath<DressingCatalogue>(DressingCataloguePath);
            if (catalogue == null)
            {
                catalogue = ScriptableObject.CreateInstance<DressingCatalogue>();
                AssetDatabase.CreateAsset(catalogue, DressingCataloguePath);
            }

            var entries = new List<DressingCatalogue.Entry>();
            PaintedPlaces.AddEntries(entries);
            AddMonsterEntries(entries);
            AddModelEntries(entries);
            catalogue.SetEntries(entries.ToArray());
            catalogue.SetPlaces(PaintedPlaces.Materials);
            List<DressingCatalogue.SpriteEntry> sprites = BuildPictureEntries();
            catalogue.SetSprites(sprites.ToArray());
            catalogue.SetSounds(sounds.ToArray());
            EditorUtility.SetDirty(catalogue);
            AssetDatabase.SaveAssets();
            Debug.Log($"DEEPFALL: catalogue lists {entries.Count} pieces, {sprites.Count} icons and {sounds.Count} recorded sounds.");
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

        /// <summary>Saves part of a place as a prefab, its plain blocks carved into stone, timber and iron.</summary>
        private static GameObject SaveCarved(GameObject root, string path, DungeonPlace place = DungeonPlace.Any, Vector2? room = null)
        {
            PaintedPlaces.Carve(root, PaintedPlaces.Of(place), place == DungeonPlace.Cathedral ? 1 : place == DungeonPlace.Fortress ? 2 : 0, room);
            return PrefabUtility.SaveAsPrefabAsset(root, path);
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

        /// <summary>One cell edge: cut stone round its doorway, whether open or walled up, and a torch beside it where there is room.</summary>
        private static void DressEdge(Dressing room, Vector3 centre, Vector3 across, Vector3 inward, bool torch, float low, float high, float corridorHalfWidth)
        {
            if (corridorHalfWidth > 0f)
            {
                // A narrow corridor: only its own width shows, between solid corners.
                low = Mathf.Min(low, corridorHalfWidth);
                high = Mathf.Min(high, corridorHalfWidth);
            }

            if (Mathf.Min(low, high) < 1.6f)
            {
                return;
            }

            Piece(room, "Tiles/Arch", centre + inward * (WallThickness * 0.5f), Yaw(inward), Vector3.one);
            if (torch && ArchHalf <= Mathf.Min(low, high))
            {
                float side = (low + ArchHalf) * 0.5f;
                Piece(room, "Lamps/Torch_Wall", centre + inward * WallThickness - across * side + Vector3.up * 2.4f, Yaw(inward), Vector3.one, lit: true);
            }
        }

        // ---------------------------------------------------------------- Hub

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

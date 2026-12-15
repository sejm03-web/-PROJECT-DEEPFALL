using Deepfall.Dungeon;
using Deepfall.Traps;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// The special rooms (milestone 2, step 4): the trap junction, the ambush hall, the secret
    /// vault, and the cracked wall that hides a vault.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        private const string BreakableWallPrefabPath = Root + "/Prefabs/BreakableWall.prefab";

        /// <summary>
        /// A cross of corridors with traps in every arm: dart slots in the north and south arms,
        /// spikes in the east and west, and a blade swinging across the middle. Each plate leaves a
        /// narrow gap along the wall for anyone careful enough to spot it.
        /// </summary>
        private static RoomTemplate BuildTrapRoom(LevelMaterials m)
        {
            return BuildRoom("Room_TrapJunction", RoomCategory.Trap, 1, 1, 1f, 4, m, room =>
            {
                const float a = 4.2f;
                const float b = 7.8f;
                DressCorners(room, a, b, m);

                // North and south arms: a plate, and a dart slot in the side wall firing across.
                DartArm(room, "South", new Vector3(6f, 0f, 2.4f), new Vector3(a, 1.1f, 2.4f), Vector3.right, m);
                DartArm(room, "North", new Vector3(6f, 0f, 9.6f), new Vector3(b, 1.1f, 9.6f), Vector3.left, m);

                // East and west arms: a plate over a bed of spikes.
                SpikeArm(room, "West", new Vector3(2.4f, 0f, 6f), 90f, m);
                SpikeArm(room, "East", new Vector3(9.6f, 0f, 6f), 90f, m);

                // The blade swings east to west across the crossing.
                var pivot = new GameObject("BladePivot").transform;
                pivot.SetParent(room, false);
                pivot.localPosition = new Vector3(6f, RoomHeight - 0.1f, 6f);
                // The blade hangs at chest height (centre about 1.15 m above the floor), however tall the room is.
                float drop = RoomHeight - 0.1f - 1.15f;
                GameObject rope = Box("Chain", pivot, new Vector3(0f, -(drop - 0.3f) * 0.5f, 0f), new Vector3(0.06f, drop - 0.3f, 0.06f), Quaternion.identity, m.Metal);
                Object.DestroyImmediate(rope.GetComponent<Collider>());
                GameObject blade = Box("Blade", pivot, new Vector3(0f, -drop, 0f), new Vector3(0.08f, 0.6f, 1.6f), Quaternion.identity, m.Danger);
                Object.DestroyImmediate(blade.GetComponent<Collider>());
                pivot.gameObject.AddComponent<SwingingBlade>().Configure(blade.transform, 0f);

                // Something worth the risk lies in the middle, and sometimes a guard drives you on.
                Marker(room, MarkerKind.LooseItem, new Vector3(6f, 0f, 6f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(6f, 0f, 0.8f), 0f);
                Marker(room, MarkerKind.Enemy, new Vector3(6f, 0f, 11f), 180f);
            }, torches: false, corridorHalfWidth: 1.8f);
        }

        private static void DartArm(Transform room, string label, Vector3 plateCentre, Vector3 slot, Vector3 fire, LevelMaterials m)
        {
            Transform plate = Plate(room, $"Plate_{label}", plateCentre, 0f, m);

            var launcher = new GameObject($"DartSlot_{label}").transform;
            launcher.SetParent(room, false);
            launcher.localPosition = slot + fire * 0.05f;
            launcher.localRotation = Quaternion.LookRotation(fire);
            GameObject mark = Box("Slot", launcher, new Vector3(0f, 0f, -0.04f), new Vector3(1f, 1.1f, 0.04f), Quaternion.identity, m.Danger);
            Object.DestroyImmediate(mark.GetComponent<Collider>());
            var darts = launcher.gameObject.AddComponent<DartLauncher>();
            darts.Configure(m.Effect);

            plate.GetComponent<PressurePlate>().Configure(new TrapEffect[] { darts }, plate.Find("Stone"), new Vector3(2.6f, 0.5f, 1.3f));
        }

        private static void SpikeArm(Transform room, string label, Vector3 centre, float yaw, LevelMaterials m)
        {
            Transform plate = Plate(room, $"Plate_{label}", centre, yaw, m);

            var trap = new GameObject($"Spikes_{label}").transform;
            trap.SetParent(room, false);
            trap.SetLocalPositionAndRotation(centre, Quaternion.Euler(0f, yaw, 0f));
            GameObject spikes = Box("SpikeBed", trap, new Vector3(0f, -0.4f, 0f), new Vector3(2.4f, 0.75f, 3.4f), Quaternion.identity, m.Metal);
            Object.DestroyImmediate(spikes.GetComponent<Collider>());
            var effect = trap.gameObject.AddComponent<SpikeTrap>();
            effect.Configure(spikes.transform, new Vector3(3.4f, 1.2f, 2.4f));

            plate.GetComponent<PressurePlate>().Configure(new TrapEffect[] { effect }, plate.Find("Stone"), new Vector3(2.6f, 0.5f, 1.3f));
        }

        /// <summary>A plate across most of a corridor arm, with a gap along one wall.</summary>
        private static Transform Plate(Transform room, string name, Vector3 centre, float yaw, LevelMaterials m)
        {
            var plate = new GameObject(name).transform;
            plate.SetParent(room, false);
            plate.SetLocalPositionAndRotation(centre + Quaternion.Euler(0f, yaw, 0f) * new Vector3(-0.4f, 0f, 0f), Quaternion.Euler(0f, yaw, 0f));
            GameObject stone = Box("Stone", plate, new Vector3(0f, 0.03f, 0f), new Vector3(2.6f, 0.06f, 1.3f), Quaternion.identity, m.Cracked);
            Object.DestroyImmediate(stone.GetComponent<Collider>());
            plate.gameObject.AddComponent<PressurePlate>();
            return plate;
        }

        /// <summary>
        /// A long hall where the dead lie scattered on the floor, and alcoves along the walls where
        /// Brigands can hide. A chest at the far end is the reward.
        /// </summary>
        private static RoomTemplate BuildAmbushRoom(LevelMaterials m)
        {
            return BuildRoom("Room_AmbushHall", RoomCategory.Ambush, 2, 1, 1f, 3, m, room =>
            {
                foreach (float x in new[] { 3f, 9.5f, 14.5f, 21f })
                {
                    DressPillar(Block($"Buttress_S_{x}", room, new Vector3(x - 0.5f, 0f, 0.4f), new Vector3(x + 0.5f, RoomHeight, 1.6f), m.Wall));
                    DressPillar(Block($"Buttress_N_{x}", room, new Vector3(x - 0.5f, 0f, 10.4f), new Vector3(x + 0.5f, RoomHeight, 11.6f), m.Wall));
                }

                ScatterBones(Block("Bones_1", room, new Vector3(9f, 0f, 4f), new Vector3(10.2f, 0.25f, 4.6f), m.Feature));
                ScatterBones(Block("Bones_2", room, new Vector3(15f, 0f, 7.5f), new Vector3(15.8f, 0.25f, 8.4f), m.Feature));

                // Where the dead lie (Hollows) and the alcoves (Brigands, from danger 2).
                Marker(room, MarkerKind.Enemy, new Vector3(8f, 0f, 6f), 90f);
                Marker(room, MarkerKind.Enemy, new Vector3(12f, 0f, 4.5f), 0f);
                Marker(room, MarkerKind.Enemy, new Vector3(16f, 0f, 6.5f), -90f);
                Marker(room, MarkerKind.Enemy, new Vector3(12f, 0f, 1.2f), 0f);
                Marker(room, MarkerKind.Enemy, new Vector3(12f, 0f, 10.8f), 180f);
                Marker(room, MarkerKind.Enemy, new Vector3(20f, 0f, 3.5f), -60f);

                Marker(room, MarkerKind.Chest, new Vector3(22.4f, 0f, 10.3f), -135f);
                Marker(room, MarkerKind.Crate, new Vector3(1.3f, 0f, 10.7f), 20f);
                Marker(room, MarkerKind.Crate, new Vector3(1.3f, 0f, 1.3f), 0f);

                var ambush = room.parent.gameObject.AddComponent<AmbushRoom>();
                ambush.Configure(new Vector3(16f, 3f, 8f));
            });
        }

        /// <summary>A small hidden vault with a chest and some loose valuables, and no guards.</summary>
        private static RoomTemplate BuildSecretRoom(LevelMaterials m)
        {
            return BuildRoom("Room_SecretVault", RoomCategory.Secret, 1, 1, 1f, 1, m, room =>
            {
                Block("Plinth", room, new Vector3(4.8f, 0f, 4.8f), new Vector3(7.2f, 0.4f, 7.2f), m.Feature);
                Prop(room, "Lamps/Candlestick_Small", new Vector3(5.1f, 0.4f, 6.9f), 0f, lit: true);
                Prop(room, "Lamps/Candlestick_Small", new Vector3(6.9f, 0.4f, 5.1f), 0f, lit: true);
                Prop(room, "Clutter/Amphora", new Vector3(1.2f, 0.6f, 1.2f), 0f);
                Prop(room, "Clutter/Scroll_Stack", new Vector3(10.6f, 0f, 1.4f), 30f);
                Prop(room, "Clutter/Key_Golden", new Vector3(6.6f, 0.4f, 6.8f), 50f);
                Light glow = CreatePointLight("VaultGlow", room, new Vector3(6f, 2f, 6f), 8f, 2.5f);
                glow.color = new Color(1f, 0.8f, 0.45f);

                Marker(room, MarkerKind.Chest, new Vector3(6f, 0.4f, 6f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(3f, 0f, 3f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(9f, 0f, 9f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(3f, 0f, 9f), 0f);
            });
        }

        /// <summary>
        /// The cracked wall placed across a secret room's doorway. Its pivot sits at the doorway's
        /// centre on the floor, with its local X along the doorway, filling both rooms' walls.
        /// </summary>
        private static BreakableWall BuildBreakableWallPrefab(LevelMaterials m)
        {
            var root = new GameObject("BreakableWall");
            GameObject intact = Block("Cracked", root.transform, new Vector3(-DoorwayWidth * 0.5f - 0.05f, 0f, -WallThickness - 0.02f),
                new Vector3(DoorwayWidth * 0.5f + 0.05f, DoorwayHeight + 0.02f, WallThickness + 0.02f), m.Cracked);
            var rubble = new GameObject("Rubble");
            rubble.transform.SetParent(root.transform, false);
            GameObject pileA = Block("Pile_A", rubble.transform, new Vector3(-1.1f, 0f, -0.9f), new Vector3(-0.2f, 0.35f, -0.2f), m.Cracked);
            GameObject pileB = Block("Pile_B", rubble.transform, new Vector3(0.3f, 0f, 0.2f), new Vector3(1.1f, 0.3f, 0.9f), m.Cracked);
            Object.DestroyImmediate(pileA.GetComponent<Collider>());
            Object.DestroyImmediate(pileB.GetComponent<Collider>());
            rubble.SetActive(false);

            root.AddComponent<BreakableWall>().Configure(intact, rubble);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, BreakableWallPrefabPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<BreakableWall>();
        }
    }
}

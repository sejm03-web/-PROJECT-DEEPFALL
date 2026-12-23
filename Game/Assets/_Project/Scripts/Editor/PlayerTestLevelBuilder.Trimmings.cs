using System.Collections.Generic;
using Deepfall.Dungeon;
using Deepfall.World;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>Fills the bare walls and corners of finished rooms (0.12.8). Looks only: nothing solid, and never beside loot, cover or a door.</summary>
    public static partial class PlayerTestLevelBuilder
    {
        private static void Trim(Transform root, Dressing dressing, string name, DungeonPlace place, int width, int depth, float height)
        {
            // What is there already, as seen from above.
            var taken = new List<Vector3>();
            foreach (Dressing group in root.GetComponentsInChildren<Dressing>(true))
            {
                foreach (Dressing.Placement each in group.Placements)
                {
                    if (each.key != "Tiles/Arch")
                    {
                        taken.Add(group.transform.TransformPoint(each.position));
                    }
                }
            }

            var blocks = new List<Bounds>();
            foreach (Transform each in root.GetComponentsInChildren<Transform>(true))
            {
                var box = each.GetComponent<BoxCollider>();
                if (box == null)
                {
                    if (each.childCount == 0 && each.position.y < 2.5f && each.GetComponent<Light>() == null)
                    {
                        taken.Add(each.position);
                    }

                    continue;
                }

                Bounds bounds = each.TryGetComponent(out Renderer renderer) ? renderer.bounds : new Bounds(each.TransformPoint(box.center), Vector3.Scale(each.lossyScale, box.size));
                bool shell = each.name.StartsWith("Wall") || bounds.max.y < 0.05f || bounds.size.x > 11f || bounds.size.z > 11f || bounds.min.y > 4.4f || bounds.center.x < 0.45f || bounds.center.z < 0.45f || bounds.center.x > width * Cell - 0.45f || bounds.center.z > depth * Cell - 0.45f;
                if (!shell)
                {
                    blocks.Add(bounds);
                }
            }

            // What hangs on a wall is not in the way of what lies beneath it.
            bool Clear(Vector3 at, float around, bool low = false)
            {
                var flat = new Vector2(at.x, at.z);
                return taken.TrueForAll(t => low && t.y > 1.2f || Vector2.Distance(new Vector2(t.x, t.z), flat) > around) && blocks.TrueForAll(b => b.SqrDistance(new Vector3(at.x, b.center.y, at.z)) > around * around * 0.5f)
                    && Grounded(root, at);
            }

            void Put(string key, Vector3 at, float yaw, float scale)
            {
                Piece(dressing, key, at, yaw, Vector3.one * scale);
                taken.Add(at);
            }

            var random = new System.Random(name.Length * 31 + name[name.Length - 1] * 7 + name[5]);
            foreach (SocketInfo socket in RoomBlueprint.AllEdgeSockets(width, depth))
            {
                Vector3 centre = RoomTemplate.DoorwayCentre(socket), across = RoomTemplate.DoorwayAcross(socket.side), inward = Vector3.Cross(across, Vector3.up);
                Vector3 middle = new Vector3(width, 0f, depth) * Cell * 0.5f;
                inward = Vector3.Dot(inward, middle - centre) < 0f ? -inward : inward;
                foreach (float side in new[] { -4.4f, 4.4f })
                {
                    Vector3 wall = centre + across * side + inward * (WallThickness + 0.02f);
                    int pick = random.Next(10);
                    if (pick < 4 && Clear(wall, 1.4f))
                    {
                        Put(place == DungeonPlace.Fortress ? "Trimmings/Shackles" : "Furniture/Banner", wall + Vector3.up * (pick == 3 ? 4.1f : 4.2f), Yaw(inward), 0.8f);
                    }
                    else if (pick < 7 && place != DungeonPlace.Cathedral && Clear(wall, 1f))
                    {
                        Put("Trimmings/Shackles", wall + Vector3.up * 1.35f, Yaw(inward), 1f);
                    }
                }
            }

            foreach (float x in new[] { 1.15f, width * Cell - 1.15f })
            {
                foreach (float z in new[] { 1.15f, depth * Cell - 1.15f })
                {
                    var corner = new Vector3(x, 0f, z);
                    int pick = random.Next(10);
                    if (pick < 8 && Clear(corner, 1.2f, true))
                    {
                        Put(pick < 4 ? "Trimmings/Rubble" : "Trimmings/Bones", corner, random.Next(360), 0.85f + random.Next(4) * 0.1f);
                    }
                }
            }

            if (place == DungeonPlace.Cathedral || place == DungeonPlace.Fortress || height > RoomHeight)
            {
                return;
            }

            for (int cx = 0; cx < width; cx++)
            {
                for (int cz = 0; cz < depth; cz++)
                {
                    // Out in the room, high enough to walk beneath.
                    float turn = random.Next(360) * Mathf.Deg2Rad;
                    Vector3 at = new Vector3((cx + 0.5f) * Cell + Mathf.Cos(turn) * 2.8f, 0f, (cz + 0.5f) * Cell + Mathf.Sin(turn) * 2.8f);
                    if (random.Next(3) == 0 && Clear(at, 1.6f))
                    {
                        Put("Trimmings/Cage", at + Vector3.up * 4.92f, random.Next(360), 1f);
                    }
                }
            }
        }

        /// <summary>Whether there is floor at the usual height under a spot, rather than a pit, stairs or water.</summary>
        private static bool Grounded(Transform root, Vector3 at)
        {
            foreach (BoxCollider box in root.GetComponentsInChildren<BoxCollider>(true))
            {
                if (!box.isTrigger && box.TryGetComponent(out Renderer renderer))
                {
                    Bounds b = renderer.bounds;
                    if (Mathf.Abs(b.max.y) < 0.03f && at.x > b.min.x && at.x < b.max.x && at.z > b.min.z && at.z < b.max.z)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}

using System.Collections.Generic;
using Deepfall.Dungeon;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Nothing to loot stands in front of a doorway (0.12.12): players could squeeze by, but enemies could not follow.</summary>
    public sealed class ClearDoorwayTests
    {
        /// <summary>Half a crate and half an enemy, from the middle of the way through.</summary>
        private const float Beside = 1.3f;
        private const float Before = 2.4f;

        [Test]
        public void LootLeavesEveryDoorwayClear()
        {
            var faults = new List<string>();
            int looked = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/Rooms" }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (!prefab.TryGetComponent(out RoomTemplate room))
                {
                    continue;
                }

                foreach (MarkerKind kind in new[] { MarkerKind.Crate, MarkerKind.Chest })
                {
                    foreach (RoomMarker marker in room.Markers(kind))
                    {
                        Vector3 at = prefab.transform.InverseTransformPoint(marker.transform.position);
                        foreach (RoomTemplate.Doorway doorway in room.Doorways)
                        {
                            looked++;
                            Vector3 way = at - RoomTemplate.DoorwayCentre(doorway.socket), across = RoomTemplate.DoorwayAcross(doorway.socket.side);
                            float beside = Mathf.Abs(Vector3.Dot(way, across)), before = Mathf.Abs(Vector3.Dot(way, Vector3.Cross(Vector3.up, across)));
                            if (Mathf.Abs(way.y) < 1f && beside < Beside && before < Before)
                            {
                                faults.Add($"{prefab.name}: {kind} at {at}, {beside:0.0} m from the middle of the {doorway.socket.side} way through and {before:0.0} m before it");
                            }
                        }
                    }
                }
            }

            Assert.That(looked, Is.GreaterThan(200));
            Assert.That(faults, Is.Empty, string.Join("\n", faults));
        }
    }
}

using Deepfall.Dungeon;
using Deepfall.World;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests.EditMode
{
    /// <summary>Fires burn low in the Forgotten Fortress and as usual elsewhere (0.12.10).</summary>
    public class PlaceFireTests
    {
        [TestCase(DungeonPlace.Dungeon, 2f)]
        [TestCase(DungeonPlace.Cathedral, 2f)]
        [TestCase(DungeonPlace.Fortress, 1.2f)]
        public void FiresBurnLowOnlyInTheFortress(DungeonPlace place, float expected)
        {
            var root = new GameObject("Room");
            try
            {
                var room = root.AddComponent<RoomTemplate>();
                var fire = new GameObject("Flame");
                fire.transform.SetParent(root.transform);
                var light = fire.AddComponent<Light>();
                light.intensity = 2f;
                fire.AddComponent<FireLight>();
                PlaceLook.Tint(room, place);
                Assert.That(light.intensity, Is.EqualTo(expected).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}

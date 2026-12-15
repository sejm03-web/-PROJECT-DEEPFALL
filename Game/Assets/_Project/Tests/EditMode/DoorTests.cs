using Deepfall.Core;
using Deepfall.Interaction;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    public sealed class DoorTests
    {
        [Test]
        public void ADoorBreaksAfterAFewBlowsAndIsGone()
        {
            var hinge = new GameObject("Door");
            var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.transform.SetParent(hinge.transform, false);
            Door door = hinge.AddComponent<Door>();
            try
            {
                Assert.That(door.Blocks, Is.True);
                Assert.That(Door.DefaultStrength, Is.LessThanOrEqualTo(50f), "flimsy: a few blows");

                door.ApplyDamage(new DamageInfo(15f, null, Vector3.forward, Vector3.zero, 0f));
                Assert.That(door.IsBroken, Is.False);
                Assert.That(door.Remaining, Is.EqualTo(Door.DefaultStrength - 15f));

                door.ApplyDamage(new DamageInfo(100f, null, Vector3.forward, Vector3.zero, 0f));
                Assert.That(door.IsBroken, Is.True);
                Assert.That(door.Blocks, Is.False, "enemies can walk through");
                Assert.That(panel.activeSelf, Is.False, "the panel and its obstacle are gone");
                Assert.That(door.CanInteract(null), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(hinge);
            }
        }
    }
}

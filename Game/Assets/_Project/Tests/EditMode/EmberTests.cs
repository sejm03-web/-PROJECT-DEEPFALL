using Deepfall.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Enemies' eyes (0.13.1).</summary>
    public sealed class EmberTests
    {
        [Test]
        public void EyesBurnBrighterOnceSomeoneIsSeen()
        {
            foreach (EnemyState state in System.Enum.GetValues(typeof(EnemyState)))
            {
                bool dark = state == EnemyState.Dead || state == EnemyState.Dormant;
                bool calm = state == EnemyState.Idle || state == EnemyState.Returning;
                Assert.That(Embers.HeatIn(state), Is.EqualTo(dark ? 0f : calm ? Embers.Calm : Embers.Roused), state.ToString());
            }
        }

        [Test]
        public void KindsHaveTheirOwnColours()
        {
            Assert.That(Embers.ColourOf("Hollow"), Is.EqualTo(Embers.Dead));
            Assert.That(Embers.ColourOf("DrownedHollow").g, Is.GreaterThan(Embers.ColourOf("DrownedHollow").r));
            Assert.That(Embers.ColourOf("Wraith").b, Is.GreaterThan(Embers.ColourOf("Wraith").r));
        }

        [Test]
        public void EyesAreRoundAndGlowSoftly()
        {
            GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                eye.name = "Eye_L";
                var renderer = eye.GetComponent<Renderer>();
                Assert.That(Embers.IsEye(renderer));
                new Embers(new[] { renderer }, "Hollow").Show(Embers.Roused);
                Assert.That(eye.GetComponent<MeshFilter>().sharedMesh.name, Is.EqualTo("Ember"));
                Assert.That(eye.transform.Find("EmberHalo"), Is.Not.Null);
                new Embers(new[] { renderer }, "Hollow").Show(0f);
                Assert.That(eye.transform.Find("EmberHalo").GetComponents<Renderer>()[0].sharedMaterial, Is.Not.Null);
            }
            finally
            {
                Object.DestroyImmediate(eye);
            }
        }
    }
}

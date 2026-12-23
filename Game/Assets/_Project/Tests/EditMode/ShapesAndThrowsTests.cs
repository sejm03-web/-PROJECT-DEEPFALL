using System.IO;
using System.Linq;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Items;
using Deepfall.Net;
using Deepfall.Player;
using Deepfall.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>The last placeholder shapes, and throws seen by everyone (0.7.2).</summary>
    public sealed class ShapesAndThrowsTests
    {
        private const string Prefabs = "Assets/_Project/Prefabs/";

        private sealed class Target : MonoBehaviour, IDamageable
        {
            public float Taken;
            public bool IsDead => false;

            public float ApplyDamage(in DamageInfo info)
            {
                Taken += info.Amount;
                return info.Amount;
            }
        }

        [Test]
        public void ACrawlersFeetReachTheFloorAndItsHeadCanBeHit()
        {
            GameObject crawler = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "BloatedCrawler.prefab"));
            try
            {
                var legs = crawler.GetComponent<CrawlerLegs>();
                Assert.That(legs.Count, Is.EqualTo(4));
                foreach (float cycle in new[] { 0f, 0.3f, 0.7f, 0.9f })
                {
                    legs.Pose(cycle, Vector3.forward, 1f);
                    foreach (Transform lower in crawler.GetComponentsInChildren<Transform>().Where(t => t.name == "Limb_Lower"))
                    {
                        Vector3 foot = lower.TransformPoint(0f, 0f, 0.5f);
                        Assert.That(foot.y, Is.InRange(-0.02f, 0.22f), $"at {cycle}");
                    }
                }

                float front = crawler.GetComponentsInChildren<MeshFilter>().Where(m => m.name == "Head" || m.name == "Sac")
                    .Max(m => m.GetComponent<Renderer>().bounds.max.z);
                Assert.That(front, Is.LessThan(crawler.GetComponent<CapsuleCollider>().radius + 0.2f));
                Assert.That(crawler.GetComponentsInChildren<MeshFilter>().All(m => m.sharedMesh != null), "every part has a shape without any art pack");
            }
            finally
            {
                Object.DestroyImmediate(crawler);
            }
        }

        [Test]
        public void AKneeKeepsBothPartsOfALimbTheirLength()
        {
            var joint = new Vector3(0.2f, 0.5f, 0.3f);
            var foot = new Vector3(0.5f, 0f, 0.5f);
            Vector3 knee = CrawlerLegs.Knee(joint, foot, 0.36f, 0.5f, Vector3.up);
            Assert.That(Vector3.Distance(joint, knee), Is.EqualTo(0.36f).Within(0.001f));
            Assert.That(Vector3.Distance(knee, foot), Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(knee.y, Is.GreaterThan(0.4f), "it bends upwards");
        }

        [Test]
        public void AStepEndsWhereTheNextBegins()
        {
            Assert.That(Vector3.Distance(CrawlerLegs.Step(0.9999f, Vector3.forward), CrawlerLegs.Step(0f, Vector3.forward)), Is.LessThan(0.01f));
            float planted = CrawlerLegs.Planted;
            Assert.That(Vector3.Distance(CrawlerLegs.Step(planted - 0.0001f, Vector3.forward), CrawlerLegs.Step(planted, Vector3.forward)), Is.LessThan(0.01f));
            Assert.That(CrawlerLegs.Step(0.3f, Vector3.forward).y, Is.Zero, "planted feet stay down");
        }

        [Test]
        public void TheBrigandHoldsAFlintlockThatFiresFromItsMuzzle()
        {
            var brigand = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Brigand.prefab");
            Dressing pistol = brigand.GetComponentsInChildren<Dressing>(true).Single(d => d.name == "Pistol");
            Assert.That(pistol.Placements[0].key, Is.EqualTo("Pirate/Flintlock"));
            Assert.That(pistol.Hidden.Count, Is.EqualTo(2), "the plain pistol is hidden, the blade is not");
            GameObject model = DressingCatalogue.Active != null ? DressingCatalogue.Active.Find("Pirate/Flintlock") : null;
            if (model == null)
            {
                Assert.Ignore("The weapon pack isn't here.");
            }

            GameObject made = Object.Instantiate(brigand);
            try
            {
                Dressing worn = made.GetComponentsInChildren<Dressing>(true).Single(d => d.name == "Pistol");
                worn.Apply(DressingCatalogue.Active);
                Bounds bounds = worn.Pieces[0].GetComponentInChildren<Renderer>().bounds;
                Transform muzzle = made.GetComponentsInChildren<Transform>().Single(t => t.name == "Muzzle");
                Assert.That(bounds.max.z, Is.EqualTo(muzzle.position.z).Within(0.04f));
            }
            finally
            {
                Object.DestroyImmediate(made);
            }
        }

        [Test]
        public void AThrowSurvivesBeingSentIntact()
        {
            byte[] data = CoopThrows.Pack(3, 0, "Firebomb", new Vector3(1f, 2f, 3f), new Vector3(-4f, 5f, 6f));
            using BinaryReader reader = CoopCodec.Read(data);
            Assert.That(reader.ReadUInt64(), Is.EqualTo(3));
            Assert.That(reader.ReadByte(), Is.Zero);
            Assert.That(reader.ReadString(), Is.EqualTo("Firebomb"));
            Assert.That(reader.ReadVector(), Is.EqualTo(new Vector3(1f, 2f, 3f)));
            Assert.That(reader.ReadVector(), Is.EqualTo(new Vector3(-4f, 5f, 6f)));
            Assert.That(CoopMessage.All, Does.Contain(CoopMessage.Throw), "it is listened for");
        }

        [Test]
        public void EveryThrowableAndBurningWeaponIsKnownByName()
        {
            string path = AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:ItemCatalogue")[0]);
            var catalogue = AssetDatabase.LoadAssetAtPath<ItemCatalogue>(path);
            ThrowableDefinition[] kinds = CoopThrows.Kinds(catalogue).Distinct().ToArray();
            Assert.That(kinds.Select(k => k.name).Distinct().Count(), Is.EqualTo(kinds.Length), "no two share a name");
            Assert.That(kinds.Any(k => k.kind == ThrowableKind.Firebomb));
            Assert.That(kinds.Length, Is.GreaterThanOrEqualTo(10));
        }

        [Test]
        public void WhatAFallenPlayerWoreSurvivesBeingSent()
        {
            var wore = new FigureGear { Head = 1, Chest = 5, Hands = 2, Legs = 11, Boots = 10, Weapon = 3, Fine = 1, Tint = new Color32(10, 20, 30, 255) };
            byte[] data = CoopCodec.Write(writer => writer.WriteGear(wore));
            using BinaryReader reader = CoopCodec.Read(data);
            Assert.That(reader.ReadGear(), Is.EqualTo(wore));
        }

        [TestCase(false, true)]
        [TestCase(true, false)]
        public void OnlyTheOneWhoLitAFireBurnsDoorsWithIt(bool copy, bool burns)
        {
            var kind = ScriptableObject.CreateInstance<ThrowableDefinition>();
            kind.fireRadius = 1f;
            kind.fireDuration = 5f;
            kind.damagePerSecond = 10f;
            var at = new Vector3(0f, 900f, 0f);
            GameObject door = GameObject.CreatePrimitive(PrimitiveType.Cube);
            door.transform.position = at + Vector3.up;
            Target target = door.AddComponent<Target>();
            var fire = new GameObject("Fire").AddComponent<FirePatch>();
            fire.transform.position = at;
            try
            {
                Physics.SyncTransforms();
                fire.SetUp(kind, copy);
                fire.Burn(3f);
                Assert.That(target.Taken, Is.EqualTo(burns ? 3f : 0f));
            }
            finally
            {
                Object.DestroyImmediate(door);
                Object.DestroyImmediate(fire.gameObject);
                Object.DestroyImmediate(kind);
            }
        }
    }
}

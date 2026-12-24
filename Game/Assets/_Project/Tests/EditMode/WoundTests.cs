using System.Collections.Generic;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Wounds, blood on floors and walls, and stained weapons (0.17.3).</summary>
    public sealed class WoundTests
    {
        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void Clear()
        {
            foreach (GameObject made in _made)
            {
                Object.DestroyImmediate(made);
            }

            _made.Clear();
            BladeStain.Clean();
        }

        private static DamageInfo Blow(Vector3 at, Vector3 swing) => new DamageInfo(20f, null, Vector3.back, at, 0.5f) { Swing = swing, BleedChance = 0.2f };

        [Test]
        public void EachKindOfBlowLeavesItsOwnMark()
        {
            Assert.AreEqual(BloodMark.Cut, WoundRules.Of(Blow(Vector3.zero, Vector3.right)));
            Assert.AreEqual(BloodMark.Puncture, WoundRules.Of(new DamageInfo(20f, null, Vector3.back, Vector3.zero, 0.5f) { Unblockable = true }));
            Assert.AreEqual(BloodMark.Bruise, WoundRules.Of(new DamageInfo(20f, null, Vector3.back, Vector3.zero, 0.5f)));
        }

        [Test]
        public void WhatRunsFromACutRunsDown()
        {
            foreach (Vector3 swing in new[] { Vector3.right, Vector3.left, new Vector3(1f, -2f, 0f), new Vector3(-1f, 2f, 0f), Vector3.up, Vector3.down })
            {
                Vector3 along = WoundRules.Along(BloodMark.Cut, Blow(Vector3.zero, swing));
                Assert.AreEqual(1f, along.magnitude, 0.001f);
                Assert.Less(Mathf.Abs(along.y), 0.72f, "never steeper than halfway");
                Assert.Greater(Vector3.Cross(Vector3.back, along).y, 0.6f, $"the picture's top is up, for {swing}");
            }
        }

        [Test]
        public void EveryPictureIsOnTheSheet()
        {
            foreach (BloodMark mark in System.Enum.GetValues(typeof(BloodMark)))
            {
                for (int version = 0; version < 9; version++)
                {
                    Vector2 corner = WoundRules.Corner(mark, version);
                    Assert.That(corner.x, Is.InRange(0f, 0.75f));
                    Assert.That(corner.y, Is.InRange(0f, 0.75f));
                }
            }

            Assert.AreEqual(new Vector2(0f, 0.75f), WoundRules.Corner(BloodMark.Cut, 0), "the first picture is top left");
        }

        [TestCase("Hollow", true)]
        [TestCase("Brigand", false)]
        [TestCase("TunnelHound", false)]
        [TestCase("GraveWarden", true)]
        public void AnEnemyLooksWorseTheNearerItIsToFalling(string name, bool dry)
        {
            GameObject body = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Deepfall.EditorTools.OwnMonsters.PrefabPath(name)));
            _made.Add(body);
            EnemyWounds wounds = EnemyWounds.Attach(body, null, body.GetComponentsInChildren<Renderer>(), dry);
            Assert.IsNotNull(wounds, "its shape can be read");
            Bounds bounds = body.GetComponentInChildren<SkinnedMeshRenderer>().bounds;
            Vector3 chest = new Vector3(bounds.center.x, Mathf.Lerp(bounds.min.y, bounds.max.y, 0.6f), bounds.max.z);
            wounds.Mark(Blow(chest, Vector3.right), 0.9f);
            Assert.AreEqual(1, wounds.Count, "one blow, one mark");
            Assert.AreEqual(0, wounds.Stage);
            wounds.Mark(Blow(chest, Vector3.left), 0.5f);
            Assert.AreEqual(1, wounds.Stage);
            Assert.AreEqual(3, wounds.Count, "a second mark, and soaked clothes");
            wounds.Mark(Blow(chest, Vector3.left), 0.1f);
            Assert.AreEqual(2, wounds.Stage);
            for (int i = 0; i < 30; i++)
            {
                wounds.Mark(Blow(chest, Vector3.left), 0.1f);
            }

            foreach (SkinnedMeshRenderer drawn in body.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (drawn.name == "Wounds")
                {
                    Assert.AreEqual(drawn.sharedMesh.vertexCount, drawn.sharedMesh.boneWeights.Length, "it bends with the body");
                    Assert.Less(drawn.sharedMesh.vertexCount, 40000);
                }
            }

            Assert.LessOrEqual(wounds.Count, WoundRules.Most * body.GetComponentsInChildren<Renderer>().Length, "never without end");
        }

        [TestCase("Dagger")]
        [TestCase("Cutlass")]
        [TestCase("Club")]
        [TestCase("WarHammer")]
        public void AWeaponIsStainedMoreAsItIsUsedAndWipedCleanAtTheHub(string name)
        {
            var weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>($"Assets/_Project/Data/Weapons/{name}.asset");
            Assert.AreEqual(0, BladeStain.LevelOf(weapon));
            int last = 0;
            for (int blow = 0; blow < 9; blow++)
            {
                BladeStain.Soil(weapon, false);
                Assert.GreaterOrEqual(BladeStain.LevelOf(weapon), last);
                last = BladeStain.LevelOf(weapon);
            }

            Assert.AreEqual(3, last);
            BladeStain.Clean();
            Assert.AreEqual(0, BladeStain.LevelOf(weapon));
        }

        [Test]
        public void GunsAndHandsAreNotStained()
        {
            foreach (string name in new[] { "Musket", "Fists" })
            {
                var weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>($"Assets/_Project/Data/Weapons/{name}.asset");
                BladeStain.Soil(weapon, false);
                Assert.AreEqual(0, BladeStain.LevelOf(weapon), name);
            }
        }

        [Test]
        public void MarksAreTrimmedToTheirPicture()
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(cube);
            WoundPatch patch = WoundPatch.Cut(WoundPatch.Read(cube.GetComponent<MeshFilter>().sharedMesh), Vector3.forward * 0.5f, Vector3.forward, Vector3.right, 0.1f, 0.001f, BloodMark.Soak, 0);
            Assert.IsNotNull(patch);
            foreach (Vector3 point in patch.Points)
            {
                Assert.LessOrEqual(Mathf.Abs(point.x), 0.101f);
                Assert.LessOrEqual(Mathf.Abs(point.y), 0.101f);
            }
        }

        [Test]
        public void EveryKindOfMarkHasItsLook()
        {
            foreach (BloodKind kind in System.Enum.GetValues(typeof(BloodKind)))
            {
                Assert.IsNotNull(BloodDrips.Look(kind), kind.ToString());
            }
        }

        [Test]
        public void FloorMarksNeverPileUp()
        {
            var pool = new GameObject("Pool").AddComponent<BloodPool>();
            _made.Add(pool.gameObject);
            pool.Begin(16, BloodDrips.Look(BloodKind.Wet));
            for (int i = 0; i < 200; i++)
            {
                pool.Add(Vector3.right * i, Vector3.up, Vector3.forward, 0.3f, BloodMark.Splash);
            }

            Assert.AreEqual(64, pool.GetComponent<MeshFilter>().sharedMesh.vertexCount);
        }
    }
}

using System.Linq;
using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.EditorTools;
using Deepfall.Hub;
using Deepfall.Items;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>What the 0.14.7 playtest turned up, so that none of it comes back (0.14.8).</summary>
    public sealed class HoldAndShapeTests
    {
        [Test]
        public void EveryFacetKnowsWhichWayItFaces()
        {
            // One that doesn't is drawn as a pixel of no colour at all, which the glow then spreads into a white ball.
            string[] places = { "Assets/_Project/Models", "Assets/_Project/Made" };
            foreach (string path in AssetDatabase.FindAssets("t:Mesh", places).Select(AssetDatabase.GUIDToAssetPath).Distinct())
            {
                foreach (Mesh mesh in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>())
                {
                    Vector3[] normals = mesh.normals;
                    int lost = normals.Count(n => !(n.sqrMagnitude > 0.25f && n.sqrMagnitude < 4f));
                    Assert.That(lost, Is.Zero, $"{path} [{mesh.name}] of {normals.Length}");
                }
            }
        }

        [Test]
        public void TwoHandedWeaponsAreHeldWithTheHandsTogether()
        {
            foreach (WeaponDefinition weapon in AssetDatabase.FindAssets("t:WeaponDefinition", new[] { "Assets/_Project/Data/Weapons" })
                .Select(g => AssetDatabase.LoadAssetAtPath<WeaponDefinition>(AssetDatabase.GUIDToAssetPath(g))).Where(w => w.visual == WeaponVisual.Club || w.visual == WeaponVisual.Hammer))
            {
                foreach (WeaponPose pose in new[] { weapon.idlePose, weapon.guardPose, weapon.light.startPose, weapon.light.endPose, weapon.heavy.startPose, weapon.heavy.endPose }
                    .Concat(weapon.lightCombo.SelectMany(b => new[] { b.startPose, b.endPose })))
                {
                    Assert.That(pose.supportHand, Is.InRange(-0.14f, -0.08f), weapon.name);
                }

                Assert.That((Quaternion.Euler(weapon.idlePose.pitch, weapon.idlePose.yaw, 0f) * Vector3.forward).y, Is.GreaterThan(0.75f), $"{weapon.name} isn't held up");
            }
        }

        [Test]
        public void ABarrelSoundsLikeOneAndAChestDoesNot()
        {
            int barrels = 0;
            foreach (LootContainer container in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs" })
                .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)).GetComponent<LootContainer>()).Where(c => c != null))
            {
                bool barrel = container.TryGetComponent(out Deepfall.World.SearchedLook look) && look.Tips && container.DisplayName != "Burial Urn";
                barrels += barrel ? 1 : 0;
                Assert.That(container.OpeningSound == Sound.BarrelOpen, Is.EqualTo(barrel), container.name);
            }

            Assert.That(barrels, Is.GreaterThanOrEqualTo(2));
        }

        [Test]
        public void TradersHaveFacesThatMove()
        {
            foreach (string name in OwnTownsfolk.Names)
            {
                GameObject person = Object.Instantiate(OwnTownsfolk.Find(name));
                try
                {
                    SkinnedMeshRenderer face = person.GetComponentsInChildren<SkinnedMeshRenderer>().Single(s => s.sharedMesh.GetBlendShapeIndex("Blink") >= 0);
                    Assert.That(face.sharedMaterials.Length, Is.EqualTo(face.sharedMesh.subMeshCount), name);
                    int blink = face.sharedMesh.GetBlendShapeIndex("Blink");
                    float most = 0f, least = 100f;
                    for (int i = 0; i < 900; i++)
                    {
                        person.GetComponent<HubPerson>().Pose(i / 60f, 1f / 60f, new Vector3(0.5f, 1.6f, 2f));
                        most = Mathf.Max(most, face.GetBlendShapeWeight(blink));
                        least = Mathf.Min(least, face.GetBlendShapeWeight(blink));
                    }

                    Assert.That(most, Is.GreaterThan(80f), $"{name} never blinks");
                    Assert.That(least, Is.LessThan(1f), $"{name} never opens their eyes");
                }
                finally
                {
                    Object.DestroyImmediate(person);
                }
            }
        }
    }
}

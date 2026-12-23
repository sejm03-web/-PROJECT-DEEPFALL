using System.Collections.Generic;
using System.Linq;
using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Items;
using Deepfall.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>The blunderbuss, smoke bomb, powder grenade and holy water (0.7.3).</summary>
    public sealed class FlasksAndShotTests
    {
        private const string Data = "Assets/_Project/Data/";

        private readonly List<GameObject> _made = new List<GameObject>();

        private sealed class Target : MonoBehaviour, IDamageable
        {
            public readonly List<DamageInfo> Blows = new List<DamageInfo>();
            public bool IsDead => false;

            public float ApplyDamage(in DamageInfo info)
            {
                Blows.Add(info);
                return info.Amount;
            }
        }

        [TearDown]
        public void Clear()
        {
            foreach (GameObject thing in _made.Where(thing => thing != null))
            {
                Object.DestroyImmediate(thing);
            }

            _made.Clear();
        }

        private GameObject Box(Vector3 at, Vector3 size)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.position = at;
            box.transform.localScale = size;
            _made.Add(box);
            Physics.SyncTransforms();
            return box;
        }

        private static ThrowableDefinition Kind(string name) => AssetDatabase.LoadAssetAtPath<ThrowableDefinition>(Data + "Throwables/" + name + ".asset");

        private static WeaponDefinition Weapon(string name) => AssetDatabase.LoadAssetAtPath<WeaponDefinition>(Data + "Weapons/" + name + ".asset");

        // ------------------------------------------------------------ Shot

        [Test]
        public void PelletsFillTheConeEvenlyAndABallFliesStraight()
        {
            Vector2 middle = Vector2.zero;
            for (int i = 0; i < 12; i++)
            {
                Vector2 stray = PelletRules.Stray(i, 12, 7f, 40f);
                Assert.That(stray.magnitude, Is.LessThanOrEqualTo(7f));
                middle += stray / 12f;
            }

            Assert.That(middle.magnitude, Is.LessThan(1f), "no side is favoured");
            Assert.That(PelletRules.Stray(0, 1, 7f, 40f), Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void PelletsThatHitTheSameThingLandAsOneBlow()
        {
            Target near = Box(Vector3.zero, Vector3.one).AddComponent<Target>();
            Target far = Box(Vector3.right * 3f, Vector3.one).AddComponent<Target>();
            var tally = new ShotTally();
            for (int i = 0; i < 9; i++)
            {
                tally.Add(i < 6 ? near : far, 14f, Vector3.zero, new Vector3(0f, 0.3f, 1f));
            }

            tally.Land(near.gameObject, 3f, 12);
            Assert.That(near.Blows.Count, Is.EqualTo(1));
            Assert.That(near.Blows[0].Amount, Is.EqualTo(84f).Within(0.01f));
            Assert.That(near.Blows[0].Impact, Is.EqualTo(3f).Within(0.01f), "half the pellets stagger in full");
            Assert.That(far.Blows.Count, Is.EqualTo(1));
            Assert.That(far.Blows[0].Impact, Is.EqualTo(1.5f).Within(0.01f), "a quarter, half as hard");
            tally.Land(near.gameObject, 3f, 12);
            Assert.That(near.Blows.Count, Is.EqualTo(1), "nothing is left over for the next shot");
        }

        [Test]
        public void TheBlunderbussIsDeadlyUpCloseAndFeebleAtRange()
        {
            FirearmSettings gun = Weapon("Blunderbuss").firearm;
            Assert.That(gun.pellets * gun.DamageAt(2f), Is.GreaterThan(Weapon("Musket").firearm.DamageAt(2f)));
            Assert.That(gun.pellets * gun.DamageAt(12f), Is.LessThan(Weapon("FlintlockPistol").firearm.DamageAt(12f)));
            Assert.That(gun.ammunition, Is.Not.Null);
            Assert.That(gun.reloadStages.Sum(stage => stage.duration), Is.InRange(8f, 11f));
            foreach (string single in new[] { "Musket", "FlintlockPistol", "DoubleBarrelPistol", "QuickloadingPistol" })
            {
                Assert.That(Weapon(single).firearm.pellets, Is.EqualTo(1), single);
            }
        }

        [TestCase("Musket", WeaponVisual.Musket)]
        [TestCase("Blunderbuss", WeaponVisual.Blunderbuss)]
        public void ALongGunsModelEndsWhereItsShotLeaves(string name, WeaponVisual visual)
        {
            GameObject player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab"));
            _made.Add(player);
            Transform gun = player.GetComponentInChildren<WeaponViewmodel>(true).transform.Find("WeaponPivot/Hand/" + name);
            Transform muzzle = gun.Find("Muzzle");
            Assert.That(muzzle.localPosition.z, Is.EqualTo(visual.BarrelEnd()).Within(0.001f));
            float end = gun.GetComponentsInChildren<MeshFilter>(true).Max(part => part.sharedMesh.bounds.max.z);
            Assert.That(end, Is.EqualTo(visual.BarrelEnd()).Within(0.01f), "the shape made in code");

            DressingCatalogue catalogue = DressingCatalogue.Active;
            if (gun.TryGetComponent(out Dressing dressing) && catalogue != null && dressing.Apply(catalogue))
            {
                float reach = dressing.Pieces.SelectMany(piece => piece.GetComponentsInChildren<MeshFilter>(true)).Max(part =>
                {
                    Bounds bounds = part.sharedMesh.bounds;
                    return Mathf.Max(gun.InverseTransformPoint(part.transform.TransformPoint(bounds.max)).z, gun.InverseTransformPoint(part.transform.TransformPoint(bounds.min)).z);
                });
                Assert.That(reach, Is.EqualTo(visual.BarrelEnd()).Within(0.04f), "the pack's model");
            }
        }

        // ------------------------------------------------------------ Smoke

        [Test]
        public void SmokeHidesWhatIsBehindItButNotWhatIsClose()
        {
            SmokeCloud cloud = SmokeCloud.Create(Vector3.zero, 3.5f, 8f);
            _made.Add(cloud.gameObject);
            cloud.Pass(1f);
            var eye = new Vector3(0f, 1.6f, -8f);
            var behind = new Vector3(0f, 1f, 8f);
            Assert.That(SmokeCloud.Hides(eye, behind), "through the middle");
            Assert.That(SmokeCloud.Hides(eye, new Vector3(0f, 1f, 0f)), "standing in it");
            Assert.That(SmokeCloud.Hides(eye, new Vector3(9f, 1f, 0f)), Is.False, "off to one side");
            Assert.That(SmokeCloud.Hides(new Vector3(0f, 1.6f, -0.8f), new Vector3(0f, 1f, 0.6f)), Is.False, "within arm's reach");
            Assert.That(EnemyPerception.HasLineOfSight(eye, behind, cloud.transform, cloud.transform), Is.False, "so enemies can't see");

            cloud.Pass(8f);
            Assert.That(SmokeCloud.Hides(eye, behind), Is.False, "once it has cleared");
        }

        [Test]
        public void SmokeDepthIsTheLengthOfTheWayInsideIt()
        {
            Assert.That(SmokeCloud.Depth(Vector3.back * 5f, Vector3.forward * 5f, Vector3.zero, 2f), Is.EqualTo(4f).Within(0.001f));
            Assert.That(SmokeCloud.Depth(Vector3.back * 5f, Vector3.zero, Vector3.zero, 2f), Is.EqualTo(2f).Within(0.001f));
            Assert.That(SmokeCloud.Depth(Vector3.back * 5f, Vector3.back * 3f, Vector3.zero, 2f), Is.Zero);
        }

        // ------------------------------------------------------------ Bursts

        [Test]
        public void ABlastWeakensWithDistance()
        {
            Assert.That(BlastRules.DamageAt(0f, 4f, 110f), Is.EqualTo(110f));
            Assert.That(BlastRules.DamageAt(1f, 4f, 110f), Is.EqualTo(110f));
            Assert.That(BlastRules.DamageAt(4f, 4f, 110f), Is.EqualTo(27.5f).Within(0.01f));
            Assert.That(BlastRules.DamageAt(4.1f, 4f, 110f), Is.Zero);
        }

        [Test]
        public void AGrenadeHurtsOnceIsStoppedByWallsAndIsCountedByTheThrowersGame()
        {
            ThrowableDefinition grenade = Kind("PowderGrenade");
            Target open = Box(new Vector3(0f, 0f, 2f), Vector3.one).AddComponent<Target>();
            open.gameObject.AddComponent<SphereCollider>();
            Target sheltered = Box(new Vector3(0f, 0f, -2.5f), Vector3.one).AddComponent<Target>();
            Box(new Vector3(0f, 0f, -1.2f), new Vector3(4f, 4f, 0.2f));

            FlaskBurst.Harm(grenade, null, Vector3.zero, true);
            Assert.That(open.Blows, Is.Empty, "a friend's grenade is theirs to count");
            FlaskBurst.Harm(grenade, null, Vector3.zero, false);
            Assert.That(open.Blows.Count, Is.EqualTo(1), "once, though it has two colliders");
            Assert.That(open.Blows[0].Amount, Is.InRange(27f, 110f));
            Assert.That(open.Blows[0].Direction.z, Is.GreaterThan(0.9f), "thrown back from the blast");
            Assert.That(sheltered.Blows, Is.Empty, "behind a wall");
        }

        [TestCase("Hollow", true)]
        [TestCase("Brigand", false)]
        public void HolyWaterHarmsOnlyTheUndead(string enemy, bool harmed)
        {
            GameObject made = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/{enemy}.prefab"));
            _made.Add(made);
            Physics.SyncTransforms();
            Health health = made.GetComponent<Health>();
            float before = health.Model.Current;
            FlaskBurst.Harm(Kind("HolyWater"), null, made.transform.position + new Vector3(0f, 1f, 0.8f), false);
            Assert.That(before - health.Model.Current, harmed ? Is.GreaterThan(20f) : Is.Zero);
        }

        [TestCase("SmokeBomb", ThrowableKind.Smoke)]
        [TestCase("PowderGrenade", ThrowableKind.Grenade)]
        [TestCase("HolyWater", ThrowableKind.HolyWater)]
        public void EachFlaskIsAnItemToThrowWithAModel(string name, ThrowableKind kind)
        {
            var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(Data + "Items/" + name + ".asset");
            Assert.That(item.throwable.kind, Is.EqualTo(kind));
            Assert.That(item.throwable.Bursts && item.throwable.burstRadius > 0f);
            Assert.That(item.equipSlot, Is.EqualTo(EquipSlot.Throwable));
            Assert.That(item.description, Is.Not.Empty);
            Assert.That(item.worldModel, Is.EqualTo(ItemModel.Prefix + name));
            Assert.That(SoundChoice.Item(item), Is.EqualTo(kind == ThrowableKind.Grenade ? Sound.ItemMetal : Sound.ItemBottle));
        }
    }
}

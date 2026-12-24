using System.Linq;
using Deepfall.Combat;
using Deepfall.Persistence;
using Deepfall.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Weapon mastery (0.17.9).</summary>
    public sealed class MasteryTests
    {
        [TearDown]
        public void Forget() => Mastered.Use(new SaveData(), 0);

        [Test]
        public void OldSavesStartAtTheFirstRank()
        {
            var save = JsonUtility.FromJson<SaveData>("{\"copper\":5}");
            save.mastery = null;
            save.masteryPlain = null;
            Mastered.Use(save, 1);
            for (int i = 0; i < MasteryRules.Kinds; i++)
            {
                Assert.AreEqual(1, Mastered.Rank((MasteryKind)i));
            }

            Assert.AreEqual(MasteryRules.Kinds, save.mastery.Length);
        }

        [Test]
        public void FightingTeachesTheWeaponUsedAndIsKept()
        {
            var save = new SaveData();
            Mastered.Use(save, 1);
            int told = 0;
            void Heard(MasteryKind kind, int rank) => told = rank;
            Mastered.Ranked += Heard;
            Mastered.Learn(WeaponVisual.Dagger, 3000f, false);
            Mastered.Ranked -= Heard;
            Assert.AreEqual(2, told);
            var read = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(save));
            Assert.AreEqual(300f, read.mastery[(int)MasteryKind.Dagger], 0.01f);
            Assert.AreEqual(0f, read.mastery[(int)MasteryKind.Cutlass]);
        }

        [Test]
        public void HarderFoesTeachMoreAndTheHubNothing()
        {
            Assert.Greater(MasteryRules.Earned(100f, 6, false), MasteryRules.Earned(100f, 1, false));
            Assert.Greater(MasteryRules.Earned(100f, 1, true), MasteryRules.Earned(100f, 1, false));
            Assert.AreEqual(0f, MasteryRules.Earned(100f, 0, false));
            Assert.IsNull(MasteryRules.Of(WeaponVisual.Fists));
        }

        [Test]
        public void EachPerkComesAtItsRankAndOnlyToItsWeapon()
        {
            var save = new SaveData();
            Mastered.Use(save, 1);
            Assert.AreEqual(1f, Mastered.StaminaFactor(WeaponVisual.Dagger));
            for (int i = 0; i < MasteryRules.Kinds; i++)
            {
                save.mastery[i] = MasteryRules.For(4);
            }

            Assert.Less(Mastered.StaminaFactor(WeaponVisual.Dagger), 1f);
            Assert.Greater(Mastered.BleedBonus(WeaponVisual.Dagger), 0f);
            Assert.Greater(Mastered.BlockRefund(WeaponVisual.Cutlass), 0f);
            Assert.AreEqual(0f, Mastered.BlockRefund(WeaponVisual.Club));
            Assert.Greater(Mastered.StaggerFactor(WeaponVisual.Hammer), 1f);
            Assert.Greater(Mastered.LoadFactor(WeaponVisual.Pistol), 1f);
            Assert.Less(Mastered.KickFactor(WeaponVisual.Musket), 1f);
            Assert.AreEqual(1f, Mastered.StaminaFactor(WeaponVisual.Fists));
            save.mastery[(int)MasteryKind.Cutlass] = MasteryRules.For(3);
            Assert.AreEqual(0f, Mastered.BlockRefund(WeaponVisual.Cutlass), "Not before its rank.");
        }

        [Test]
        public void TheFinishIsForMastersAndCanBeTurnedOff()
        {
            var save = new SaveData();
            Mastered.Use(save, 1);
            Assert.AreEqual(2, Mastered.Look(WeaponVisual.Cutlass, 2));
            save.mastery[(int)MasteryKind.Cutlass] = MasteryRules.For(5);
            Assert.AreEqual(Mastered.Finish, Mastered.Look(WeaponVisual.Cutlass, 2));
            Mastered.Show(MasteryKind.Cutlass, false);
            Assert.AreEqual(2, Mastered.Look(WeaponVisual.Cutlass, 2));
        }

        [Test]
        public void EveryWeaponInHandHasTheFinish()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab");
            foreach (string name in new[] { "Cutlass", "Dagger", "Club", "WarHammer", "Pistol", "Musket", "Blunderbuss" })
            {
                PaintedModel prefab = player.GetComponentInChildren<WeaponViewmodel>(true).GetComponentsInChildren<PaintedModel>(true).First(m => m.name == name);
                GameObject made = Object.Instantiate(prefab.gameObject);
                made.GetComponent<PaintedModel>().ShowGrade(Mastered.Finish);
                Assert.AreEqual("Painted_4", made.GetComponentInChildren<Renderer>(true).sharedMaterial.name, name);
                Object.DestroyImmediate(made);
            }
        }
    }
}

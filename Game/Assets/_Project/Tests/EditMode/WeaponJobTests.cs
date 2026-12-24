using System.Linq;
using Deepfall.Combat;
using Deepfall.EditorTools;
using Deepfall.Enemies;
using Deepfall.Items;
using NUnit.Framework;
using UnityEditor;

namespace Deepfall.Tests
{
    /// <summary>Every weapon leads at its own job (0.16.2), and named ones stay a step above plain ones.</summary>
    public sealed class WeaponJobTests
    {
        private static readonly string[] Plain = { "Dagger", "Cutlass", "Club", "WarHammer" };

        private static WeaponDefinition Weapon(string name) => AssetDatabase.LoadAssetAtPath<WeaponDefinition>($"Assets/_Project/Data/Weapons/{name}.asset");

        private static EnemyDefinition Enemy(string name) => AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"Assets/_Project/Data/Enemies/{name}.asset");

        private static float A(AttackDefinition a, float amount) => amount / (a.windup + a.active + a.recovery);

        private static string Best(System.Func<WeaponDefinition, float> at) => Plain.OrderByDescending(n => at(Weapon(n))).First();

        [Test]
        public void EachLeadsAtItsOwnJob()
        {
            Assert.That(Best(w => WeaponRules.DamageAgainst(w, w.heavy.damage, true, true, false, true) / w.heavy.staminaCost), Is.EqualTo("Dagger"), "from behind");
            Assert.That(Best(w => -w.blockStaminaPerDamage), Is.EqualTo("Cutlass"), "blocking for the least stamina");
            Assert.That(Best(w => w.perfectBlockWindow), Is.EqualTo("Cutlass"), "perfect blocks");
            Assert.That(Best(w => A(w.light, w.light.impact)), Is.EqualTo("Club"), "staggering with quick blows");
            EnemyDefinition warden = Enemy("GraveWarden");
            foreach (bool heavy in new[] { false, true })
            {
                Assert.That(Best(w => -BalanceReport.SecondsToKill(w, heavy, warden, warden.maxHealth)), Is.EqualTo("WarHammer"), "armour");
            }
        }

        [Test]
        public void TheDaggerIsNoLongerBestFaceToFace()
        {
            WeaponDefinition dagger = Weapon("Dagger"), cutlass = Weapon("Cutlass");
            Assert.That(A(dagger.light, dagger.light.damage), Is.LessThan(A(cutlass.light, cutlass.light.damage)));
            foreach (string armoured in new[] { "GraveWarden", "BarrowKnight", "CarrionAbbot" })
            {
                EnemyDefinition enemy = Enemy(armoured);
                Assert.That(BalanceReport.SecondsToKill(dagger, false, enemy, enemy.maxHealth), Is.GreaterThan(BalanceReport.SecondsToKill(cutlass, false, enemy, enemy.maxHealth)), armoured);
            }
        }

        [Test]
        public void ABackstabFindsTheGapsInArmour()
        {
            WeaponDefinition dagger = Weapon("Dagger");
            Assert.That(WeaponRules.DamageAgainst(dagger, 30f, true, true, false, true), Is.EqualTo(75f).Within(0.01f));
            Assert.That(WeaponRules.DamageAgainst(dagger, 30f, true, false, false, true), Is.EqualTo(22.5f).Within(0.01f));
            Assert.That(WeaponRules.DamageAgainst(dagger, 30f, true, false, false, false), Is.EqualTo(30f));
        }

        [Test]
        public void TheClubSendsAHollowReelingInTwoButNeverAnEliteInOne()
        {
            float hollow = Enemy("Hollow").maxPoise;
            WeaponDefinition club = Weapon("Club"), weighted = Weapon("WeightedClub");
            Assert.That(club.light.impact * 2f, Is.GreaterThanOrEqualTo(hollow));
            Assert.That(club.heavy.impact, Is.GreaterThanOrEqualTo(hollow));
            foreach (string elite in new[] { "GraveWarden", "BarrowKnight", "CarrionAbbot" })
            {
                Assert.That(weighted.heavy.impact * weighted.impactMultiplier, Is.LessThan(Enemy(elite).maxPoise), elite);
            }
        }

        [Test]
        public void TheHammerBeatsDownAShieldInHalfTheBlows()
        {
            int Blows(bool heavy, bool breaker)
            {
                var rules = new ShieldRules();
                int blows = 1;
                while (!rules.Wear(heavy, breaker))
                {
                    blows++;
                }

                return blows;
            }

            Assert.That(Blows(true, false), Is.EqualTo(3));
            Assert.That(Blows(true, true), Is.EqualTo(2));
            Assert.That(Blows(false, false), Is.EqualTo(10));
            Assert.That(Blows(false, true), Is.EqualTo(5));
        }

        [Test]
        public void NamedWeaponsAreNoWorseThanPlainOnes()
        {
            foreach ((string plain, string[] named) in new[]
                     {
                         ("Dagger", new[] { "SerratedDagger", "Widow'sDagger" }), ("Club", new[] { "WeightedClub" }),
                         ("Cutlass", new[] { "BalancedCutlass", "WardedCutlass", "Reaver'sCutlass", "Ashfall", "Requiem" }),
                         ("WarHammer", new[] { "HallowedWarHammer", "SiegebreakerWarHammer" }),
                     })
            {
                WeaponDefinition p = Weapon(plain);
                foreach (string name in named)
                {
                    WeaponDefinition n = Weapon(name);
                    Assert.That(n.light.damage, Is.GreaterThanOrEqualTo(p.light.damage), name);
                    Assert.That(n.heavy.damage, Is.GreaterThanOrEqualTo(p.heavy.damage), name);
                    Assert.That(n.light.impact * n.impactMultiplier, Is.GreaterThanOrEqualTo(p.light.impact), name);
                    Assert.That(n.blockStaminaPerDamage, Is.LessThanOrEqualTo(p.blockStaminaPerDamage), name);
                    Assert.That(n.perfectBlockWindow, Is.GreaterThanOrEqualTo(p.perfectBlockWindow), name);
                    Assert.That(n.againstArmour, Is.EqualTo(p.againstArmour), name);
                }
            }
        }

        [Test]
        public void EveryWeaponSaysWhatItIsFor()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:WeaponDefinition", new[] { "Assets/_Project/Data/Weapons" }))
            {
                var w = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (w.visual != WeaponVisual.Fists)
                {
                    Assert.That(w.purpose, Is.Not.Empty, w.name);
                }
            }
        }

        [Test]
        public void TheGunThatFiresMostIsWorthMoreThanOtherPistols()
        {
            int Value(string item) => AssetDatabase.LoadAssetAtPath<ItemDefinition>($"Assets/_Project/Data/Items/{item}.asset").value;
            Assert.That(Value("Quick-loadingPistol"), Is.GreaterThan(Value("Double-barrelPistol")));
            Assert.That(Value("Double-barrelPistol"), Is.GreaterThan(Value("FlintlockPistol")));
        }
    }
}

using System.Linq;
using Deepfall.Combat;
using Deepfall.EditorTools;
using Deepfall.Enemies;
using Deepfall.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Sashes, armbands and undersleeves laid over each outfit, and the sums behind the balance report (0.16.1).</summary>
    public sealed class SashTests
    {
        private static SkinnedMeshRenderer Piece(string name) =>
            PlayerFigure.Person.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(s => s.name == name);

        [Test]
        public void EveryOutfitHasASashAndArmbandsOfItsOwn()
        {
            GameObject avatar = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/CoopAvatar.prefab"));
            try
            {
                var figure = avatar.GetComponent<PlayerFigure>();
                figure.Bind(PlayerFigure.Person);
                figure.Marked = true;
                string[] Shown(string kind) => avatar.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s => s.name.StartsWith(kind)).Select(s => s.name).ToArray();
                foreach (int face in new[] { 0, PlayerFigure.People - 1 })
                {
                    figure.Colour(Color.red, face);
                    for (byte look = 0; look <= 6; look++)
                    {
                        figure.Wear(new FigureGear { Chest = look });
                        string cut = Shown("Body").Single().Substring("Body".Length);
                        string of = look == 0 ? $"of {face + 1}" : $"{look}{cut}";
                        Assert.That(Shown("Belt"), Is.EqualTo(new[] { "Belt " + of }));
                        Assert.That(Shown("Band"), Is.EqualTo(new[] { "Band " + of }));
                        Assert.That(Shown("Undersleeves"), Is.EqualTo(look is 1 or 2 ? new[] { "Undersleeves" + cut } : new string[0]), $"linen shows below short sleeves only: {look}");
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(avatar);
            }
        }

        [Test]
        public void ASashIsNoWiderThanWhatItGoesRound()
        {
            foreach (string cut in new[] { "", " F" })
            {
                for (int look = 0; look <= 6; look++)
                {
                    string of = look == 0 ? $"of {(cut == "" ? 2 : 5)}" : look + cut;
                    Bounds sash = Piece("Belt " + of).sharedMesh.bounds;
                    Vector3[] under = Piece((look == 0 ? "Shirt " : "Chest ") + of).sharedMesh.vertices;
                    float wide = under.Where(p => p.y > 1.03f && p.y < 1.17f && Mathf.Abs(p.x) < 0.235f).Max(p => Mathf.Abs(p.x));
                    Assert.That(Mathf.Max(sash.max.x, -sash.min.x), Is.InRange(wide - 0.03f, wide + 0.03f), $"sash {look}{cut}");
                }
            }
        }

        [Test]
        public void LinenRunsFromInsideTheSleeveToInsideTheWraps()
        {
            foreach (string cut in new[] { "", " F" })
            {
                float Begins(string name) => Piece(name + cut).sharedMesh.vertices.Where(p => p.x > 0f).Min(p => p.x);
                float Ends(string name) => Piece(name + cut).sharedMesh.vertices.Max(p => p.x);
                Assert.That(Begins("Undersleeves"), Is.LessThan(Ends("Chest 1") - 0.03f), "begins inside the jerkin's sleeve");
                Assert.That(Ends("Undersleeves"), Is.GreaterThan(Piece($"Wraps of {(cut == "" ? 2 : 5)}").sharedMesh.vertices.Where(p => p.x > 0f).Min(p => p.x) + 0.005f), "and ends beneath the wraps");
                Assert.That(Ends("Undersleeves"), Is.GreaterThan(Piece($"Wraps under 2 of {(cut == "" ? 2 : 5)}").sharedMesh.vertices.Where(p => p.x > 0f).Min(p => p.x) + 0.005f), "or beneath what shows from a glove");
            }
        }

        [Test]
        public void TimeToKillCountsBlowsArmourAndBreath()
        {
            var weapon = ScriptableObject.CreateInstance<WeaponDefinition>();
            var enemy = ScriptableObject.CreateInstance<EnemyDefinition>();
            try
            {
                weapon.light = new AttackDefinition { damage = 25f, staminaCost = 40f, windup = 0.2f, active = 0.1f, recovery = 0.3f };
                Assert.That(BalanceReport.SecondsToKill(weapon, false, enemy, 50f), Is.EqualTo(0.9f).Within(0.001f), "two blows, without the last one's recovery");
                enemy.armour = 0.5f;
                Assert.That(BalanceReport.SecondsToKill(weapon, false, enemy, 50f), Is.EqualTo(0.6f * 3 + 0.3f + 1f + 3.2f).Within(0.001f), "four, stopping once for breath");
                weapon.armourPiercing = true;
                Assert.That(BalanceReport.SecondsToKill(weapon, false, enemy, 50f), Is.EqualTo(0.9f).Within(0.001f));
                Assert.That(BalanceReport.BlowsSurvived(50f, 3, 0f), Is.EqualTo(1));
                Assert.That(BalanceReport.BlowsSurvived(50f, 3, 0.5f), Is.EqualTo(3));
                Assert.That(BalanceReport.BlowsSurvived(120f, 3, 0f), Is.EqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(weapon);
                Object.DestroyImmediate(enemy);
            }
        }
    }
}

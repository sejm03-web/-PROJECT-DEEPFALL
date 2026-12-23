using System.Collections.Generic;
using Deepfall.Core;
using Deepfall.Persistence;
using Deepfall.Progression;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Capes earned through achievements (0.6.8).</summary>
    public sealed class CapeTests
    {
        private static SaveData NewSave()
        {
            var save = new SaveData();
            save.Upgrade();
            return save;
        }

        [Test]
        public void ANewSaveHasEarnedNothing()
        {
            Assert.That(CapeRules.Award(NewSave()), Is.Empty);
        }

        [Test]
        public void EveryCapeCanBeEarnedOnceAndStays()
        {
            SaveData save = NewSave();
            save.bossesDefeated = 1;
            save.wardensDefeated = CapeRules.WardensNeeded;
            save.deepestEndlessFloor = CapeRules.EndlessFloorNeeded;
            save.extractions = CapeRules.EscapesNeeded;
            save.deepCompleted = 1;
            save.valueExtracted = CapeRules.WealthNeeded;
            save.reputation[1] = 100;
            save.friendsRevived = CapeRules.RevivesNeeded;
            save.fullGroupEscapes = 1;
            Assert.That(CapeRules.Award(save).Count, Is.EqualTo(CapeRules.All.Count));
            Assert.That(CapeRules.Award(save), Is.Empty, "each is news only once");

            save.reputation[1] = 0;
            CapeRules.Award(save);
            Assert.That(CapeRules.Earned(save, CapeRules.Find("guildsman")), Is.True, "an earned cape stays");
        }

        [Test]
        public void OneShortOfTheGoalEarnsNothing()
        {
            SaveData save = NewSave();
            save.wardensDefeated = CapeRules.WardensNeeded - 1;
            save.deepestEndlessFloor = CapeRules.EndlessFloorNeeded - 1;
            save.extractions = CapeRules.EscapesNeeded - 1;
            save.valueExtracted = CapeRules.WealthNeeded - 1;
            save.reputation[0] = 99;
            save.friendsRevived = CapeRules.RevivesNeeded - 1;
            Assert.That(CapeRules.Award(save), Is.Empty);
        }

        [Test]
        public void CapesHaveTheirOwnIdsAndNumbers()
        {
            var ids = new HashSet<string>();
            foreach (Cape cape in CapeRules.All)
            {
                Assert.That(ids.Add(cape.Id), Is.True, cape.Id);
                Assert.That(CapeRules.Find(cape.Id), Is.SameAs(cape));
                Assert.That(CapeRules.FromNumber(CapeRules.Number(cape)), Is.SameAs(cape));
            }

            Assert.That(CapeRules.FromNumber(CapeRules.Number(null)), Is.Null);
            Assert.That(CapeRules.FromNumber(200), Is.Null);
            Assert.That(CapeRules.Find(string.Empty), Is.Null);
        }

        [Test]
        public void AnOlderSaveCountsItsWardensApartFromTheAbbot()
        {
            SaveData save = JsonUtility.FromJson<SaveData>("{\"version\":4,\"elitesDefeated\":7,\"bossesDefeated\":2}");
            save.Upgrade();
            Assert.That(save.wardensDefeated, Is.EqualTo(5));
            save.Upgrade();
            Assert.That(save.wardensDefeated, Is.EqualTo(5), "counted once");
        }

        [Test]
        public void CapesAreSaved()
        {
            SaveData save = NewSave();
            save.capes.Add("abbot");
            save.capeWorn = "abbot";
            SaveData read = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(save));
            Assert.That(CapeRules.Earned(read, CapeRules.Find(read.capeWorn)), Is.True);
        }

        [Test]
        public void WhoYouPlayIsSaved()
        {
            SaveData save = NewSave();
            Assert.That(save.character, Is.Zero);
            save.character = 5;
            Assert.That(JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(save)).character, Is.EqualTo(5));
        }

        [Test]
        public void WhoYouPlayIsYourChoiceOrElseGoesWithYourSeat()
        {
            Assert.That(CharacterRules.All.Count, Is.EqualTo(Deepfall.Player.PlayerFigure.People));
            for (int seat = -1; seat < 7; seat++)
            {
                Assert.That(CharacterRules.Face(4, seat), Is.EqualTo(3));
                Assert.That(CharacterRules.Face(0, seat), Is.InRange(0, 4));
                Assert.That(CharacterRules.Face(99, seat), Is.InRange(0, 4), "a choice that no longer exists");
            }

            Assert.That(CharacterRules.Face(0, 0), Is.Zero);
            Assert.That(CharacterRules.Face(0, 2), Is.EqualTo(2));
        }

        [Test]
        public void GearSlowsTrainedStaminaRecoveryInsteadOfReplacingIt()
        {
            var body = new GameObject("Stamina");
            try
            {
                var stamina = body.AddComponent<Stamina>();
                stamina.SetTrainedRegen(30f);
                stamina.SetRegenMultiplier(0.9f);
                Assert.That(stamina.Model.RegenPerSecond, Is.EqualTo(27f).Within(0.001f));
                stamina.SetRegenMultiplier(1f);
                Assert.That(stamina.Model.RegenPerSecond, Is.EqualTo(30f).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(body);
            }
        }
    }
}

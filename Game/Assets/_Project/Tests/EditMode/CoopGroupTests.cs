using Deepfall.Dungeon;
using Deepfall.Net;
using Deepfall.Persistence;
using NUnit.Framework;

namespace Deepfall.Tests
{
    /// <summary>Group scaling, the party list and save slots (5.5 and 5.6).</summary>
    public sealed class CoopGroupTests
    {
        [Test]
        public void ASoloFloorIsUntouchedByGroupScaling()
        {
            var random = new System.Random(5);
            var check = new System.Random(5);
            Assert.That(DungeonPopulation.GroupEnemyCount(3, 6, 1, random), Is.EqualTo(3));
            Assert.That(random.Next(), Is.EqualTo(check.Next()), "no roll is used alone, so solo floors come out as before");
            Assert.That(DungeonPopulation.GroupHealthMultiplier(1), Is.EqualTo(1f));
            Assert.That(DungeonPopulation.GroupReinforcements(2, 1), Is.EqualTo(2));
        }

        [Test]
        public void BiggerGroupsMeetMoreAndTougherEnemies()
        {
            int two = 0;
            int four = 0;
            for (int seed = 0; seed < 200; seed++)
            {
                two += DungeonPopulation.GroupEnemyCount(3, 20, 2, new System.Random(seed));
                four += DungeonPopulation.GroupEnemyCount(3, 20, 4, new System.Random(seed));
            }

            Assert.That(two / 200f, Is.EqualTo(3f * 1.35f).Within(0.15f));
            Assert.That(four / 200f, Is.EqualTo(3f * 2.05f).Within(0.15f));
            Assert.That(DungeonPopulation.GroupHealthMultiplier(4), Is.EqualTo(1.45f).Within(0.0001f));
            Assert.That(DungeonPopulation.GroupReinforcements(2, 3), Is.EqualTo(4));
        }

        [Test]
        public void GroupScalingNeverOverfillsARoom()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                Assert.That(DungeonPopulation.GroupEnemyCount(4, 5, 4, new System.Random(seed)), Is.LessThanOrEqualTo(5));
            }

            Assert.That(DungeonPopulation.GroupEnemyCount(0, 5, 4, new System.Random(1)), Is.EqualTo(0), "empty rooms stay empty");
        }

        [Test]
        public void ThePartyListSaysWhereEachPlayerIs()
        {
            Assert.That(CoopPartyList.StatusOf(true, 123, CoopAvatar.StateStanding), Is.Null, "standing here: their health");
            Assert.That(CoopPartyList.StatusOf(true, 123, CoopAvatar.StateDown), Is.EqualTo("DOWN"));
            Assert.That(CoopPartyList.StatusOf(true, 123, CoopAvatar.StateDead), Is.EqualTo("dead"));
            Assert.That(CoopPartyList.StatusOf(false, CoopPlace.Hub, CoopAvatar.StateStanding), Is.EqualTo("in the hub"));
            Assert.That(CoopPartyList.StatusOf(false, 123, CoopAvatar.StateStanding), Is.EqualTo("below"));
        }

        [Test]
        public void ACopyCanKeepASaveOfItsOwn()
        {
            Assert.That(SaveSystem.SlotFileName(new[] { "DEEPFALL.exe" }), Is.EqualTo(SaveSystem.FileName));
            Assert.That(SaveSystem.SlotFileName(new[] { "DEEPFALL.exe", "-deepfallSave", "second" }), Is.EqualTo("deepfall_save_second.json"));
            Assert.That(SaveSystem.SlotFileName(new[] { "DEEPFALL.exe", "-deepfallSave", "a/b" }), Is.EqualTo("deepfall_save_ab.json"));
            Assert.That(SaveSystem.SlotFileName(new[] { "DEEPFALL.exe", "-deepfallSave" }), Is.EqualTo(SaveSystem.FileName));

            // Automated co-op tests never touch the player's own save or run log.
            Assert.That(SaveSystem.SlotFileName(new[] { "DEEPFALL.exe", "-deepfallCoopHostOnline", "-deepfallCoopSetOut" }), Is.EqualTo("deepfall_save_testhost.json"));
            Assert.That(SaveSystem.SlotFileName(new[] { "DEEPFALL.exe", "-deepfallCoopJoinCode", "ABC123" }), Is.EqualTo("deepfall_save_testjoin.json"));
            Assert.That(Deepfall.Persistence.RunLog.FileNameFor("deepfall_save_testhost.json"), Is.Not.EqualTo(Deepfall.Persistence.RunLog.FileName));
            Assert.That(Deepfall.Persistence.RunLog.FileNameFor(SaveSystem.FileName), Is.EqualTo(Deepfall.Persistence.RunLog.FileName));
        }
    }
}

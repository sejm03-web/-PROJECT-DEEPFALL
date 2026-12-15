using Deepfall.Dungeon;
using Deepfall.Progression;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>The Storage upgrade and the extra kinds of container (0.4.5).</summary>
    public sealed class StashAndContainerTests
    {
        [Test]
        public void StorageAddsStashRowsPerRank()
        {
            var settings = ScriptableObject.CreateInstance<UpgradeSettings>();
            try
            {
                var ranks = new int[UpgradeSettings.TrackCount];
                Assert.That(UpgradeRules.StashRows(settings, ranks, 8), Is.EqualTo(8));
                ranks[(int)UpgradeTrack.Storage] = 3;
                Assert.That(UpgradeRules.StashRows(settings, ranks, 8), Is.EqualTo(14));
                Assert.That(UpgradeRules.StashRows(settings, new int[5], 8), Is.EqualTo(8), "an old save without the track");
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void CrateSpotsAreMostlyBarrels()
        {
            Assert.That(DungeonPopulation.PickSmallContainer(0.1, 3), Is.EqualTo(0), "sack");
            Assert.That(DungeonPopulation.PickSmallContainer(0.3, 3), Is.EqualTo(1), "oil barrel");
            Assert.That(DungeonPopulation.PickSmallContainer(0.45, 3), Is.EqualTo(2), "strongbox");
            Assert.That(DungeonPopulation.PickSmallContainer(0.6, 3), Is.EqualTo(-1), "barrel");
            Assert.That(DungeonPopulation.PickSmallContainer(0.1, 0), Is.EqualTo(-1), "none built: barrel");
        }
    }
}

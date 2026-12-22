using Deepfall.Items;
using Deepfall.Net;
using Deepfall.Progression;
using NUnit.Framework;

namespace Deepfall.Tests
{
    /// <summary>Fixes from the latest co-op playtest (0.6.6).</summary>
    public sealed class CoopTogetherTests
    {
        private ItemTestData _data;

        [SetUp]
        public void SetUp() => _data = new ItemTestData();

        [TearDown]
        public void TearDown() => _data.Destroy();

        [Test]
        public void EveryPlayerGetsTheirOwnSeat()
        {
            Assert.That(SessionRules.FreeSeat(new int[0]), Is.EqualTo(0));
            Assert.That(SessionRules.FreeSeat(new[] { 0, 1, 2 }), Is.EqualTo(3));
            Assert.That(SessionRules.FreeSeat(new[] { 0, 2, 3 }), Is.EqualTo(1), "a seat left empty is given to the next to join");
            Assert.That(SessionRules.FreeSeat(new[] { 255 }), Is.EqualTo(0), "someone without a seat yet takes none");
        }

        [Test]
        public void TheWholeGroupMustBeThereToLeave()
        {
            Assert.That(SessionRules.AllGathered(2, 3), Is.False);
            Assert.That(SessionRules.AllGathered(3, 3), Is.True);
            Assert.That(SessionRules.AllGathered(0, 0), Is.False);
        }

        [Test]
        public void StashingEverythingKeepsSupplies()
        {
            ItemDefinition bandage = _data.Make("Bandage", maxStack: 5);
            bandage.healAmount = 20f;
            ItemDefinition powder = _data.Make("Powder", maxStack: 20);
            powder.isAmmunition = true;
            ItemDefinition scrap = _data.Make("Scrap", maxStack: 10);

            Assert.That(PlayerInventory.IsSupply(bandage), Is.True);
            Assert.That(PlayerInventory.IsSupply(powder), Is.True);
            Assert.That(PlayerInventory.IsSupply(scrap), Is.False);
        }

        [Test]
        public void ATradersStandingSaysWhatComesNext()
        {
            Assert.That(ReputationRules.Standing(new[] { 12, 0, 0 }, Trader.Merchant), Is.EqualTo("Reputation level 1. 13 more to level 2: 10% better prices"));
            Assert.That(ReputationRules.Standing(new[] { 200, 0, 0 }, Trader.Merchant), Is.EqualTo("Reputation level 5, the highest"));
        }
    }
}

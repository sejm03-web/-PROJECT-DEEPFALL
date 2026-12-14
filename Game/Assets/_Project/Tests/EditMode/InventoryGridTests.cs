using Deepfall.Items;
using NUnit.Framework;

namespace Deepfall.Tests
{
    public sealed class InventoryGridTests
    {
        private ItemTestData _data;
        private ItemDefinition _ring;
        private ItemDefinition _club;
        private ItemDefinition _coins;

        [SetUp]
        public void SetUp()
        {
            _data = new ItemTestData();
            _ring = _data.Make("Ring", value: 40);
            _club = _data.Make("Club", 1, 3, value: 15);
            _coins = _data.Make("Coins", maxStack: 20, value: 1);
        }

        [TearDown]
        public void TearDown() => _data.Destroy();

        [Test]
        public void ItemsTakeUpTheirWholeSize()
        {
            var grid = new InventoryGrid(4, 4);
            GridItem club = grid.Place(new ItemStack(_club), 1, 0, false);

            Assert.That(grid.GetItemAt(1, 0), Is.SameAs(club));
            Assert.That(grid.GetItemAt(1, 2), Is.SameAs(club));
            Assert.That(grid.GetItemAt(1, 3), Is.Null);
            Assert.That(grid.GetItemAt(2, 0), Is.Null);
        }

        [Test]
        public void ItemsCannotOverlap()
        {
            var grid = new InventoryGrid(4, 4);
            grid.Place(new ItemStack(_club), 1, 0, false);

            Assert.That(grid.Place(new ItemStack(_ring), 1, 2, false), Is.Null);
            Assert.That(grid.Place(new ItemStack(_ring), 2, 2, false), Is.Not.Null);
        }

        [Test]
        public void ItemsCannotHangOffTheEdge()
        {
            var grid = new InventoryGrid(4, 4);

            Assert.That(grid.CanPlace(_club, 0, 2, false), Is.False);
            Assert.That(grid.CanPlace(_club, -1, 0, false), Is.False);
        }

        [Test]
        public void RotatingSwapsWidthAndHeight()
        {
            var grid = new InventoryGrid(4, 2);

            Assert.That(grid.CanPlace(_club, 0, 0, false), Is.False, "3 tall doesn't fit in 2 rows");
            GridItem club = grid.Place(new ItemStack(_club), 0, 0, true);
            Assert.That(club, Is.Not.Null);
            Assert.That(club.Width, Is.EqualTo(3));
            Assert.That(club.Height, Is.EqualTo(1));
            Assert.That(grid.GetItemAt(2, 0), Is.SameAs(club));
        }

        [Test]
        public void MovingAnItemCanOverlapWhereItWas()
        {
            var grid = new InventoryGrid(4, 4);
            GridItem club = grid.Place(new ItemStack(_club), 0, 0, false);

            Assert.That(grid.Move(club, 0, 1, false), Is.True);
            Assert.That(grid.GetItemAt(0, 0), Is.Null);
            Assert.That(grid.GetItemAt(0, 3), Is.SameAs(club));
        }

        [Test]
        public void AddingFindsTheFirstFreeSpaceAndTurnsItemsIfNeeded()
        {
            var grid = new InventoryGrid(3, 2);
            grid.Place(new ItemStack(_ring), 0, 0, false);

            Assert.That(grid.TryAdd(new ItemStack(_club)), Is.True, "only fits sideways, in the bottom row");
            GridItem club = grid.GetItemAt(0, 1);
            Assert.That(club, Is.Not.Null);
            Assert.That(club.Rotated, Is.True);
        }

        [Test]
        public void AddingTopsUpMatchingStacksFirst()
        {
            var grid = new InventoryGrid(2, 1);
            grid.Place(new ItemStack(_coins, 15), 0, 0, false);

            var more = new ItemStack(_coins, 12);
            Assert.That(grid.TryAdd(more), Is.True);

            Assert.That(more.Count, Is.EqualTo(0));
            Assert.That(grid.GetItemAt(0, 0).Stack.Count, Is.EqualTo(20));
            Assert.That(grid.GetItemAt(1, 0).Stack.Count, Is.EqualTo(7));
            Assert.That(grid.CountOf(_coins), Is.EqualTo(27));
        }

        [Test]
        public void AddingToAFullGridLeavesTheRest()
        {
            var grid = new InventoryGrid(1, 1);
            grid.Place(new ItemStack(_coins, 18), 0, 0, false);

            var more = new ItemStack(_coins, 5);
            Assert.That(grid.TryAdd(more), Is.False);
            Assert.That(more.Count, Is.EqualTo(3));
            Assert.That(grid.TryAdd(new ItemStack(_ring)), Is.False);
        }

        [Test]
        public void AddingSeveralPacksTheBiggestFirst()
        {
            // In rolled order the ring would take the corner the club needs.
            var grid = new InventoryGrid(2, 3);
            grid.Place(new ItemStack(_ring), 1, 0, false);

            bool all = grid.TryAddAll(new[] { new ItemStack(_ring), new ItemStack(_club) });

            Assert.That(all, Is.True);
            Assert.That(grid.GetItemAt(0, 0).Stack.Definition, Is.SameAs(_club));
        }

        [Test]
        public void UsedUpStacksAreRemoved()
        {
            var grid = new InventoryGrid(2, 2);
            GridItem coins = grid.Place(new ItemStack(_coins, 1), 0, 0, false);

            coins.Stack.Count--;
            grid.NotifyChanged();

            Assert.That(grid.Items, Is.Empty);
        }

        [Test]
        public void TotalValueCountsEveryItem()
        {
            var grid = new InventoryGrid(4, 4);
            grid.TryAdd(new ItemStack(_ring));
            grid.TryAdd(new ItemStack(_coins, 10));
            grid.TryAdd(new ItemStack(_club));

            Assert.That(grid.TotalValue, Is.EqualTo(40 + 10 + 15));
        }

        [Test]
        public void ChangesAreAnnounced()
        {
            var grid = new InventoryGrid(4, 4);
            int changes = 0;
            grid.Changed += () => changes++;

            GridItem ring = grid.Place(new ItemStack(_ring), 0, 0, false);
            grid.Move(ring, 1, 1, false);
            grid.Remove(ring);

            Assert.That(changes, Is.EqualTo(3));
        }

        [Test]
        public void DifferentItemsDoNotStack()
        {
            var a = new ItemStack(_coins, 5);
            var b = new ItemStack(_ring);

            Assert.That(a.CanStackWith(b), Is.False);
            Assert.That(new ItemStack(_ring).CanStackWith(new ItemStack(_ring)), Is.False, "rings don't stack");
        }
    }
}

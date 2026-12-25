using Deepfall.Audio;
using Deepfall.Items;
using Deepfall.Net;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Fixes from the first co-op playtest (0.5.7).</summary>
    public sealed class CoopFeedbackTests
    {
        private ItemTestData _data;

        [SetUp]
        public void SetUp() => _data = new ItemTestData();

        [TearDown]
        public void TearDown() => _data.Destroy();

        [Test]
        public void StoringJoinsAPartFilledPileFirst()
        {
            ItemDefinition firebomb = _data.Make("Firebomb", maxStack: 3);
            var stash = new InventoryGrid(4, 4);
            stash.Place(new ItemStack(firebomb, 1), 0, 0, false);

            var another = new ItemStack(firebomb, 1);
            Assert.That(stash.TopUp(another), Is.EqualTo(1));
            Assert.That(another.Count, Is.EqualTo(0));
            Assert.That(stash.Items.Count, Is.EqualTo(1), "one pile of two, not two piles of one");
            Assert.That(stash.Items[0].Stack.Count, Is.EqualTo(2));

            var three = new ItemStack(firebomb, 3);
            Assert.That(stash.TopUp(three), Is.EqualTo(1), "only what fits on the pile moves");
            Assert.That(three.Count, Is.EqualTo(2));
            Assert.That(stash.Items.Count, Is.EqualTo(1), "topping up never takes new space");
        }

        [Test]
        public void CommonItemsGlowADimWhite()
        {
            Assert.That(WorldItem.GlowColour(ItemRarity.Common), Is.EqualTo(Color.white));
            Assert.That(WorldItem.GlowStrength(ItemRarity.Common), Is.GreaterThan(0f));
            Assert.That(WorldItem.GlowStrength(ItemRarity.Common), Is.LessThan(WorldItem.GlowStrength(ItemRarity.Uncommon)));
            Assert.That(WorldItem.GlowColour(ItemRarity.Rare), Is.EqualTo(Rarity.Colour(ItemRarity.Rare)));
        }

        [Test]
        public void EveryMessageIsListedOrItNeverArrives()
        {
            foreach (System.Reflection.FieldInfo field in typeof(CoopMessage).GetFields())
            {
                if (field.IsLiteral)
                {
                    CollectionAssert.Contains(CoopMessage.All, field.GetRawConstantValue(), field.Name);
                }
            }
        }

        [Test]
        public void TeammatesHearGunshotsFurtherThanSwings()
        {
            Assert.That(CoopSounds.RangeOf(Sound.Gunshot), Is.GreaterThan(CoopSounds.RangeOf(Sound.Swing)));

            byte[] noise = CoopSounds.WriteNoise(new Vector3(4f, 5f, 6f), 55f, 42);
            using (System.IO.BinaryReader told = CoopCodec.Read(noise))
            {
                Assert.AreEqual(new Vector3(4f, 5f, 6f), told.ReadVector());
                Assert.AreEqual(55f, told.ReadSingle());
                Assert.AreEqual(42, told.ReadInt32());
                Assert.IsFalse(told.ReadBoolean(), "a shot, not a step");
            }

            byte[] sound = CoopSounds.Write(Sound.SwingHeavy, new Vector3(1f, 2f, 3f), 0.6f, 42);
            using var reader = CoopCodec.Read(sound);
            Assert.That((Sound)reader.ReadUInt16(), Is.EqualTo(Sound.SwingHeavy));
            Assert.That(reader.ReadVector(), Is.EqualTo(new Vector3(1f, 2f, 3f)));
            Assert.That(reader.ReadSingle(), Is.EqualTo(0.6f));
            Assert.That(reader.ReadInt32(), Is.EqualTo(42));
        }

        [Test]
        public void APingCarriesWhoMadeItWhereAndWhat()
        {
            byte[] ping = CoopPings.Write(3, new Vector3(4f, 0f, -2f), "Flintlock Pistol", 7);
            using var reader = CoopCodec.Read(ping);
            Assert.That(reader.ReadUInt64(), Is.EqualTo(3UL));
            Assert.That(reader.ReadVector(), Is.EqualTo(new Vector3(4f, 0f, -2f)));
            Assert.That(reader.ReadString(), Is.EqualTo("Flintlock Pistol"));
            Assert.That(reader.ReadInt32(), Is.EqualTo(7));
        }

        [Test]
        public void EveryNewMessageIsListened()
        {
            Assert.That(CoopMessage.All, Does.Contain(CoopMessage.Hurt));
            Assert.That(CoopMessage.All, Does.Contain(CoopMessage.Sound));
            Assert.That(CoopMessage.All, Does.Contain(CoopMessage.Ping));
        }
    }
}

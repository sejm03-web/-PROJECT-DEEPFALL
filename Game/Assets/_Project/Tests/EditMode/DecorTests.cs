using System;
using System.Linq;
using Deepfall.Net;
using Deepfall.Persistence;
using Deepfall.Progression;
using Deepfall.Items;
using NUnit.Framework;
using UnityEditor;

namespace Deepfall.Tests
{
    /// <summary>Decorating the hub (0.11.9).</summary>
    public sealed class DecorTests
    {
        private static SaveData NewSave()
        {
            var save = new SaveData();
            save.Upgrade();
            return save;
        }

        [Test]
        public void EveryPlaceHasStylesAndEveryPriceIsReal()
        {
            var catalogue = AssetDatabase.LoadAssetAtPath<ItemCatalogue>("Assets/_Project/Data/ItemCatalogue.asset");
            Assert.That(DecorRules.Places.Distinct().Count(), Is.EqualTo(DecorRules.Places.Count));
            Assert.That(DecorRules.Places.All(place => DecorRules.Of(place.Kind).Length >= 3));
            Assert.That(DecorRules.Styles.Select(style => style.Id).Distinct().Count(), Is.EqualTo(DecorRules.Styles.Count));
            foreach (DecorStyle style in DecorRules.Styles)
            {
                Assert.That(style.Cost.Copper, Is.GreaterThan(0), style.Id);
                foreach ((string item, int count) in style.Cost.Materials)
                {
                    Assert.That(catalogue.Find(item), Is.Not.Null, item);
                    Assert.That(item, Is.Not.EqualTo("AncientRelic"), "looks never cost relics");
                    Assert.That(count, Is.GreaterThan(0));
                }
            }
        }

        [Test]
        public void OnlyOwnedStylesOfTheRightKindCanBeUsed()
        {
            SaveData save = NewSave();
            int rug = DecorRules.PlaceOf(Area.Library, DecorKind.Rug), other = DecorRules.PlaceOf(Area.Merchant, DecorKind.Rug), door = DecorRules.PlaceOf(Area.Library, DecorKind.Doorway);
            Assert.That(DecorRules.Choose(save, rug, 2), Is.False);
            save.decorOwned.Add(DecorRules.Of(DecorKind.Rug)[1].Id);
            Assert.That(DecorRules.Choose(save, rug, 2), Is.True);
            Assert.That(DecorRules.Choose(save, other, 2), Is.True, "bought once, used anywhere");
            Assert.That(DecorRules.Choose(save, door, 2), Is.False);
            Assert.That(DecorRules.Choose(save, rug, 9), Is.False);
            Assert.That(DecorRules.Choose(save, rug, 0), Is.True);
            Assert.That(save.decor[other], Is.EqualTo(2));
        }

        [Test]
        public void APriceIsAskedOnce()
        {
            SaveData save = NewSave();
            DecorStyle style = DecorRules.Find("crimson");
            Assert.That(DecorRules.Blocker(save, style, 1000000, _ => 0, id => id), Does.Contain("Cloth"));
            Assert.That(DecorRules.Blocker(save, style, 0, _ => 99, id => id), Is.Not.Null);
            Assert.That(DecorRules.Blocker(save, style, 1000000, _ => 99, id => id), Is.Null);
            save.decorOwned.Add(style.Id);
            Assert.That(DecorRules.Blocker(save, style, 1000000, _ => 99, id => id), Is.Not.Null);
        }

        [Test]
        public void VisitorsSeeTheHostsDecorationsAndNonsenseIsMended()
        {
            SaveData save = NewSave();
            save.decor[3] = 2;
            save.decor[DecorRules.Places.Count - 1] = 3;
            HideoutState heard = HideoutState.Unpack(HideoutState.Of(save).Pack());
            Assert.That(heard.Decor, Is.EqualTo(save.decor));
            Assert.That(DecorRules.Mend(null), Has.Length.EqualTo(DecorRules.Places.Count));
            Assert.That(DecorRules.Mend(new[] { -1, 99, 1 }).Take(3), Is.EqualTo(new[] { 0, 0, 1 }));
        }
    }
}

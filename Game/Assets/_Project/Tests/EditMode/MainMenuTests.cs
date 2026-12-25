using System.Linq;
using Deepfall.Dungeon;
using Deepfall.Persistence;
using Deepfall.Progression;
using Deepfall.UI;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>The main menu, the save slots and the loading screen (0.19.8).</summary>
    public sealed class MainMenuTests
    {
        [Test]
        public void ContinueSaysWhoseSaveItIs()
        {
            Assert.That(MainMenu.Under(new SlotSummary { Empty = true }, 2), Is.EqualTo("Slot 2"));
            Assert.That(MainMenu.Under(new SlotSummary { Unreadable = true }, 1), Does.Contain("can't be read"));
            string line = MainMenu.Under(new SlotSummary { Character = 3, Copper = 28400 }, 1);
            Assert.That(line, Does.StartWith(CharacterRules.All[2].Name + "  ·  Slot 1  ·  "));
            // A save from before there was a choice is played by the first of them.
            Assert.That(MainMenu.Under(new SlotSummary { Copper = 5 }, 1), Does.StartWith(CharacterRules.All[0].Name));
        }

        [Test]
        public void EveryPlaceAndFaceHasItsPicture()
        {
            foreach (DungeonPlace place in System.Enum.GetValues(typeof(DungeonPlace)))
            {
                Assert.That(LoadingArt.Get(LoadingArt.Place(place)), Is.Not.Null, place.ToString());
            }

            Assert.That(LoadingArt.Get(LoadingArt.Hub), Is.Not.Null);
            for (int who = 1; who <= CharacterRules.All.Count; who++)
            {
                Assert.That(LoadingArt.Get(LoadingArt.Face(who)), Is.Not.Null, CharacterRules.All[who - 1].Name);
            }

            Assert.That(Resources.Load<Texture2D>("UI/Title"), Is.Not.Null);
        }

        [Test]
        public void TipsAreShortAndNameNoKeys()
        {
            Assert.That(LoadingScreen.Tips.Distinct().Count(), Is.EqualTo(LoadingScreen.Tips.Length));
            foreach (string tip in LoadingScreen.Tips)
            {
                // Two lines at the largest words. Keys can be changed, so a tip never names one.
                Assert.That(tip.Length, Is.LessThan(150), tip);
                Assert.That(tip, Does.Not.Match(@"\b(press|click|key)\b"), tip);
            }
        }
    }
}

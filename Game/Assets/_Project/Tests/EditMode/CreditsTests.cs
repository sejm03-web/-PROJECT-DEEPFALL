using System.IO;
using System.Linq;
using Deepfall.UI;
using NUnit.Framework;

namespace Deepfall.Tests
{
    /// <summary>Everyone whose work the game borrows is named in it (0.12.12).</summary>
    public sealed class CreditsTests
    {
        [Test]
        public void EveryMakerOfASoundIsNamed()
        {
            string shown = string.Join("\n", Credits.Lines.Select(l => l.words)), kept = File.ReadAllText("Assets/_Project/Resources/Sounds/CREDITS.txt");
            foreach (string maker in new[] { "artisticdude", "rubberduck", "Ogrebane", "StarNinjas", "Free Firearm Sound Library" })
            {
                Assert.That(kept, Does.Contain(maker));
                Assert.That(shown, Does.Contain(maker));
            }

            Assert.That(shown, Does.Contain("leohpaz").And.Contain("Nox_Sound"));
        }

        [Test]
        public void EveryTypefaceIsNamed()
        {
            string shown = string.Join("\n", Credits.Lines.Select(l => l.words));
            foreach (string font in Directory.GetFiles("Assets/_Project/Resources/Fonts", "*.ttf"))
            {
                Assert.That(shown.Replace(" ", string.Empty), Does.Contain(Path.GetFileNameWithoutExtension(font)));
            }
        }
    }
}

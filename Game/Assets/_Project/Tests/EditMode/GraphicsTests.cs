using Deepfall.Audio;
using Deepfall.UI;
using NUnit.Framework;

namespace Deepfall.Tests
{
    /// <summary>The graphics choices for slower PCs (0.17.12).</summary>
    public class GraphicsTests
    {
        private readonly int[] _kept = new int[DisplaySettings.Parts];

        [SetUp]
        public void Keep()
        {
            for (int i = 0; i < _kept.Length; i++)
            {
                _kept[i] = GameSettings.Graphics((GraphicsPart)i);
            }
        }

        [TearDown]
        public void PutBack()
        {
            for (int i = 0; i < _kept.Length; i++)
            {
                GameSettings.SetGraphics((GraphicsPart)i, _kept[i]);
            }
        }

        [Test]
        public void OneChoiceSetsThemAllAndChangingOneMakesItYourOwn()
        {
            Assert.AreEqual(DisplaySettings.Parts, System.Enum.GetValues(typeof(GraphicsPart)).Length);
            for (int level = 0; level < 3; level++)
            {
                GameSettings.Detail = level;
                Assert.AreEqual(level, GameSettings.Detail);
                for (int i = 0; i < DisplaySettings.Parts; i++)
                {
                    Assert.AreEqual(level, GameSettings.Graphics((GraphicsPart)i));
                    Assert.IsNotEmpty(DisplaySettings.Name((GraphicsPart)i));
                }
            }

            GameSettings.SetGraphics(GraphicsPart.Shadows, 0);
            Assert.AreEqual(-1, GameSettings.Detail);
            Assert.AreEqual(2, GameSettings.Graphics(GraphicsPart.Effects));
        }
    }
}

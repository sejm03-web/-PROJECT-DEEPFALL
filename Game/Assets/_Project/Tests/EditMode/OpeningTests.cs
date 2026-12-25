using System.Linq;
using Deepfall.EditorTools;
using Deepfall.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Video;

namespace Deepfall.Tests
{
    /// <summary>The mouse pointer, the game's icon and the start-up scene (0.20.2).</summary>
    public sealed class OpeningTests
    {
        [TestCase(720, 40)]
        [TestCase(1080, 52)]
        [TestCase(1440, 70)]
        [TestCase(2160, 104)]
        public void ThePointerSuitsTheScreen(int high, int size) => Assert.That(DaggerPointer.SizeFor(high), Is.EqualTo(size));

        [Test]
        public void EveryPointerCanBeUsedAsOne()
        {
            foreach ((_, int size) in DaggerPointer.Sizes)
            {
                foreach (bool gold in new[] { false, true })
                {
                    Texture2D picture = DaggerPointer.Picture(size, gold);
                    Assert.That(picture, Is.Not.Null, $"{size} {gold}");
                    Assert.That((picture.width, picture.height), Is.EqualTo((size, size)));
                    Assert.That(picture.isReadable && picture.mipmapCount == 1 && picture.format == TextureFormat.RGBA32, Is.True, $"{size} {gold}");
                    // What clicks is the point of the blade, and there is nothing of it further up or left.
                    int tip = Mathf.RoundToInt(size * DaggerPointer.Tip);
                    Color32[] pixels = picture.GetPixels32();
                    float Solid(int x, int y) => pixels[(size - 1 - y) * size + x].a / 255f;
                    Assert.That(Solid(tip + 2, tip + 2), Is.GreaterThan(0.5f), $"{size} {gold}");
                    Assert.That(Solid(tip - 3, tip - 3), Is.LessThan(0.5f), $"{size} {gold}");
                }
            }
        }

        [Test]
        public void TheGameHasItsIconAtEverySize()
        {
            int[] sizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application);
            Texture2D[] set = PlayerSettings.GetIcons(NamedBuildTarget.Standalone, IconKind.Application);
            Assert.That(set.Length, Is.EqualTo(sizes.Length));
            for (int i = 0; i < sizes.Length; i++)
            {
                Assert.That(set[i], Is.Not.Null.And.EqualTo(GameIcon.Picture(sizes[i])), sizes[i].ToString());
                Assert.That(set[i].width, Is.EqualTo(Mathf.Min(sizes[i], 512)));
            }
        }

        [Test]
        public void TheOpeningIsShortAndItsSoundsAreInOrder()
        {
            var film = Resources.Load<VideoClip>(Opening.Film);
            Assert.That(film, Is.Not.Null);
            Assert.That(film.length, Is.InRange(5.0, 9.0));
            Assert.That(film.audioTrackCount, Is.Zero, "its sounds are the game's own, so that they follow the volume settings");
            Assert.That(Opening.Cues.Select(cue => cue.At), Is.Ordered);
            Assert.That(Opening.Cues.Last().At, Is.LessThan((float)film.length));
            Assert.That(Opening.MusicAt, Is.InRange(Opening.Strike, (float)film.length));
        }

        [Test]
        public void AutomatedTestsSkipTheOpening() => Assert.That(Opening.Wanted, Is.False);
    }
}

using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>The version shown in game matches the newest version in the changelog.</summary>
    public sealed class VersionTests
    {
        [Test]
        public void TheGameVersionMatchesTheNewestChangelogEntry()
        {
            string changelog = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "CHANGELOG.md"));
            Assume.That(File.Exists(changelog), Is.True, "CHANGELOG.md sits at the repository root.");

            Match newest = Regex.Match(File.ReadAllText(changelog), @"^## \[(\d+\.\d+\.\d+)\]", RegexOptions.Multiline);
            Assert.That(newest.Success, Is.True, "The changelog has a version heading such as '## [0.2.4] - 2026-12-14'.");
            Assert.That(PlayerSettings.bundleVersion, Is.EqualTo(newest.Groups[1].Value),
                "Project Settings > Player > Version should match the newest changelog version.");
        }

        [Test]
        public void TheCornerSaysDevelopmentBuildAndAlpha()
        {
            Assert.That(Deepfall.UI.VersionLabel.Describe("0.5.8"), Is.EqualTo("Development Build   Alpha 0.5.8"));
        }

        [Test]
        public void APopupNeedsATitleAndText()
        {
            Assert.That(Deepfall.Hub.HubController.HasResult("You died", "Lost it all."), Is.True);
            Assert.That(Deepfall.Hub.HubController.HasResult(string.Empty, string.Empty), Is.False, "a save stores no last run as empty text");
            Assert.That(Deepfall.Hub.HubController.HasResult(null, "Text"), Is.False);
            Assert.That(Deepfall.Hub.HubController.HasResult("Title", null), Is.False);
        }

        [Test]
        public void TheWelcomeNamesTheVersion()
        {
            Assert.That(Deepfall.Hub.HubController.WelcomeText("0.6.4"),
                Is.EqualTo("Welcome to Deepfall Alpha 0.6.4.\nYour feedback is appreciated, enjoy the playtest!"));
        }
    }
}

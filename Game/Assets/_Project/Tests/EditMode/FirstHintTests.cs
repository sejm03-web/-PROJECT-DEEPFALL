using System;
using System.Collections.Generic;
using Deepfall.Persistence;
using Deepfall.UI;
using NUnit.Framework;

namespace Deepfall.Tests
{
    /// <summary>First-time hints (0.13.5).</summary>
    public sealed class FirstHintTests
    {
        private static string Key(string action) => "K";

        [Test]
        public void EveryHintIsListedOnceAndHasWordsOfItsOwn()
        {
            var listed = new HashSet<FirstHint>();
            var words = new HashSet<string>();
            foreach (HintRules.Line line in HintRules.All)
            {
                Assert.That(listed.Add(line.Hint), line.Hint.ToString());
                string said = HintRules.Words(line.Hint, Key);
                Assert.That(words.Add(said), line.Hint.ToString());
                Assert.That(said.Length, Is.InRange(20, 110), $"{line.Hint} must be one short line");
            }

            Assert.That(listed.Count, Is.EqualTo(Enum.GetValues(typeof(FirstHint)).Length));
        }

        [Test]
        public void EachShowsOnceOnly()
        {
            var seen = new List<string>();
            for (int i = 0; i < HintRules.All.Count; i++)
            {
                FirstHint? next = HintRules.Pick(seen, _ => true, false);
                Assert.That(next, Is.EqualTo(HintRules.All[i].Hint));
                seen.Add(next.ToString());
            }

            Assert.That(HintRules.Pick(seen, _ => true, false), Is.Null);
        }

        [Test]
        public void OnlyWhatHelpsIsSaidInAFight()
        {
            Assert.That(HintRules.Pick(new List<string>(), each => each == FirstHint.Stairs, true), Is.Null);
            Assert.That(HintRules.Pick(new List<string>(), each => each == FirstHint.Stairs, false), Is.EqualTo(FirstHint.Stairs));
            Assert.That(HintRules.Pick(new List<string>(), each => each == FirstHint.Bleeding, true), Is.EqualTo(FirstHint.Bleeding));
        }

        [Test]
        public void SavesAlreadyPlayedSkipTheFirstThingsOnly()
        {
            var old = new SaveData { version = 8, expeditions = 3 };
            old.Upgrade();
            Assert.That(old.hintsSeen, Does.Contain("Bleeding"));
            Assert.That(old.hintsSeen, Does.Not.Contain("Captive"));

            var unplayed = new SaveData { version = 8 };
            unplayed.Upgrade();
            Assert.That(unplayed.hintsSeen, Is.Empty);

            var today = new SaveData { expeditions = 3 };
            today.Upgrade();
            Assert.That(today.hintsSeen, Is.Empty, "a new save keeps only what it was really shown");
        }

        [Test]
        public void WhatWasSeenIsKept()
        {
            var save = new SaveData();
            save.hintsSeen.Add("Shrine");
            Assert.That(SaveSystem.FromJson(UnityEngine.JsonUtility.ToJson(save)).hintsSeen, Is.EqualTo(new[] { "Shrine" }));
        }
    }
}

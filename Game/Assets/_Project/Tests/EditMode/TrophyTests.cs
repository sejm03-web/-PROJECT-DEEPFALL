using System.Collections.Generic;
using System.Linq;
using Deepfall.Enemies;
using Deepfall.Net;
using Deepfall.Persistence;
using Deepfall.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>The Trophy Hall (0.11.6).</summary>
    public sealed class TrophyTests
    {
        private static SaveData NewSave()
        {
            var save = new SaveData();
            save.Upgrade();
            return save;
        }

        [Test]
        public void EveryFoeIsARealEnemy()
        {
            HashSet<string> names = AssetDatabase.FindAssets("t:EnemyDefinition", new[] { "Assets/_Project/Data" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid)).QuestName).ToHashSet();
            for (int i = 0; i < TrophyRules.Foes; i++)
            {
                Assert.That(names, Does.Contain(TrophyRules.Foe((Trophy)i)));
                Assert.That(TrophyRules.FoeOf(TrophyRules.Foe((Trophy)i)), Is.EqualTo(i));
            }

            Assert.That(TrophyRules.FoeOf("Hollow"), Is.EqualTo(-1));
            Assert.That(TrophyRules.FoeOf(null), Is.EqualTo(-1));
        }

        [Test]
        public void AKillCountsOnlyAfterEscapingAndOnlyOnce()
        {
            SaveData save = NewSave();
            TrophyRules.NoteKill(save.expedition, "GraveWarden");
            TrophyRules.NoteKill(save.expedition, "Hollow");
            Assert.That(TrophyRules.Any(save), Is.False);
            TrophyRules.Credit(save);
            TrophyRules.Credit(save);
            Assert.That(TrophyRules.Progress(save, Trophy.Warden), Is.EqualTo(1));
            Assert.That(TrophyRules.Grade(save, Trophy.Warden), Is.EqualTo(1));
            Assert.That(TrophyRules.Any(save), Is.True);
        }

        [Test]
        public void GradesRiseAndEachIsToldOnce()
        {
            SaveData save = NewSave();
            save.trophyKills[(int)Trophy.Abbot] = 1;
            Assert.That(TrophyRules.News(save), Does.Contain("Carrion Abbot (bronze)"));
            Assert.That(TrophyRules.News(save), Is.Null);
            save.trophyKills[(int)Trophy.Abbot] = 10;
            Assert.That(TrophyRules.News(save), Does.Contain("gold"));
            for (int i = 0; i < TrophyRules.Count; i++)
            {
                var trophy = (Trophy)i;
                Assert.That(TrophyRules.Needed(trophy, 1), Is.LessThan(TrophyRules.Needed(trophy, 2)));
                Assert.That(TrophyRules.Needed(trophy, 2), Is.LessThan(TrophyRules.Needed(trophy, 3)));
                Assert.That(TrophyRules.GradeFor(trophy, TrophyRules.Needed(trophy, 1) - 1), Is.Zero);
                Assert.That(TrophyRules.GradeFor(trophy, 100000), Is.EqualTo(TrophyRules.Gold));
                Assert.That(TrophyRules.Describe(trophy, 0), Does.Contain(TrophyRules.Name(trophy)));
            }
        }

        [Test]
        public void AnOldSaveKeepsWhatItBeat()
        {
            var old = JsonUtility.FromJson<SaveData>("{\"version\":7,\"bossesDefeated\":3,\"wardensDefeated\":2}");
            old.Upgrade();
            Assert.That(TrophyRules.Grade(old, Trophy.Abbot), Is.EqualTo(2));
            Assert.That(TrophyRules.Grade(old, Trophy.Warden), Is.EqualTo(1));
            old.Upgrade();
            Assert.That(TrophyRules.Progress(old, Trophy.Abbot), Is.EqualTo(3), "not counted twice");
        }

        [Test]
        public void TheHallNeedsATrophyFirst()
        {
            SaveData save = NewSave();
            Assert.That(AreaRules.Missing(save, Area.TrophyHall), Is.Not.Null);
            save.trophyKills[(int)Trophy.Mimic] = 1;
            Assert.That(AreaRules.Missing(save, Area.TrophyHall), Is.Null);
        }

        [Test]
        public void AHubTravelsWhole()
        {
            SaveData save = NewSave();
            save.areas[2] = 3;
            save.areaFound[2] = 1;
            save.portals[1] = 1;
            save.trophyKills[(int)Trophy.Hound] = 60;
            save.weaponRack[1] = new SavedItem { id = "Cutlass", count = 1, grade = 2, condition = 0.5f };
            HideoutState state = HideoutState.Unpack(HideoutState.Of(save).Pack());
            Assert.That(state.Areas, Is.EqualTo(save.areas));
            Assert.That(state.Found, Is.EqualTo(save.areaFound));
            Assert.That(state.Portals, Is.EqualTo(save.portals));
            Assert.That(state.Trophies[(int)Trophy.Hound], Is.EqualTo(2));
            Assert.That(state.Rack.Select(place => place.id), Is.EqualTo(new[] { string.Empty, "Cutlass", string.Empty }));
            Assert.That(HideoutState.Unpack(new byte[] { 9, 1 }), Is.Null, "a broken message is ignored");
            Assert.That(HideoutState.Unpack(null), Is.Null);
        }
    }
}

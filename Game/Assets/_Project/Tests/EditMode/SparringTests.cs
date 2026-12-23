using System.Linq;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Hub;
using Deepfall.Persistence;
using Deepfall.Progression;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Practice and sparring (0.11.7).</summary>
    public sealed class SparringTests
    {
        private static SaveData NewSave()
        {
            var save = new SaveData();
            save.Upgrade();
            return save;
        }

        [Test]
        public void OnlyBeatenFoesSparAndHarderOnesNeedABetterGround()
        {
            SaveData save = NewSave();
            Assert.That(SparringRules.Blocker(save, SparringRules.Dummies, 1), Is.Null);
            Assert.That(SparringRules.Blocker(save, 0, 3), Is.Not.Null);
            SparringRules.NoteBeaten(save, "Hollow");
            SparringRules.NoteBeaten(save, "Hollow");
            SparringRules.NoteBeaten(save, "Mimic");
            Assert.That(save.foesBeaten, Is.EqualTo(new[] { "Hollow" }));
            Assert.That(SparringRules.Blocker(save, 0, 1), Is.Null);
            SparringRules.NoteBeaten(save, "CarrionAbbot");
            Assert.That(SparringRules.Blocker(save, 6, 2), Does.Contain("level 3"));
            Assert.That(SparringRules.Blocker(save, 6, 3), Is.Null);
        }

        [Test]
        public void OldSavesRememberWhoTheyBeat()
        {
            var old = JsonUtility.FromJson<SaveData>("{\"version\":7,\"enemiesSlain\":40,\"wardensDefeated\":1}");
            old.Upgrade();
            Assert.That(old.foesBeaten, Is.EquivalentTo(new[] { "Hollow", "Brigand", "TunnelHound", "BloatedCrawler", "GraveWarden" }));
        }

        [Test]
        public void NobodyDiesInTheRing()
        {
            var model = new HealthModel(100f) { Least = 1f };
            bool died = false;
            model.Died += () => died = true;
            Assert.That(model.ApplyDamage(500f), Is.EqualTo(99f));
            Assert.That(model.ApplyDamage(500f), Is.Zero);
            Assert.That(model.Current, Is.EqualTo(1f));
            Assert.That(died, Is.False);
            model.Least = 0f;
            model.ApplyDamage(5f);
            Assert.That(died, Is.True);
        }

        [Test]
        public void TheRingHasEveryFoeInOrder()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Hub.unity");
            SparringRing ring = Object.FindObjectsByType<SparringRing>(FindObjectsInactive.Include).Single();
            Assert.That(ring.Foes.Select(foe => foe.Definition.QuestName), Is.EqualTo(SparringRules.Foes.Select(foe => foe.Enemy)));
            Assert.That(ring.InRing(ring.At(new Vector3(13f, 0f, 0f))), Is.True);
            Assert.That(ring.InRing(ring.At(new Vector3(6.6f, 0f, 0f))), Is.False, "those who yield are put outside");
            Assert.That(Object.FindObjectsByType<SparringGuard>(FindObjectsInactive.Include), Has.Length.EqualTo(1));
            Assert.That(ring.GetComponentInParent<AreaSite>(true).Area, Is.EqualTo(Area.Training));
        }
    }
}

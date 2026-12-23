using System;
using System.Collections.Generic;
using System.Linq;
using Deepfall.Dungeon;
using Deepfall.Hub;
using Deepfall.Items;
using Deepfall.Net;
using Deepfall.Persistence;
using Deepfall.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Deepfall.Tests
{
    /// <summary>Finding people and restoring the hub's areas (0.11.2).</summary>
    public sealed class AreaTests
    {
        private const int Smithy = (int)Area.Blacksmith;

        private static ItemCatalogue Catalogue => AssetDatabase.LoadAssetAtPath<ItemCatalogue>("Assets/_Project/Data/ItemCatalogue.asset");

        private static SaveData NewSave()
        {
            var save = new SaveData();
            save.Upgrade();
            return save;
        }

        private static T[] InHub<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

        [Test]
        public void ANewSaveHasTheMerchantAndTheMedicOnly()
        {
            SaveData save = NewSave();
            foreach (Area area in Enum.GetValues(typeof(Area)))
            {
                bool open = area == Area.Merchant || area == Area.Medical;
                Assert.That(AreaRules.Level(save.areas, area), Is.EqualTo(open ? 1 : 0), area.ToString());
            }

            QuestRules.Refresh(save, new System.Random(1));
            Assert.That(save.quests, Is.Not.Empty);
            Assert.That(save.quests.Select(q => q.trader).Distinct(), Is.SubsetOf(new[] { (int)Trader.Merchant, (int)Trader.Medic }), "only people already met ask for things");
        }

        [Test]
        public void AnOldSaveKeepsEveryTraderAndTheBetterBench()
        {
            var old = JsonUtility.FromJson<SaveData>("{\"version\":6,\"copper\":5,\"stations\":[2,3,2,0],\"reputation\":[7,30,12]}");
            old.Upgrade();
            Assert.That(old.version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(AreaRules.Level(old.areas, Area.Blacksmith), Is.EqualTo(3), "the better of forge and armour bench");
            Assert.That(AreaRules.Level(old.areas, Area.Medical), Is.EqualTo(2));
            Assert.That(AreaRules.Level(old.areas, Area.Crafting), Is.EqualTo(1));
            Assert.That(AreaRules.Level(old.areas, Area.Training), Is.EqualTo(1));
            Assert.That(AreaRules.Level(old.areas, Area.Library), Is.Zero, "new to everyone");
            Assert.That(old.reputation, Is.EqualTo(new[] { 7, 30, 12, 0, 0 }));
            Assert.That(CaptiveRules.Next(old), Is.EqualTo(Area.Library), "only the scholar is left to find");
        }

        [Test]
        public void AreasAreSaved()
        {
            SaveData save = NewSave();
            save.areas[Smithy] = 2;
            save.areaFound[(int)Area.Training] = 1;
            var back = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(save));
            back.Upgrade();
            Assert.That(back.areas[Smithy], Is.EqualTo(2));
            Assert.That(back.areaFound[(int)Area.Training], Is.EqualTo(1));
        }

        [Test]
        public void EveryLevelCostsMoreThanTheLastInThingsThatExist()
        {
            Assume.That(Catalogue, Is.Not.Null);
            foreach (Area area in Enum.GetValues(typeof(Area)))
            {
                int last = 0;
                var levels = new int[AreaRules.Count];
                for (int level = AreaRules.StartLevel(area); level < AreaRules.MaxLevel && area != Area.Garden; level++)
                {
                    levels[(int)area] = level;
                    AreaCost cost = AreaRules.NextCost(levels, area).Value;
                    int worth = cost.Copper;
                    foreach ((string id, int count) in cost.Materials)
                    {
                        ItemDefinition item = Catalogue.Find(id);
                        Assert.That(item, Is.Not.Null, $"{area} level {level + 1}: {id}");
                        worth += item.value * count;
                    }

                    Assert.That(worth, Is.GreaterThan(last), $"{area} level {level + 1}");
                    Assert.That(AreaRules.Brings(area, level + 1), Is.Not.Empty);
                    last = worth;
                }

                levels[(int)area] = AreaRules.MaxLevel;
                Assert.That(AreaRules.NextCost(levels, area), Is.Null);
            }
        }

        [Test]
        public void AnAreaNeedsItsKeeperTheCoinAndEveryMaterial()
        {
            SaveData save = NewSave();
            AreaCost cost = AreaRules.NextCost(save.areas, Area.Blacksmith).Value;
            Dictionary<string, int> have = cost.Materials.ToDictionary(m => m.Item, m => m.Count);
            string Blocker(int purse) => AreaRules.Blocker(save, Area.Blacksmith, purse, id => have.TryGetValue(id, out int n) ? n : 0, id => id);

            Assert.That(Blocker(cost.Copper), Does.Contain("Hild"));
            save.areaFound[Smithy] = 1;
            Assert.That(Blocker(cost.Copper), Is.Null);
            Assert.That(Blocker(cost.Copper - 1), Is.EqualTo("You can't afford it"));
            have["Blackwood"]--;
            Assert.That(Blocker(cost.Copper), Does.Contain("Blackwood"));
            save.areas[Smithy] = AreaRules.MaxLevel;
            Assert.That(Blocker(int.MaxValue), Is.EqualTo("Fully upgraded"));
        }

        [Test]
        public void SomeoneIsCertainOnTheThirdExpeditionThatGetsThere()
        {
            SaveData save = NewSave();
            Assert.That(CaptiveRules.Choose(save, 1, 1, false, 0.99), Is.Zero);
            Assert.That(CaptiveRules.Choose(save, 2, 1, false, 0.99), Is.Zero, "a second floor isn't a second try");
            Assert.That(CaptiveRules.Choose(save, 1, 2, false, 0.99), Is.Zero);
            Assert.That(CaptiveRules.Choose(save, 1, 3, false, 0.99), Is.EqualTo(Smithy + 1));
            Assert.That(CaptiveRules.Choose(save, 2, 3, true, 0), Is.Zero, "one person for each expedition");

            SaveData lucky = NewSave();
            Assert.That(CaptiveRules.Choose(lucky, 1, 1, false, 0), Is.EqualTo(Smithy + 1));
        }

        [Test]
        public void PeopleAreHeldOnlyDeepEnough()
        {
            SaveData save = NewSave();
            save.areaFound[Smithy] = save.areaFound[(int)Area.Training] = 1;
            Assert.That(CaptiveRules.Choose(save, 1, 1, false, 0), Is.Zero);
            Assert.That(save.captiveTries, Is.Zero, "a floor too shallow isn't a try");
            Assert.That(CaptiveRules.Choose(save, 2, 1, false, 0), Is.EqualTo((int)Area.Crafting + 1));
        }

        [Test]
        public void CreditComesOnceAndOnlyFromBeingFreed()
        {
            SaveData save = NewSave();
            Assert.That(CaptiveRules.Credit(save), Is.Null);
            save.captiveTries = 2;
            save.expedition.freed = Smithy + 1;
            Assert.That(CaptiveRules.Credit(save), Does.Contain("Hild"));
            Assert.That(save.areaFound[Smithy], Is.EqualTo(1));
            Assert.That((save.expedition.freed, save.captiveTries), Is.EqualTo((0, 0)));
            save.expedition.freed = Smithy + 1;
            Assert.That(CaptiveRules.Credit(save), Is.Null, "already home");
        }

        [Test]
        public void AVisitorUsesWhatTheHostHasOpenedAtTheirOwnLevel()
        {
            int[] own = NewSave().areas, hosts = NewSave().areas;
            own[(int)Area.Medical] = 3;
            hosts[Smithy] = 3;
            own[(int)Area.Crafting] = 2;
            Assert.That(AreaRules.Usable(own, hosts, true, Area.Blacksmith), Is.EqualTo(1), "the host's, at the first level");
            Assert.That(AreaRules.Usable(own, hosts, true, Area.Medical), Is.EqualTo(3), "their own level");
            Assert.That(AreaRules.Usable(own, hosts, true, Area.Crafting), Is.Zero, "shut in the host's hub");
            Assert.That(AreaRules.Usable(own, hosts, false, Area.Crafting), Is.EqualTo(2), "at home again");
        }

        [Test]
        public void TheHostsAreasTravelWhole()
        {
            int[] levels = NewSave().areas, found = new int[AreaRules.Count];
            levels[Smithy] = 2;
            found[(int)Area.Library] = 1;
            Assert.That(HideoutShare.Shown(levels, found, joined: true), Is.EqualTo(found));
            Assert.That(HideoutShare.Shown(levels, null, joined: true), Is.EqualTo(levels), "until the host is heard");
        }

        [Test]
        public void EachAreaStandsInTheHubWithItsSign()
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Hub.unity", OpenSceneMode.Additive);
            try
            {
                AreaSite[] sites = InHub<AreaSite>(scene);
                Assert.That(sites.Select(s => s.Area).OrderBy(a => a), Is.EqualTo(Enum.GetValues(typeof(Area)).Cast<Area>()));
                Assert.That(InHub<AreaSign>(scene).Select(s => s.Area).OrderBy(a => a), Is.EqualTo(sites.Select(s => s.Area).OrderBy(a => a)));
                foreach (AreaSite site in sites)
                {
                    site.Show(0, true);
                    Assert.That(site.Restored.activeSelf, Is.False);
                    if (AreaRules.StartLevel(site.Area) == 0)
                    {
                        Assert.That(site.Ruin.activeSelf, Is.True, $"{site.Area} has a ruin");
                        Assert.That(site.Waiting != null, Is.EqualTo(AreaRules.Person(site.Area) != null), $"{site.Area}: someone to wait");
                    }

                    site.Show(1, true);
                    Assert.That(site.Restored.activeSelf, Is.True);
                    Assert.That(site.Waiting == null || !site.Waiting.activeSelf, Is.True);
                }

                foreach (Merchant merchant in InHub<Merchant>(scene))
                {
                    AreaSite home = merchant.GetComponentInParent<AreaSite>(true);
                    Assert.That(home, Is.Not.Null, merchant.name);
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void TheMerchantSellsSimpleGearUntilThereIsASmithy()
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Hub.unity", OpenSceneMode.Additive);
            try
            {
                Merchant merchant = InHub<Merchant>(scene).First(m => new SerializedObject(m).FindProperty("trader").enumValueIndex == (int)Trader.Merchant);
                var wares = (IEnumerable<Merchant.Ware>)typeof(Merchant).GetField("wares", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(merchant);
                SaveData save = NewSave();
                List<Merchant.Ware> before = TraderStock.OnOffer(wares, save);
                Assert.That(before.Any(w => w.item.weapon != null && w.always), Is.True, "a weapon");
                Assert.That(before.Any(w => w.item.weapon == null && w.item.protection > 0f && w.always), Is.True, "armour");
                Assert.That(before.Any(w => w.item.name == "Whetstone" && w.always), Is.True, "the means to mend it");
                save.areas[Smithy] = 1;
                Assert.That(TraderStock.OnOffer(wares, save).Any(w => w.untilSmithy), Is.False);
                Assert.That(TraderStock.OnOffer(wares, save).Count, Is.LessThan(before.Count));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void TheCageHoldsOnePersonAndOpensOnce()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<Captive>("Assets/_Project/Prefabs/Captive.prefab");
            Assert.That(prefab, Is.Not.Null);
            Captive cage = UnityEngine.Object.Instantiate(prefab);
            try
            {
                foreach (Area area in AreaRules.Captives)
                {
                    cage.Hold(area);
                    Assert.That(cage.GetPrompt(null), Does.Contain(AreaRules.Person(area)));
                    var people = new SerializedObject(cage).FindProperty("people");
                    Assert.That(Enumerable.Range(0, people.arraySize).Count(i => ((GameObject)people.GetArrayElementAtIndex(i).objectReferenceValue).activeSelf), Is.EqualTo(1));
                }

                Assert.That(cage.CanInteract(null), Is.True);
                cage.Free();
                Assert.That(cage.IsFree, Is.True);
                Assert.That(cage.CanInteract(null), Is.False);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(cage.gameObject);
            }
        }
    }
}

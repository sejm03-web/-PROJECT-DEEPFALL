using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Deepfall.Enemies;
using Deepfall.Hub;
using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.Net;
using Deepfall.Persistence;
using Deepfall.Player;
using Deepfall.Progression;
using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>-deepfallPart boards: the hub's boards, mirror and trainer, a run's end and the altar's choice (0.19.6), also with the largest words on plain backs.</summary>
    public sealed partial class UiShots
    {
        private IEnumerator BoardShots(HubController hub)
        {
            QuitOnError();
            hub.CloseResult();
            hub.CloseResult();
            SaveData save = hub.Data;
            for (int i = 0; i < save.areas.Length; i++)
            {
                save.areas[i] = 2;
            }

            new[] { 34, 12, 100, 3, 71 }.CopyTo(save.reputation, 0);
            save.copper = 640 * Money.CopperPerSilver;
            Stock(hub, ("AncientRelic", 2));
            yield return new WaitForSecondsRealtime(4f);
            yield return Named();
            yield return Boards(hub, string.Empty);
            (int size, bool plain) = (Reading.TextSize, Reading.Plain);
            Reading.Use(2, true);
            yield return Named("_largest");
            yield return Boards(hub, "_largest");
            Reading.Use(size, plain);

            var party = Menu<CoopBoard>();
            party.HostHere();
            yield return new WaitForSecondsRealtime(3f);
            yield return Of(party, "9n_coop_hosting");
            CoopSession.Leave();
            yield return new WaitForSecondsRealtime(1f);

            hub.BeginExpedition(ExpeditionRules.Shallows, 1, 3);
            yield return new WaitForSecondsRealtime(7f);
            var runner = FindAnyObjectByType<Deepfall.Dungeon.DungeonRunner>();
            // A blow closes the choice, as it should, and then there is nothing to photograph.
            foreach (EnemyController enemy in FindObjectsByType<EnemyController>())
            {
                enemy.gameObject.SetActive(false);
            }

            Transform altar = runner.Altar.transform;
            Players.Local.GetComponent<PlayerMotor>().Teleport(altar.position + altar.forward * 3f, Quaternion.LookRotation(-altar.forward));
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Choice(runner, string.Empty);
            Blessed.Held = BlessingRules.With(BlessingRules.With(0, Blessing.Embers), Blessing.Stoneskin);
            Reading.Use(2, true);
            yield return Choice(runner, "_largest");
            Reading.Use(size, plain);
        }

        private IEnumerator Choice(Deepfall.Dungeon.DungeonRunner runner, string size)
        {
            runner.Altar.Open();
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Shot("9p_altar" + size);
            if (runner.TryGetComponent(out BlessingPanel choice))
            {
                choice.Close();
            }

            yield return null;
        }

        /// <summary>Names over the people of the hub, from where they are read.</summary>
        private IEnumerator Named(string size = "")
        {
            HubNpc smith = FindObjectsByType<HubNpc>().First(person => person.DisplayName.StartsWith("Hild") && !(person.Station is AreaSign));
            Vector3 before = smith.transform.position + smith.transform.forward * 3.4f;
            Players.Local.GetComponent<PlayerMotor>().Teleport(before, Quaternion.LookRotation(-smith.transform.forward));
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Shot("9i_names" + size);
        }

        private static void Stock(HubController hub, params (string Id, int Count)[] things)
        {
            var bag = Players.Local.GetComponent<PlayerInventory>();
            foreach ((string id, int count) in things)
            {
                ItemDefinition item = hub.FindItem(id);
                for (int left = count; item != null && left > 0; left -= item.maxStack)
                {
                    bag.Backpack.TryAdd(new ItemStack(item, Mathf.Min(left, item.maxStack)));
                }
            }
        }

        private IEnumerator Boards(HubController hub, string size)
        {
            SaveData save = hub.Data;
            var board = Menu<QuestBoard>();
            save.quests.Clear();
            QuestRules.Refresh(save, new System.Random(4));
            yield return Of(board, "9j_quests_new" + size);
            foreach (SavedQuest quest in QuestRules.Offers(save).Take(QuestRules.MaxAccepted).ToArray())
            {
                QuestRules.Accept(save, quest);
            }

            SavedQuest hunt = QuestRules.Requests(save).FirstOrDefault(quest => !QuestRules.HandsInItems(quest));
            if (hunt != null)
            {
                hunt.progress = Mathf.Max(1, hunt.count);
            }

            yield return Of(board, "9j_quests" + size);

            var trainer = Menu<Trainer>();
            new[] { 1, 0, 3, 2, 0, 1, 0 }.CopyTo(save.upgrades, 0);
            yield return Of(trainer, "9k_trainer" + size);

            RecordsBoard[] both = FindObjectsByType<RecordsBoard>();
            RecordsBoard records = both.First(each => !each.IsMirror), mirror = both.First(each => each.IsMirror);
            (save.expeditions, save.extractions, save.deaths, save.enemiesSlain, save.valueExtracted, save.secondsBelow) = (31, 19, 12, 486, 1284500, 51240f);
            yield return Of(records, "9l_records" + size);

            var interactor = Players.Local.GetComponent<PlayerInteractor>();
            Beside(interactor, mirror);
            yield return new WaitForSecondsRealtime(0.25f);
            float[] learnt = (float[])save.mastery.Clone();
            new[] { 90000f, 640f, 1800f, 90f, 2900f, 0f }.CopyTo(save.mastery, 0);
            save.capes = new List<string> { "survivor", "abbot", "warden" };
            save.capeWorn = "abbot";
            mirror.Interact(interactor);
            mirror.ShowCharacters();
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Shot("9m_mirror_character" + size);
            mirror.ShowMastery();
            yield return Shot("9m_mirror_mastery" + size);
            mirror.ShowCapes();
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Shot("9m_mirror_capes" + size);
            mirror.Close();
            learnt.CopyTo(save.mastery, 0);

            var party = Menu<CoopBoard>();
            yield return Of(party, "9n_coop" + size);
            party.ShowTesting(true);
            yield return Of(party, "9n_coop_testing" + size);
            party.ShowTesting(false);

            hub.ShowRun(Ended(false), "Hild the Blacksmith got out too, and is waiting by the ruined Smithy. A chest of spoils waits beside your stash.");
            yield return new WaitForSecondsRealtime(1.6f);
            yield return Shot("9o_run_escaped" + size);
            hub.CloseResult();
            hub.ShowRun(Ended(true), "Everything you carried is lost, but your pouch was kept.");
            yield return new WaitForSecondsRealtime(1.6f);
            yield return Shot("9o_run_died" + size);
            hub.CloseResult();
            hub.ShowResult("A new cape", CapeRules.News(CapeRules.All.Take(2).ToList()) ?? "You have earned a cape.");
            yield return Shot("9o_popup" + size);
            hub.CloseResult();
        }

        /// <summary>A run that ended well, or one that didn't.</summary>
        internal static RunReport Ended(bool badly)
        {
            if (badly)
            {
                return new RunReport
                {
                    title = SaveData.TitleDied, words = "You were killed by a Barrow Knight on floor 2.", expedition = "The Shallows", floor = 2, danger = 2, seconds = 611f,
                    score = 240, perfectBlocks = 1, slain = 5, foes = "Hollow × 4, Bloated Crawler", value = 6120, lost = true, bestItem = "Cutlass", bestName = "Fine Cutlass", bestRarity = 1, bestWorth = 390, fortune = 1,
                };
            }

            var good = new RunReport
            {
                title = SaveData.TitleEscaped, words = "You escaped with everything you carried.", expedition = "The Deep", floor = 3, danger = 6, seconds = 1874f,
                score = 1460, perfectBlocks = 9, slain = 23, foes = "Hollow × 11, Tunnel Hound × 6, Brigand × 4, Grave Warden...", value = 28450, bestItem = "SilverChalice", bestName = "Silver Chalice", bestRarity = 2, bestWorth = 4200, fortune = 2,
            };
            good.blessings.AddRange(new[] { "Embers", "Stoneskin" });
            good.records.AddRange(new[] { "Highest score, past 1120", "Richest haul yet" });
            good.mastery.Add("Cutlass: now rank 3, 8% to rank 4");
            good.friends.Add("Tom: 19 slain, 4 perfect blocks, score 1180");
            return good;
        }
    }
}

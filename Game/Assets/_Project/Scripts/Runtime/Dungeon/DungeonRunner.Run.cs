using Deepfall.Audio;
using System;
using System.Collections;
using System.Collections.Generic;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.Net;
using Deepfall.Persistence;
using Deepfall.Player;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace Deepfall.Dungeon
{
    public sealed partial class DungeonRunner
    {
        // ------------------------------------------------------------ The run

        /// <summary>Loads the save, gives the player what they carried in, and readies the way out.</summary>
        private void BeginRun()
        {
            _save = SaveSystem.Load();
            if (_save.expedition.inExpedition)
            {
                dangerLevel = DungeonPopulation.ClampDanger(_save.expedition.expeditionDanger);
            }
            else
            {
                // Played directly rather than from the hub: start an expedition now.
                _save.expedition.inExpedition = true;
                _save.expedition.expeditionDanger = dangerLevel;
                _save.expedition.expeditionName = "Test";
                _save.expedition.floor = 1;
                _save.expedition.maxFloors = Descent.ExpeditionFloors;
                _save.expedition.carriedHealth = -1f;
                _save.expedition.carriedBleeding = false;
                _save.expedition.freed = 0;
                _save.expedition.fortune = 0;
                _save.expedition.blessings = 0;
                Array.Clear(_save.expedition.trophyKills, 0, _save.expedition.trophyKills.Length);
                _save.expeditions++;
                _save.expedition.run = RunStats.Begin(DateTime.Now, _save);
            }

            _save.expedition.run.NoteDanger(dangerLevel);
            RunReport.Mine = RunReport.Pack(_save.expedition.run);
            _floor = Math.Max(1, _save.expedition.floor);
            _maxFloors = Math.Max(0, _save.expedition.maxFloors);
            _save.deepestFloor = Math.Max(_save.deepestFloor, _floor);
            if (_maxFloors == 0)
            {
                _save.deepestEndlessFloor = Math.Max(_save.deepestEndlessFloor, _floor);
            }

            Deepfall.Progression.QuestRules.RecordFloor(_save, _save.expedition.expeditionName, _floor);
            SaveSystem.Save(_save);

            PlayerPresence local = Players.Local;
            GameObject player = local != null ? local.gameObject : null;
            if (player != null)
            {
                _inventory = player.GetComponent<PlayerInventory>();
                _playerHealth = player.GetComponent<Health>();
                if (player.TryGetComponent(out PlayerDeath death))
                {
                    death.RestartScene = false;
                }

                _playerHealth.Model.Died += OnPlayerDied;
                _playerHealth.DamageTaken += OnPlayerHit;
                if (player.TryGetComponent(out Deepfall.Progression.PlayerUpgrades upgrades))
                {
                    upgrades.Apply(_save.upgrades, _save.satchelColumns, _save.capeWorn, _save.character);
                }

                InventorySaver.ReadLoadout(_save.loadout, _inventory, catalogue);
                WearBlessings();

                // Wounds carry down the stairs: no free heal between floors.
                if (_save.expedition.carriedHealth > 0f)
                {
                    _playerHealth.Model.SetCurrent(_save.expedition.carriedHealth);
                }

                if (_save.expedition.carriedBleeding && player.TryGetComponent(out Bleeding bleeding))
                {
                    bleeding.Model.Begin();
                }
            }

            _extraction = new ExtractionModel(extractionTime);
        }

        public void BeginExtraction()
        {
            if (_runOver || _extraction == null || BossAlive)
            {
                return;
            }

            if (Following)
            {
                CoopDirector.Ask(LeaveAsk.Extract);
                return;
            }

            if (Leading)
            {
                HostBeginExtraction();
                return;
            }

            _extraction.Begin();
            ShowNotice("Extracting: stay on the pad and don't get hit.");
        }

        private void UpdateExtraction()
        {
            if (!_extraction.IsRunning || _inventory == null)
            {
                return;
            }

            if (Following || Leading)
            {
                UpdateGroupExtraction();
                return;
            }

            if (PlayerDowned.Local != null && PlayerDowned.Local.IsDown)
            {
                _extraction.Interrupt();
                ShowNotice("Extraction interrupted: you went down.");
                return;
            }

            int secondBefore = Mathf.CeilToInt(_extraction.Remaining);
            Vector3 offset = _inventory.transform.position - ExitPosition;
            offset.y = 0f;
            if (_extraction.Tick(Time.deltaTime, offset.magnitude <= extractionRadius))
            {
                CompleteExtraction();
            }
            else if (_extraction.State == ExtractionState.Interrupted)
            {
                ShowNotice("Extraction interrupted: you left the pad.");
            }
            else if (Mathf.CeilToInt(_extraction.Remaining) < secondBefore)
            {
                GameAudio.Play2D(Sound.ExtractTick, 0.6f);
            }
        }

        private void OnPlayerHit(DamageInfo info)
        {
            if (info.Amount > 0f && IsExtracting)
            {
                if (Following)
                {
                    CoopDirector.Ask(LeaveAsk.Stop);
                    return;
                }

                if (Leading)
                {
                    StopGroupExtraction("Extraction interrupted: one of you was hit.");
                    return;
                }

                _extraction.Interrupt();
                ShowNotice("Extraction interrupted: you were hit.");
            }
        }

        private void CompleteExtraction()
        {
            _runOver = true;
            int value = _inventory.AtRiskValue + _inventory.Pouch.TotalValue;
            List<ItemStack> haul = Carried(withPouch: true);
            _save.loadout = InventorySaver.WriteLoadout(_inventory);
            _save.expedition.inExpedition = false;
            _save.extractions++;
            if ((Leading || Following) && StandingHere() >= Deepfall.Progression.CapeRules.FullGroup)
            {
                _save.fullGroupEscapes++;
            }

            Deepfall.Progression.TrophyRules.Credit(_save);
            _save.valueExtracted += value;
            int gilded = Deepfall.Progression.Blessed.ExtraCoin(CoinCarried());
            _save.copper += gilded;
            _save.coinExtracted += CoinCarried() + gilded;
            _save.bestHaul = Math.Max(_save.bestHaul, value);
            NoteTimeBelow();
            // You come home as hurt as you left; bleeding stops once you are out.
            _save.homeHealth = _playerHealth != null ? _playerHealth.Model.Current : -1f;
            string portals = string.Empty;
            if (_maxFloors > 0 && _floor >= _maxFloors)
            {
                _save.expeditionsCompleted++;
                bool Proven(string name) => Deepfall.Progression.ExpeditionRules.IsProven(_save, name);
                (bool deep, bool abyss) = (Proven(Deepfall.Progression.ExpeditionRules.Deep), Proven(Deepfall.Progression.ExpeditionRules.Abyss));
                Deepfall.Progression.ExpeditionRules.RecordFinished(_save, _save.expedition.expeditionName);
                portals = !deep && Proven(Deepfall.Progression.ExpeditionRules.Deep) ? " You now know how to mend the portal to the Deep."
                    : !abyss && Proven(Deepfall.Progression.ExpeditionRules.Abyss) ? " You now know how to mend the portals to the Abyss and the Endless Descent." : string.Empty;
                Deepfall.Progression.QuestRules.RecordFinished(_save, _save.expedition.expeditionName);
            }
            GameAudio.Play2D(Sound.Extracted);
            ScoreEvents.Award(ScoreRules.ExtractBonus(value), "Escaped");
            _save.lastRunTitle = Deepfall.Persistence.SaveData.TitleEscaped;
            Report(SaveData.TitleEscaped, "You escaped with everything you carried.", haul, value, lost: false);
            _save.lastRunMessage = gilded > 0 ? $"Your coin was gilded: {Money.Rich(gilded)} more." : string.Empty;
            if (Deepfall.Progression.Rewards.Earned(_floor))
            {
                Deepfall.Progression.Rewards.Add(_save, Deepfall.Progression.Rewards.Roll(catalogue.Items, dangerLevel, () => UnityEngine.Random.value * 0.99999f, Fortune));
                portals += " A chest of spoils waits beside your stash.";
            }
            else
            {
                portals += " " + Deepfall.Progression.Rewards.TooShallow;
            }

            _save.lastRunMessage = WithRescue(_save.lastRunMessage + portals).Trim();
            if (_playerHealth != null && _playerHealth.Model.Current < _playerHealth.Model.Max)
            {
                _save.lastRunMessage += " Rest by the hearth to recover.";
            }
            RunLog.Append(_save, RunOutcome.Extracted, null, value);
            SaveSystem.Save(_save);
            if (CoopRun.Leading)
            {
                // Everyone was on the pad: the group goes home together.
                CoopDirector.HostExtracted();
            }

            Deepfall.UI.LoadingScreen.ToHub(hubScene);
        }

        /// <summary>Everything the player has on them.</summary>
        private List<ItemStack> Carried(bool withPouch)
        {
            var carried = new List<ItemStack>();
            foreach (GridItem placed in _inventory.Backpack.Items)
            {
                carried.Add(placed.Stack);
            }

            if (withPouch)
            {
                foreach (GridItem placed in _inventory.Pouch.Items)
                {
                    carried.Add(placed.Stack);
                }
            }

            foreach (EquipSlot slot in Equipment.Slots)
            {
                carried.Add(_inventory.Equipment.Get(slot));
            }

            return carried;
        }

        /// <summary>Writes down how the run went, for the hub to show (0.17.8).</summary>
        private void Report(string title, string words, List<ItemStack> carried, int value, bool lost)
        {
            RunReport report = RunReport.Of(_save, title, words);
            report.Haul(carried, value, lost, _save.expedition.run != null ? _save.expedition.run.haulToBeat : 0);
            foreach (Deepfall.Progression.Blessing held in Deepfall.Progression.BlessingRules.Each(_save.expedition.blessings))
            {
                report.blessings.Add(Deepfall.Progression.BlessingRules.Of(held).Name);
            }

            foreach (CoopAvatar friend in CoopAvatar.All)
            {
                string feats = friend != null && !friend.IsOwner ? RunReport.Feats(friend.PlayerName, friend.Feats) : null;
                if (feats != null)
                {
                    report.friends.Add(feats);
                }
            }

            _save.lastRun = report;
        }

        /// <summary>Credits whoever was freed, now that the player is safe, and adds the news to the run's result.</summary>
        private string WithRescue(string message)
        {
            string news = Deepfall.Progression.CaptiveRules.Credit(_save);
            return news == null ? message : $"{message} {news}";
        }

        /// <summary>How many of the group are on this floor and on their feet, this player included.</summary>
        private static int StandingHere()
        {
            int standing = 0;
            foreach (CoopAvatar avatar in CoopAvatar.All)
            {
                if (avatar != null && avatar.IsStanding)
                {
                    standing++;
                }
            }

            return standing;
        }

        /// <summary>Counts friends helped up, towards a cape.</summary>
        private void OnFriendRevived()
        {
            if (_save != null)
            {
                _save.friendsRevived++;
                SaveSystem.Save(_save);
            }
        }

        private void OnPlayerDied()
        {
            if (_runOver)
            {
                return;
            }

            string cause = _playerHealth != null ? _playerHealth.LastCause : null;
            string what = string.IsNullOrEmpty(cause) ? $"You died on floor {_floor}" : $"You were killed by {cause} on floor {_floor}";
            if (DiedInGroup(what, cause))
            {
                // The group plays on: watch them (5.4).
                return;
            }

            RecordLoss(what, RunOutcome.Died, cause);
            EndGroupRun("the host died");
            StartCoroutine(ReturnToHub(deathDelay));
        }

        /// <summary>
        /// Gives up the expedition from the pause menu. It counts as a death: everything carried is
        /// lost except the pouch, and the player returns to the hub at once.
        /// </summary>
        public void Abandon()
        {
            if (_dead)
            {
                GoHomeDead();
                return;
            }

            if (_runOver)
            {
                return;
            }

            RecordLoss("You abandoned the expedition", RunOutcome.Abandoned, null);
            EndGroupRun("the host gave up");
            Deepfall.UI.LoadingScreen.ToHub(hubScene);
        }

        private void RecordLoss(string what, RunOutcome outcome, string cause)
        {
            _runOver = true;
            _extraction.Interrupt();
            int lost = _inventory.AtRiskValue;
            List<ItemStack> gone = Carried(withPouch: false);
            _inventory.ClearCarried(includePouch: false);
            _save.loadout = InventorySaver.WriteLoadout(_inventory);
            _save.expedition.inExpedition = false;
            _save.deaths++;
            NoteTimeBelow();
            _save.homeHealth = -1f;
            _save.lastRunTitle = outcome == RunOutcome.Abandoned ? Deepfall.Persistence.SaveData.TitleAbandoned : Deepfall.Persistence.SaveData.TitleDied;
            Report(_save.lastRunTitle, what + ".", gone, lost, lost: true);
            _save.lastRunMessage = "Everything you carried is lost, but your pouch was kept.";
            RunLog.Append(_save, outcome, cause, lost);
            SaveSystem.Save(_save);
        }

        /// <summary>
        /// Takes the stairs: everything carried, current health and any bleeding go down to a new
        /// floor, which starts one danger level higher than this one is now.
        /// </summary>
        public void Descend()
        {
            if (!CanDescend || _inventory == null)
            {
                return;
            }

            if (Following)
            {
                CoopDirector.Ask(LeaveAsk.Stairs);
                return;
            }

            if (Leading && !GroupGathered(StairsPosition, StairsRadius, "at the stairs to go down"))
            {
                return;
            }

            int nextDanger = Descent.NextFloorDanger(dangerLevel, DangerCeiling);
            if (CoopRun.Leading)
            {
                // Everyone goes down together, to the same next floor.
                int seed = CoopRun.NewSeed();
                int captive = ChooseCaptive(_save, _floor + 1, _save.expeditions, _save.expedition.freed > 0);
                CoopRun.NextFloor(seed, captive);
                CoopDirector.HostDescend(seed, nextDanger, captive, NextFortune);
            }

            GoDown(nextDanger, NextFortune);
        }

        private void GoDown(int nextDanger, int nextFortune)
        {
            _runOver = true;
            _save.loadout = InventorySaver.WriteLoadout(_inventory);
            _save.expedition.carriedHealth = _playerHealth.Model.Current;
            _save.expedition.carriedBleeding = _inventory.TryGetComponent(out Bleeding bleeding) && bleeding.IsBleeding;
            ScoreEvents.Award(ScoreRules.NewFloor, "Deeper");
            _save.expedition.floor = _floor + 1;
            _save.expedition.expeditionDanger = nextDanger;
            _save.expedition.fortune = nextFortune;
            _save.deepestFloor = Math.Max(_save.deepestFloor, _save.expedition.floor);
            SaveSystem.Save(_save);
            GameAudio.Play2D(Sound.DangerRise);
            Deepfall.UI.LoadingScreen.ToFloor(SceneManager.GetActiveScene().name, _save.expedition);
        }

        /// <summary>
        /// This player's run is over by death or giving up. The host's ends the group's run (everyone else goes home
        /// with their gear); a joined player's takes them out of the group.
        /// </summary>
        private void EndGroupRun(string why)
        {
            if (CoopRun.Leading)
            {
                CoopDirector.HostRunOver(why);
            }
            else
            {
                LeaveGroupQuietly();
            }
        }

        /// <summary>Adds this expedition's time to the records, once, when it ends.</summary>
        private void NoteTimeBelow()
        {
            if (_save.expedition.run != null)
            {
                _save.secondsBelow += _save.expedition.run.seconds;
            }
        }

        /// <summary>Coin carried, in copper.</summary>
        private int CoinCarried()
        {
            int copper = 0;
            foreach (InventoryGrid grid in new[] { _inventory.Backpack, _inventory.Pouch })
            {
                foreach (GridItem item in grid.Items)
                {
                    if (item.Stack.Definition.isCoin)
                    {
                        copper += item.Stack.Definition.value * item.Stack.Count;
                    }
                }
            }

            return copper;
        }

        private IEnumerator ReturnToHub(float delay)
        {
            yield return new WaitForSeconds(delay);
            Deepfall.UI.LoadingScreen.ToHub(hubScene);
        }
    }
}

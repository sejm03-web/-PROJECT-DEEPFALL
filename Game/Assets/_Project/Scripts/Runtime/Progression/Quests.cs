using System;
using System.Collections.Generic;
using System.Linq;
using Deepfall.Persistence;

namespace Deepfall.Progression
{
    /// <summary>A kind of request a trader can post on the quest board.</summary>
    public sealed class QuestTemplate
    {
        public string Id;
        public Trader Trader;
        public QuestKind Kind;
        public string Title;
        public string Description;
        public string Target;
        public int Count = 1;
        public string Expedition;
        public int Floor = 1;
        /// <summary>Only offered once reputation with the trader is at least this.</summary>
        public int MinLevel;
        /// <summary>Optional: an expedition that must be open first, when the quest itself doesn't name it (0.17.16).</summary>
        public string Needs;
        public int RewardCopper;
        public int RewardReputation;
        public int SatchelStep;
        /// <summary>Optional: an item, by asset name, given on completion. Such quests can be done once.</summary>
        public string RewardItem;
        /// <summary>Optional: materials for the hideout, by asset name, given every time (0.10.1).</summary>
        public string RewardMaterial;
        public int RewardMaterialCount;
    }

    /// <summary>
    /// The quest board's rules: which requests are posted, accepting them, counting kills and depth
    /// during expeditions, and when a quest can be handed in. Works on the save, free of Unity objects,
    /// so it can be tested directly.
    /// </summary>
    // The templates are fixed data, never changed while playing, so there is nothing to reset.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class QuestRules
    {
        public const int OffersShown = 3;
        public const int MaxAccepted = 3;

        public const string DeepExpedition = "Deep";
        public const string ShallowExpedition = "Shallow";
        public const string EndlessExpedition = "Endless descent";

        /// <summary>Every request the traders make. Targets are item or enemy asset names.</summary>
        public static readonly QuestTemplate[] Templates =
        {
            // The merchant: valuables, lost things and depth.
            new QuestTemplate { Id = "candlesticks", Trader = Trader.Merchant, Kind = QuestKind.Recover, Title = "Light for the chapel", Description = "Bring me two brass candlesticks.", Target = "BrassCandlestick", Count = 2, RewardCopper = 1500, RewardReputation = 5 },
            new QuestTemplate { Id = "chalice", Trader = Trader.Merchant, Kind = QuestKind.Recover, Title = "A silver chalice", Description = "A buyer wants a silver chalice. Bring one back.", Target = "SilverChalice", RewardCopper = 4000, RewardReputation = 7, RewardMaterial = "Bitterroot", RewardMaterialCount = 4 },
            new QuestTemplate { Id = "ring", Trader = Trader.Merchant, Kind = QuestKind.Recover, Title = "A gold ring", Description = "Find me a gold ring, no questions asked.", Target = "GoldRing", MinLevel = 1, RewardCopper = 7000, RewardReputation = 10 },
            new QuestTemplate { Id = "ledger", Trader = Trader.Merchant, Kind = QuestKind.Retrieve, Title = "The Drowned Ledger", Description = "My old partner's ledger is somewhere on the second floor of a Deep expedition. Look in the chests.", Target = "DrownedLedger", Expedition = DeepExpedition, Floor = 2, MinLevel = 1, RewardCopper = 8000, RewardReputation = 15 },
            new QuestTemplate { Id = "endless4", Trader = Trader.Merchant, Kind = QuestKind.Delve, Title = "Map the depths", Description = "Reach floor 4 of an Endless descent and come back to tell me about it.", Count = 4, Expedition = EndlessExpedition, RewardCopper = 5000, RewardReputation = 10, RewardMaterial = "Blackwood", RewardMaterialCount = 4 },

            // The medic: linen, roots and the walking sick.
            new QuestTemplate { Id = "linen", Trader = Trader.Medic, Kind = QuestKind.Deliver, Title = "Clean linen", Description = "I am cutting up my own sheets. Bring me four cloth.", Target = "Cloth", Count = 4, RewardCopper = 600, RewardReputation = 5 },
            new QuestTemplate { Id = "crawlers", Trader = Trader.Medic, Kind = QuestKind.Hunt, Title = "The bloated ones", Description = "They spread sickness. Put down two Bloated Crawlers.", Target = "BloatedCrawler", Count = 2, RewardCopper = 1500, RewardReputation = 7, RewardMaterial = "Bitterroot", RewardMaterialCount = 3 },
            new QuestTemplate { Id = "bitterroot", Trader = Trader.Medic, Kind = QuestKind.Deliver, Title = "Roots for boiling", Description = "Bring me five bitterroot. It grows where the water stands.", Target = "Bitterroot", Count = 5, MinLevel = 1, RewardCopper = 1800, RewardReputation = 8, RewardMaterial = "Blackwood", RewardMaterialCount = 2 },

            // The alchemist: bottles, dust and things that burn.
            new QuestTemplate { Id = "bottles", Trader = Trader.Alchemist, Kind = QuestKind.Deliver, Title = "Glass", Description = "Mine keep breaking. Bring me four empty bottles.", Target = "EmptyBottle", Count = 4, RewardCopper = 700, RewardReputation = 5, RewardMaterial = "Saltpetre", RewardMaterialCount = 2 },
            new QuestTemplate { Id = "gravedust", Trader = Trader.Alchemist, Kind = QuestKind.Deliver, Title = "What the dead leave", Description = "Bring me five grave dust, and don't breathe it in.", Target = "GraveDust", Count = 5, RewardCopper = 1500, RewardReputation = 7 },
            new QuestTemplate { Id = "saltpetre", Trader = Trader.Alchemist, Kind = QuestKind.Deliver, Title = "White crystals", Description = "Bring me six saltpetre. Keep it away from candles.", Target = "Saltpetre", Count = 6, MinLevel = 1, RewardCopper = 2400, RewardReputation = 9, RewardMaterial = "Blackwood", RewardMaterialCount = 3 },

            // The blacksmith: metal and the undead.
            new QuestTemplate { Id = "scrap", Trader = Trader.Blacksmith, Kind = QuestKind.Deliver, Title = "Scrap for the forge", Description = "Bring me six scrap metal.", Target = "ScrapMetal", Count = 6, RewardCopper = 800, RewardReputation = 5 },
            new QuestTemplate { Id = "ingots", Trader = Trader.Blacksmith, Kind = QuestKind.Deliver, Title = "Good iron", Description = "Bring me three iron ingots.", Target = "IronIngot", Count = 3, MinLevel = 1, RewardCopper = 2500, RewardReputation = 8 },
            new QuestTemplate { Id = "hollows", Trader = Trader.Blacksmith, Kind = QuestKind.Hunt, Title = "Thin the Hollows", Description = "Put down eight Hollows.", Target = "Hollow", Count = 8, RewardCopper = 1500, RewardReputation = 6, RewardMaterial = "GraveDust", RewardMaterialCount = 4 },
            new QuestTemplate { Id = "warden", Trader = Trader.Blacksmith, Kind = QuestKind.Hunt, Title = "The Grave Warden", Description = "Kill a Grave Warden. I want to know its armour can be beaten.", Target = "GraveWarden", Needs = DeepExpedition, MinLevel = 1, RewardCopper = 6000, RewardReputation = 12, RewardMaterial = "GraveDust", RewardMaterialCount = 5 },
            new QuestTemplate { Id = "deep", Trader = Trader.Blacksmith, Kind = QuestKind.Delve, Title = "All the way down", Description = "Finish a Deep expedition: escape from its last floor.", Expedition = DeepExpedition, Count = 0, MinLevel = 2, RewardCopper = 7000, RewardReputation = 12, RewardMaterial = "Blackwood", RewardMaterialCount = 5 },

            // The armourer: leather, cloth and beasts.
            new QuestTemplate { Id = "hides", Trader = Trader.Armourer, Kind = QuestKind.Deliver, Title = "Hides for leather", Description = "Bring me three tanned hides.", Target = "TannedHide", Count = 3, RewardCopper = 1200, RewardReputation = 6 },
            new QuestTemplate { Id = "cloth", Trader = Trader.Armourer, Kind = QuestKind.Deliver, Title = "Cloth for padding", Description = "Bring me six cloth.", Target = "Cloth", Count = 6, RewardCopper = 700, RewardReputation = 5 },
            new QuestTemplate { Id = "hounds", Trader = Trader.Armourer, Kind = QuestKind.Hunt, Title = "The hounds", Description = "Kill five Tunnel Hounds.", Target = "TunnelHound", Count = 5, RewardCopper = 1800, RewardReputation = 7, RewardMaterial = "Blackwood", RewardMaterialCount = 2 },
            new QuestTemplate { Id = "brigands", Trader = Trader.Armourer, Kind = QuestKind.Hunt, Title = "Brigands", Description = "Kill four Brigands.", Target = "Brigand", Count = 4, MinLevel = 1, RewardCopper = 2500, RewardReputation = 8, RewardMaterial = "Saltpetre", RewardMaterialCount = 4 },
            new QuestTemplate { Id = "shallow", Trader = Trader.Armourer, Kind = QuestKind.Delve, Title = "A first expedition", Description = "Finish a Shallow expedition: escape from its last floor.", Expedition = ShallowExpedition, Count = 0, RewardCopper = 1500, RewardReputation = 5, RewardMaterial = "Blackwood", RewardMaterialCount = 2 },
            new QuestTemplate { Id = "abbot", Trader = Trader.Armourer, Kind = QuestKind.Hunt, Title = "The Carrion Abbot", Description = "Kill the Carrion Abbot.", Target = "CarrionAbbot", MinLevel = 2, RewardCopper = 15000, RewardReputation = 15 },
        };

        /// <summary>The merchant's two-part quest for a bigger backpack, offered from reputation level 3.</summary>
        public static readonly QuestTemplate[] Satchel =
        {
            new QuestTemplate { Id = "satchel1", Trader = Trader.Merchant, Kind = QuestKind.Retrieve, Title = "The Smuggler's Satchel (1 of 2)", Description = "A smuggler hid a chart on the second floor of a Deep expedition. Bring it to me.", Target = "SmugglersChart", Expedition = DeepExpedition, Floor = 2, MinLevel = 3, RewardCopper = 5000, RewardReputation = 10, SatchelStep = 1 },
            new QuestTemplate { Id = "satchel2", Trader = Trader.Merchant, Kind = QuestKind.Retrieve, Title = "The Smuggler's Satchel (2 of 2)", Description = "The chart marks floor 4 of an Endless descent. The satchel is in a chest there. Keep it: it adds a column to your backpack for good.", Target = "SmugglersSatchel", Expedition = EndlessExpedition, Floor = 4, MinLevel = 3, RewardReputation = 10, SatchelStep = 2 },
        };

        /// <summary>Reputation level at which each trader offers their exclusive request.</summary>
        public const int LegendaryLevel = 5;

        /// <summary>Each trader's exclusive request at level 5, paying out a Legendary item once.</summary>
        public static readonly QuestTemplate[] Legendary =
        {
            new QuestTemplate { Id = "lodestone", Trader = Trader.Merchant, Kind = QuestKind.Delve, Title = "The Prospector's Lodestone", Description = "Reach floor 6 of an Endless descent. Do that and the lodestone that guided the first expedition into the Forgotten Depths is yours.", Count = 6, Expedition = EndlessExpedition, MinLevel = LegendaryLevel, RewardItem = "Prospector'sLodestone" },
            new QuestTemplate { Id = "ashfall", Trader = Trader.Blacksmith, Kind = QuestKind.Hunt, Title = "Ashfall", Description = "Kill the Carrion Abbot twice. Then you've earned Ashfall, the cutlass I forged from the bars of his burnt chapel.", Target = "CarrionAbbot", Count = 2, MinLevel = LegendaryLevel, RewardItem = "Ashfall" },
            new QuestTemplate { Id = "penitent", Trader = Trader.Armourer, Kind = QuestKind.Hunt, Title = "The Penitent's Mail", Description = "Kill twelve Tunnel Hounds. Then the Penitent's Mail is yours: no wound has bled through it since the monks who wore it.", Target = "TunnelHound", Count = 12, MinLevel = LegendaryLevel, RewardItem = "Penitent'sMail" },
        };

        public static IEnumerable<QuestTemplate> AllTemplates => Templates.Concat(Satchel).Concat(Legendary);

        public static IEnumerable<SavedQuest> Accepted(SaveData save) => save.quests.Where(q => q.accepted);

        /// <summary>Those taken from the board, leaving out the Library's stories.</summary>
        public static IEnumerable<SavedQuest> Requests(SaveData save) => Accepted(save).Where(q => string.IsNullOrEmpty(q.story));

        public static IEnumerable<SavedQuest> Offers(SaveData save) => save.quests.Where(q => !q.accepted);

        public static SavedQuest Create(QuestTemplate t, int number) => new SavedQuest
        {
            id = $"{t.Id}-{number}",
            template = t.Id,
            kind = t.Kind,
            trader = (int)t.Trader,
            title = t.Title,
            description = t.Description,
            target = t.Target,
            count = t.Count,
            expedition = t.Expedition,
            floor = t.Floor,
            rewardCopper = t.RewardCopper,
            rewardReputation = t.RewardReputation,
            satchelStep = t.SatchelStep,
            rewardItem = t.RewardItem,
            rewardMaterial = t.RewardMaterial,
            rewardMaterialCount = t.RewardMaterialCount,
        };

        /// <summary>
        /// Posts new requests: replaces every offer not accepted with up to three new ones from the
        /// traders, none repeating an accepted quest. The next step of the satchel chain is always
        /// offered once it is unlocked.
        /// </summary>
        private static bool Met(SaveData save, Trader trader) => AreaRules.Level(save.areas, AreaRules.Of(trader)) > 0;

        /// <summary>
        /// Whether a request can be done with what this player has open (0.17.16): its trader's place is restored, and so is
        /// the portal it leads through.
        /// </summary>
        public static bool CanDo(SaveData save, QuestTemplate quest) =>
            Met(save, quest.Trader)
            && (string.IsNullOrEmpty(quest.Expedition) || ExpeditionRules.IsOpen(save.portals, quest.Expedition))
            && (string.IsNullOrEmpty(quest.Needs) || ExpeditionRules.IsOpen(save.portals, quest.Needs));

        private static bool CanDo(SaveData save, SavedQuest quest)
        {
            QuestTemplate template = AllTemplates.FirstOrDefault(t => t.Id == quest.template);
            return template == null || CanDo(save, template);
        }

        public static void Refresh(SaveData save, Random random)
        {
            save.quests.RemoveAll(q => !q.accepted);
            var taken = new HashSet<string>(Accepted(save).Select(q => q.template));

            QuestTemplate satchel = NextSatchelStep(save);
            if (satchel != null && CanDo(save, satchel) && !taken.Contains(satchel.Id))
            {
                save.quests.Add(Create(satchel, ++save.questCounter));
                taken.Add(satchel.Id);
            }

            foreach (QuestTemplate legend in Legendary)
            {
                if (CanDo(save, legend) && !taken.Contains(legend.Id) && !save.legendariesEarned.Contains(legend.Id) && ReputationRules.Level(save.reputation, legend.Trader) >= legend.MinLevel)
                {
                    save.quests.Add(Create(legend, ++save.questCounter));
                    taken.Add(legend.Id);
                }
            }

            List<QuestTemplate> pool = Templates
                .Where(t => CanDo(save, t) && !taken.Contains(t.Id) && ReputationRules.Level(save.reputation, t.Trader) >= t.MinLevel)
                .ToList();
            while (Offers(save).Count() < OffersShown && pool.Count > 0)
            {
                int pick = random.Next(pool.Count);
                save.quests.Add(Create(pool[pick], ++save.questCounter));
                pool.RemoveAt(pick);
            }

            save.boardRefreshedAt = save.expeditions;
        }

        /// <summary>True once an expedition has happened since the board was last filled, or if it offers what can't be done.</summary>
        public static bool NeedsRefresh(SaveData save) =>
            save.boardRefreshedAt != save.expeditions || !save.quests.Any() || Offers(save).Any(q => !CanDo(save, q));

        public static QuestTemplate NextSatchelStep(SaveData save)
        {
            if (ReputationRules.Level(save.reputation, Trader.Merchant) < 3 || save.satchelStep >= Satchel.Length)
            {
                return null;
            }

            return Satchel[save.satchelStep];
        }

        /// <summary>Returns null if the quest can be accepted, otherwise why not.</summary>
        public static string AcceptBlocker(SaveData save, SavedQuest quest)
        {
            if (quest == null || quest.accepted)
            {
                return "Already accepted";
            }

            return Requests(save).Count() >= MaxAccepted ? $"You can take on {MaxAccepted} at once" : null;
        }

        public static bool Accept(SaveData save, SavedQuest quest)
        {
            if (AcceptBlocker(save, quest) != null)
            {
                return false;
            }

            quest.accepted = true;
            quest.progress = 0;
            return true;
        }

        /// <summary>An enemy died during an expedition: counts towards Hunt quests for it.</summary>
        public static void RecordKill(SaveData save, string enemyId)
        {
            foreach (SavedQuest quest in Accepted(save))
            {
                if (quest.kind == QuestKind.Hunt && quest.target == enemyId)
                {
                    quest.progress = Math.Min(quest.count, quest.progress + 1);
                }
            }
        }

        /// <summary>The player reached a floor of an expedition: counts towards Delve quests to reach a floor.</summary>
        public static void RecordFloor(SaveData save, string expedition, int floor)
        {
            foreach (SavedQuest quest in Accepted(save))
            {
                if (quest.kind == QuestKind.Delve && quest.count > 0 && quest.expedition == expedition)
                {
                    quest.progress = Math.Max(quest.progress, Math.Min(quest.count, floor));
                }
            }
        }

        /// <summary>The player escaped from the last floor of an expedition.</summary>
        public static void RecordFinished(SaveData save, string expedition)
        {
            foreach (SavedQuest quest in Accepted(save))
            {
                if (quest.kind == QuestKind.Delve && quest.count == 0 && quest.expedition == expedition)
                {
                    quest.progress = 1;
                }
            }
        }

        /// <summary>Items that accepted Retrieve quests have placed in a chest on this floor of this expedition.</summary>
        public static IEnumerable<string> RetrieveItems(SaveData save, string expedition, int floor, string place = null) =>
            Accepted(save).Where(q => q.kind == QuestKind.Retrieve && (string.IsNullOrEmpty(q.place) ? q.expedition == expedition && q.floor == floor : q.place == place)).Select(q => q.target);

        public static bool HandsInItems(SavedQuest quest) =>
            quest.kind == QuestKind.Deliver || quest.kind == QuestKind.Recover || quest.kind == QuestKind.Retrieve;

        /// <summary>How many are still needed: kills, floors or items. <paramref name="owned"/> is the number of the item owned, for quests that hand items in.</summary>
        public static bool IsReady(SavedQuest quest, int owned)
        {
            if (!quest.accepted)
            {
                return false;
            }

            if (HandsInItems(quest))
            {
                return owned >= quest.count;
            }

            return quest.kind == QuestKind.Delve && quest.count == 0 ? quest.progress >= 1 : quest.progress >= quest.count;
        }

        /// <summary>How far along a quest is, 0 to 1.</summary>
        public static float Share(SavedQuest quest, int owned)
        {
            if (quest.kind == QuestKind.Delve && quest.count == 0)
            {
                return quest.progress >= 1 ? 1f : 0f;
            }

            return UnityEngine.Mathf.Clamp01((HandsInItems(quest) ? owned : quest.progress) / (float)Math.Max(1, quest.count));
        }

        public static string ProgressText(SavedQuest quest, int owned)
        {
            switch (quest.kind)
            {
                case QuestKind.Hunt: return $"{quest.progress} of {quest.count} killed";
                case QuestKind.Delve: return quest.count == 0 ? (quest.progress >= 1 ? "Done" : "Not yet") : $"Deepest floor {quest.progress} of {quest.count}";
                default: return $"You have {Math.Min(owned, quest.count)} of {quest.count}";
            }
        }

        /// <summary>
        /// Hands in a finished quest: pays its reward and reputation, advances the satchel chain, and
        /// removes it. Taking the items is up to the caller. Returns the message to show.
        /// </summary>
        public static string Complete(SaveData save, SavedQuest quest)
        {
            save.quests.Remove(quest);
            save.copper += quest.rewardCopper;
            var trader = (Trader)quest.trader;
            bool levelled = ReputationRules.Add(save.reputation, trader, quest.rewardReputation);
            save.questsCompleted++;

            var rewards = new List<string>();
            if (quest.rewardReputation > 0)
            {
                rewards.Add($"{ReputationRules.Name(trader)} reputation +{quest.rewardReputation}");
            }

            if (quest.rewardCopper > 0)
            {
                rewards.Add(Deepfall.Items.Money.Rich(quest.rewardCopper));
            }

            string message = rewards.Count > 0 ? $"{quest.title} done. {string.Join(", and ", rewards)}." : $"{quest.title} done.";
            if (!string.IsNullOrEmpty(quest.rewardItem))
            {
                if (!save.legendariesEarned.Contains(quest.template))
                {
                    save.legendariesEarned.Add(quest.template);
                }

                message += " Your reward is waiting in your stash.";
            }
            if (quest.satchelStep > 0)
            {
                save.satchelStep = Math.Max(save.satchelStep, quest.satchelStep);
                if (quest.satchelStep >= Satchel.Length)
                {
                    save.satchelColumns = 1;
                    message += " Your backpack is a column wider for good.";
                }
            }

            if (levelled)
            {
                int level = ReputationRules.Level(save.reputation, trader);
                message += $" {ReputationRules.Name(trader)} reputation is now level {level}: {ReputationRules.Unlock(trader, level)}.";
            }

            return message;
        }
    }
}

using System.Collections.Generic;
using Deepfall.Items;
using Deepfall.Persistence;
using Deepfall.Progression;
using Deepfall.UI;

namespace Deepfall.Dungeon
{
    /// <summary>What the display in play asks of the floor, and what the floor has to say (0.19.3).</summary>
    public sealed partial class DungeonRunner
    {
        public float ExtractionLeft => IsExtracting ? _extraction.Remaining : 0f;

        /// <summary>How far along the way out is, 0 to 1.</summary>
        public float ExtractionShare => IsExtracting ? _extraction.Progress : 0f;

        public string TestingKeys => $"Seed {Seed}   {_faction}\nF5 new dungeon   F6 / F7 danger   F8 raise danger now   F9 descend\nShift + F5 boss floor   Shift + F6 next faction";

        public List<string> GoalsNow() =>
            ObjectiveTracker.DungeonGoals(IsExtracting, ExtractionLeft, BossAlive, IsBossFloor, HasStairs, dangerLevel >= DungeonPopulation.MaxDanger);

        public List<string> QuestsNow() => ObjectiveTracker.QuestLines(_save, OwnedFor);

        /// <summary>The expedition's name while it is still in the dungeon, and then the place it has gone on to.</summary>
        public static string TitleOf(DungeonPlace place, string expedition) =>
            place != DungeonPlace.Dungeon ? PlaceLook.Name(place) : ExpeditionRules.Find(expedition)?.Title ?? PlaceLook.Name(place);

        /// <summary>How many of a quest's items the player carries (for the goals; the hub also counts the stash).</summary>
        public int OwnedFor(SavedQuest quest)
        {
            ItemDefinition item = catalogue != null ? catalogue.Find(quest.target) : null;
            return item != null && _inventory != null ? _inventory.CountCarried(item) : 0;
        }

        private void SayWhereThisIs(DungeonPlace place)
        {
            Notices.ForgetOld();
            string facts = $"{Descent.FloorLabel(_floor, _maxFloors)}  ·  Danger {dangerLevel}";
            Arrival.Show(TitleOf(place, _save?.expedition.expeditionName), Fortune > 0 ? $"{facts}  ·  Fortune {Fortune}" : facts, DungeonPopulation.FactionHint(_faction));
        }

        private void ShowNotice(string text) => Notices.Say(text, true);
    }
}

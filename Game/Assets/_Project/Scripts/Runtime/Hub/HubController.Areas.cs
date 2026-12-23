using Deepfall.Net;
using Deepfall.Progression;

namespace Deepfall.Hub
{
    /// <summary>The areas round the plaza: which can be used, and restoring and bettering them (0.11.2).</summary>
    public sealed partial class HubController
    {
        /// <summary>The level at which this player can use an area here and now; 0 if it is shut.</summary>
        public int AreaLevel(Area area) => HideoutShare.UsableLevel(Data.areas, area);

        /// <summary>Who the next expedition's first floor holds, by this player's progress: decided before a group sets out, so all agree.</summary>
        public int CaptiveBelow() => Deepfall.Dungeon.DungeonRunner.ChooseCaptive(Data, 1, Data.expeditions + 1, false);

        /// <summary>Why an area can't be restored or bettered yet, or null if it can.</summary>
        public string AreaBlocker(Area area) =>
            CoopSession.Active && !CoopSession.IsHost
                ? "You can only build in your own hub"
                : AreaRules.Blocker(Data, area, Purse, id => CountOwned(catalogue.Find(id)), NameOf);

        public bool TryBuildArea(Area area)
        {
            string blocker = AreaBlocker(area);
            if (blocker != null)
            {
                ShowMessage(blocker + ".");
                return false;
            }

            AreaCost cost = AreaRules.NextCost(Data.areas, area).Value;
            _save.copper -= cost.Copper;
            foreach ((string item, int count) in cost.Materials)
            {
                ConsumeOwned(catalogue.Find(item), count);
            }

            int level = ++_save.areas[(int)area];
            AfterGearWork(level == 1 ? $"The {AreaRules.Name(area)} is restored." : $"The {AreaRules.Name(area)} is now level {level}.");
            foreach (Merchant merchant in FindObjectsByType<Merchant>())
            {
                merchant.Restock();
            }

            return true;
        }

        /// <summary>Why a decoration can't be bought, or null if it can (0.11.9).</summary>
        public string DecorBlocker(DecorStyle style) => DecorRules.Blocker(Data, style, Purse, id => CountOwned(catalogue.Find(id)), NameOf);

        public bool TryBuyDecor(DecorStyle style)
        {
            string blocker = DecorBlocker(style);
            if (blocker != null)
            {
                ShowMessage(blocker + ".");
                return false;
            }

            _save.copper -= style.Cost.Copper;
            foreach ((string item, int count) in style.Cost.Materials)
            {
                ConsumeOwned(catalogue.Find(item), count);
            }

            _save.decorOwned.Add(style.Id);
            AfterGearWork($"{style.Name}: yours to use wherever it fits.");
            return true;
        }

        public void ChooseDecor(int place, int style)
        {
            if (DecorRules.Choose(_save, place, style))
            {
                SaveNow();
            }
        }

        /// <summary>Why a portal can't be mended yet, or null if it can (0.11.3).</summary>
        public string PortalBlocker(string expedition) =>
            CoopSession.Active && !CoopSession.IsHost
                ? "You can only build in your own hub"
                : ExpeditionRules.Blocker(Data, expedition, Purse, id => CountOwned(catalogue.Find(id)), NameOf);

        public bool TryRestorePortal(string expedition)
        {
            string blocker = PortalBlocker(expedition);
            if (blocker != null)
            {
                ShowMessage(blocker + ".");
                return false;
            }

            AreaCost cost = ExpeditionRules.Find(expedition).Cost.Value;
            _save.copper -= cost.Copper;
            foreach ((string item, int count) in cost.Materials)
            {
                ConsumeOwned(catalogue.Find(item), count);
            }

            _save.portals[ExpeditionRules.IndexOf(expedition)] = 1;
            AfterGearWork($"The portal to {ExpeditionRules.Find(expedition).Title.Replace("The ", "the ")} burns again.");
            return true;
        }
    }
}

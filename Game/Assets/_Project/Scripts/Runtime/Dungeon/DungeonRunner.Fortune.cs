using Deepfall.Progression;

namespace Deepfall.Dungeon
{
    public sealed partial class DungeonRunner
    {
        // ------------------------------------------------------------ Fortune: better finds the longer you dare (0.17.4)

        private bool _fortuneTold;

        /// <summary>What the group has built up on this expedition.</summary>
        public int Fortune => _save != null ? FortuneRules.Clamp(_save.expedition.fortune) : 0;

        private int RoomsFound => Map != null ? Map.FoundCount : 0;

        private int RoomsHere => Layout != null ? Layout.Rooms.Count : 0;

        private int NextFortune => FortuneRules.AfterStairs(Fortune, RoomsFound, RoomsHere);

        public string FortuneAtStairs => FortuneRules.AtStairs(Fortune, RoomsFound, RoomsHere);

        public string FortuneAtExit => FortuneRules.AtExit(Fortune);

        private string FortuneLine => FortuneRules.Line(Fortune, RoomsFound, RoomsHere, HasStairs);

        /// <summary>Says so once, when enough of the floor has been explored.</summary>
        private void StepFortune()
        {
            if (_fortuneTold || !HasStairs || RoomsHere == 0 || NextFortune <= Fortune)
            {
                return;
            }

            _fortuneTold = true;
            ShowNotice($"You know this floor well enough: taking the stairs will raise your Fortune to {NextFortune}.");
        }
    }
}

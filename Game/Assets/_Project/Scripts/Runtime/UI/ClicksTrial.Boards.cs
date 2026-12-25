using System.Collections;
using System.Linq;
using Deepfall.Hub;
using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.Persistence;
using Deepfall.Player;
using Deepfall.Progression;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Deepfall.UI
{
    /// <summary>Testing (-deepfallPart boardclicks): the hub's boards, mirror and trainer, a run's end and an altar, worked by the pretend mouse (0.19.6).</summary>
    public static partial class ClicksTrial
    {
        private static IEnumerator Type(string letters)
        {
            foreach (char letter in letters)
            {
                s_keys.MakeCurrent();
                InputSystem.QueueTextEvent(s_keys, letter);
                // The key itself goes down as well, as on a real keyboard.
                yield return Press(char.IsLetter(letter) ? Key.A + (char.ToLowerInvariant(letter) - 'a') : Key.Digit1 + (letter - '1'));
            }
        }

        public static IEnumerator RunBoards(HubController hub)
        {
            Take();
            hub.CloseResult();
            hub.CloseResult();
            SaveData save = hub.Data;
            var bag = Players.Local.GetComponent<PlayerInventory>();
            var input = Players.Local.GetComponent<PlayerInputHandler>();
            var interactor = Players.Local.GetComponent<PlayerInteractor>();
            Key use = Keyboard.current.FindKeyOnCurrentKeyboardLayout(input.InteractBindingDisplay)?.keyCode ?? Key.E;
            for (int i = 0; i < save.areas.Length; i++)
            {
                save.areas[i] = Mathf.Max(1, save.areas[i]);
            }

            yield return new WaitForSecondsRealtime(4f);

            // Quests.
            save.quests.Clear();
            QuestRules.Refresh(save, new System.Random(4));
            int offered = QuestRules.Offers(save).Count(), finished = save.questsCompleted;
            var board = UiShots.Menu<QuestBoard>();
            yield return Open(board);
            Say($"the board shows its requests ({offered})", offered > 0 && Seen("None yet.") == 1 && Seen("Accept") == offered);
            yield return ClickFirst("Accept");
            SavedQuest taken = QuestRules.Requests(save).FirstOrDefault();
            Say("a quest is taken on", taken != null && Seen("In progress") == 1 && Seen("Accept") == offered - 1);
            yield return Click("In progress");
            Say("it can't be handed in yet", save.quests.Contains(taken) && save.questsCompleted == finished);
            ItemDefinition wanted = QuestRules.HandsInItems(taken) ? hub.FindItem(taken.target) : null;
            taken.progress = taken.count;
            for (int i = 0; wanted != null && i < taken.count; i++)
            {
                bag.Backpack.TryAdd(new ItemStack(wanted, 1));
            }

            yield return new WaitForSecondsRealtime(0.5f);
            Say("the board sees that it is done", Seen("Hand in") == 1 && Seen("Completed") >= 1);
            int purse = save.copper;
            yield return Click("Hand in");
            Say("it is handed in and paid", save.questsCompleted == finished + 1 && save.copper >= purse && !save.quests.Contains(taken));
            if (hub.ShowsPopup)
            {
                hub.CloseResult();
                yield return Open(board);
            }

            yield return ClickFirst("Accept");
            taken = QuestRules.Requests(save).First();
            yield return Click("Give up");
            Say("another is given up", !QuestRules.Requests(save).Any() && Seen("None yet.") == 1);
            yield return Press(use);
            Say("the use key closes the board", !board.IsOpen && !input.MenuOpen);

            // Training.
            System.Array.Clear(save.upgrades, 0, save.upgrades.Length);
            var trainer = UiShots.Menu<Trainer>();
            save.copper = 0;
            yield return Open(trainer);
            yield return ClickFirst("Train");
            Say("nothing is taught for nothing", save.upgrades.Sum() == 0);
            save.copper = 900 * Money.CopperPerSilver;
            bag.Backpack.TryAdd(new ItemStack(hub.FindItem("AncientRelic"), 1));
            yield return new WaitForSecondsRealtime(0.5f);
            int before = save.copper;
            yield return ClickFirst("Train");
            Say($"a rank is bought ({save.upgrades.Sum()})", save.upgrades.Sum() == 1 && save.copper < before && hub.CountOwned(hub.FindItem("AncientRelic")) == 0);
            yield return Press(Key.Escape);
            Say("Escape closes it", !trainer.IsOpen && !input.MenuOpen);

            // The mirror.
            RecordsBoard[] both = Object.FindObjectsByType<RecordsBoard>();
            RecordsBoard mirror = both.First(each => each.IsMirror), records = both.First(each => !each.IsMirror);
            FigurePreview figure = interactor.GetComponentInChildren<InventoryScreen>(true).Preview;
            save.capes.Clear();
            save.capes.Add("survivor");
            save.capeWorn = string.Empty;
            yield return Open(mirror);
            string third = CharacterRules.All[2].Name;
            Vector2 row = Middle(Words(third, false).rectTransform);
            Move(row);
            yield return Settle();
            Say("pointing at someone tries them on", figure.Trying == 3 && Seen(third) == 2);
            yield return Click(row);
            Say("a click makes you them", hub.Character == 3 && Seen("Chosen") == 1);
            yield return Click("Capes");
            Say("the capes are turned to", Seen("Locked") == CapeRules.All.Count - 1 && Seen("Wear") == 1);
            yield return ClickFirst(CapeRules.Find("abbot").Name);
            Say("one not earned stays locked", hub.WornCape == null);
            yield return Click("Wear");
            Say("an earned one is worn", hub.WornCape != null && hub.WornCape.Id == "survivor" && Seen("Take off") == 1);
            yield return Click("Take off");
            Say("and taken off", hub.WornCape == null);
            save.mastery[0] = 1000000f;
            yield return Click("Mastery");
            yield return ClickFirst(MasteryRules.Name((MasteryKind)0));
            bool finish = Mastered.Shows((MasteryKind)0);
            Say("a mastered weapon offers its finish", Seen("Show the master's finish on your weapon") == 1);
            yield return Click(finish ? "On" : "Off");
            Say("which is shown or hidden", Mastered.Shows((MasteryKind)0) != finish);
            yield return Press(Key.Escape);
            Say("the mirror closes", !mirror.IsOpen && !figure.GetComponentInChildren<Camera>(true).enabled);

            yield return Open(records);
            Say("the records are read", HubRecords.Lines(save).All(line => Seen(line.label) == 1));
            yield return Press(use);

            // Playing together: a code is typed, and its letters are not keys.
            var party = UiShots.Menu<CoopBoard>();
            yield return Open(party);
            yield return new WaitForSecondsRealtime(0.7f);
            Vector3 stood = interactor.transform.position;
            yield return Click("Join");
            Say("nothing is joined without a code", Deepfall.Net.CoopSession.State == Deepfall.Net.CoopState.Offline);
            yield return Click("Their code");
            yield return Type("WEMA7");
            Say("a code is typed", Seen("WEMA7") == 1);
            Say($"its letters neither close the board nor walk ({party.IsOpen}, {InventoryScreen.AnyOpen}, {Vector3.Distance(stood, interactor.transform.position):0.00} m)",
                party.IsOpen && !InventoryScreen.AnyOpen && Vector3.Distance(stood, interactor.transform.position) < 0.05f);
            yield return Press(Key.Backspace);
            Say("a letter is taken back", Seen("WEMA") == 1);
            yield return Click("Your name");
            yield return Type("B");
            Say("a click elsewhere ends the typing", Seen("WEMA") == 1 && !PlayerInputHandler.Typing);
            yield return Click("WEMA");
            yield return Press(Key.Escape);
            Say("Escape closes it, even while typing", !party.IsOpen && !input.MenuOpen && !PlayerInputHandler.Typing);

            // The end of a run, and news.
            hub.ShowRun(UiShots.Ended(false), "News of the hub.");
            hub.ShowResult("More news", "It waited its turn.");
            yield return new WaitForSecondsRealtime(1.6f);
            Say("a run's end counts up its haul", Seen(Money.Rich(28450)) == 1 && Seen("Within reach") <= 1 && Seen("It waited its turn.") == 0);
            yield return Click("Continue");
            Say("a click goes on to what waited", hub.ShowsPopup && Seen("It waited its turn.") == 1);
            yield return Press(Key.Enter);
            Say("Enter closes that", !hub.ShowsPopup && !input.MenuOpen && !MenuPage.AnyOpen);
            hub.ShowResult("Last news", "Escape will do.");
            yield return Settle();
            yield return Press(Key.Escape);
            Say("Escape does too, and doesn't pause", !hub.ShowsPopup && !Deepfall.Core.GameClock.IsPaused);

            // An altar.
            hub.BeginExpedition(ExpeditionRules.Shallows, 1, 3);
            yield return new WaitForSecondsRealtime(7f);
            var runner = Object.FindAnyObjectByType<Deepfall.Dungeon.DungeonRunner>();
            Transform altar = runner.Altar.transform;
            Players.Local.GetComponent<PlayerMotor>().Teleport(altar.position + altar.forward * 2.4f, Quaternion.LookRotation(-altar.forward));
            input = Players.Local.GetComponent<PlayerInputHandler>();
            yield return new WaitForSecondsRealtime(0.5f);
            Blessed.Held = 0;
            runner.Altar.Open();
            yield return Settle();
            Say("the altar offers three", runner.Altar.Offer.Count == 3 && Seen("Take it") == 3 && input.MenuOpen);
            yield return Press(Key.Escape);
            Say("it can be left for later", !input.MenuOpen && Blessed.Held == 0);
            runner.Altar.Open();
            yield return Settle();
            Players.Local.Health.ApplyDamage(1f);
            yield return Settle();
            Say("a wound closes it", !input.MenuOpen && Seen("Take it") == 0);
            runner.Altar.Open();
            yield return Settle();
            Blessing second = runner.Altar.Offer[1];
            yield return Click(BlessingRules.Of(second).Name);
            Say("a click takes that blessing", BlessingRules.Has(Blessed.Held, second) && !input.MenuOpen);
            Debug.Log($"DEEPFALL: clicks: {s_good} of {s_good + s_bad} as they should be.");
        }
    }
}

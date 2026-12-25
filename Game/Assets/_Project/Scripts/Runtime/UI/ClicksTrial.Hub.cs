using System.Collections;
using System.Linq;
using Deepfall.Hub;
using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.Player;
using Deepfall.Progression;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Deepfall.UI
{
    /// <summary>Testing (-deepfallPart hubclicks): the menus of the hub's places, worked by the same pretend mouse (0.19.5).</summary>
    public static partial class ClicksTrial
    {
        private static IEnumerator Open(HubMenu menu)
        {
            var interactor = Players.Local.GetComponent<PlayerInteractor>();
            UiShots.Beside(interactor, menu);
            yield return new WaitForSecondsRealtime(0.25f);
            menu.Interact(interactor);
            yield return Settle();
        }

        /// <summary>Clicks on the highest button with these words.</summary>
        private static IEnumerator ClickFirst(string words) => Click(words, 1);

        /// <summary>A button with these words that can be seen in a list, whose other rows are scrolled out of sight.</summary>
        private static Vector2 InView(string words, RectTransform list)
        {
            var view = (RectTransform)list.parent;
            foreach (UnityEngine.UI.Text each in list.GetComponentsInChildren<UnityEngine.UI.Text>())
            {
                Vector2 at = Middle(each.rectTransform);
                // The heading of the list says the same.
                if (each.text == words && each.name != "Line" && at.y > Part(view, 0f, 0.95f).y && at.y < Part(view, 0f, 0.05f).y)
                {
                    return at;
                }
            }

            return Vector2.zero;
        }

        public static IEnumerator RunHub(HubController hub)
        {
            Take();
            hub.CloseResult();
            hub.CloseResult();
            var bag = Players.Local.GetComponent<PlayerInventory>();
            var input = Players.Local.GetComponent<PlayerInputHandler>();
            var save = hub.Data;
            void Give(string id, int count)
            {
                ItemDefinition item = hub.FindItem(id);
                for (int left = count; left > 0; left -= item.maxStack)
                {
                    bag.Backpack.TryAdd(new ItemStack(item, Mathf.Min(left, item.maxStack)));
                }
            }

            void Clear()
            {
                foreach (GridItem each in bag.Backpack.Items.ToArray())
                {
                    bag.Backpack.Remove(each);
                }
            }

            // Signs.
            Clear();
            Give("IronIngot", 4);
            Give("Blackwood", 3);
            save.copper = 200 * Money.CopperPerSilver;
            save.areas[(int)Area.Blacksmith] = 0;
            save.areaFound[(int)Area.Blacksmith] = 1;
            var sign = UiShots.Menu<AreaSign>(s => s.Area == Area.Blacksmith);
            yield return Open(sign);
            Say("a sign says what is short", Seen("1 short") == 1 && Seen("What it takes") == 1);
            yield return Click("Restore");
            Say("it can't be restored without it", save.areas[(int)Area.Blacksmith] == 0 && sign.IsOpen);
            Give("Blackwood", 1);
            save.copper += 1;
            yield return new WaitForSecondsRealtime(0.5f);
            Say("the sign follows what changes while it is open", Seen("1 short") == 0);
            int before = save.copper;
            yield return Click("Restore");
            Say("with enough, it is restored and paid for", save.areas[(int)Area.Blacksmith] == 1 && save.copper == before - 10 * Money.CopperPerSilver && hub.CountOwned(hub.FindItem("IronIngot")) == 0);
            Say("and the sign closes, to watch it open", !sign.IsOpen && !input.MenuOpen);
            yield return new WaitForSecondsRealtime(6f);

            // Benches.
            save.areas[(int)Area.Blacksmith] = 2;
            Clear();
            Give("ScrapMetal", 20);
            Give("ScrapMetal", 20);
            ItemStack held = new ItemStack(hub.FindItem("Cutlass")) { Condition = 0.5f };
            bag.Equipment.Unequip(EquipSlot.Weapon);
            bag.Equipment.Equip(held, EquipSlot.Weapon);
            ItemDefinition powder = hub.FindItem("PowderandShot"), scrap = hub.FindItem("ScrapMetal");
            var bench = UiShots.Menu<Workbench>(b => b.Trade == Trade.Blacksmith);
            yield return Open(bench);
            int had = hub.CountOwned(scrap);
            Say("the weapon in hand is on the bench", Seen("Cutlass") == 1 && Seen("50%") == 1);
            yield return Click("Repair");
            Say($"it is repaired ({held.Condition:0.00})", held.Condition > 0.99f && Seen("100%") >= 1);
            had = hub.CountOwned(scrap);
            int shots = hub.CountOwned(powder);
            RectTransform list = Top("List");
            yield return Wheel(Middle(list), -1f);
            float down = list.anchoredPosition.y;
            yield return Click(InView("Make", list));
            Say("something is made", hub.CountOwned(powder) > shots || hub.CountOwned(scrap) < had);
            Say($"and the list stays where it was ({down:0})", Mathf.Abs(Top("List").anchoredPosition.y - down) < 1f);
            yield return Press(Key.Escape);
            Say("Escape closes a bench", !bench.IsOpen && !input.MenuOpen);

            // Portals.
            save.shallowsCompleted = 1;
            save.portals[1] = 0;
            save.copper = 200 * Money.CopperPerSilver;
            Give("IronIngot", 6);
            var gate = UiShots.Menu<ExpeditionGate>(g => g.ExpeditionName == ExpeditionRules.Deep);
            yield return Open(gate);
            yield return Click("Restore the portal");
            Say("a portal is mended, and offers its dangers", save.portals[1] == 1 && gate.IsOpen && Seen("Danger 3") == 1 && Seen("Danger 4") == 1);
            Key use = Keyboard.current.FindKeyOnCurrentKeyboardLayout(input.InteractBindingDisplay)?.keyCode ?? Key.E;
            yield return Press(use);
            Say("the use key closes it", !gate.IsOpen);

            yield return Press(use);
            Say("and opens it", gate.IsOpen || MenuPage.AnyOpen);
            yield return Press(Key.Escape);

            // The Gambler.
            save.gateOpen = 1;
            save.copper = 9000 * Money.CopperPerSilver;
            Clear();
            yield return new WaitForSecondsRealtime(4f);
            var gambler = UiShots.Menu<GamblerTable>();
            yield return Open(gambler);
            before = save.copper;
            Say("three crates are for sale", Seen("Buy and open") == 3);
            yield return Click("Buy and open");
            Say("a crate is bought and opened", save.cratesTaken != 0 && save.copper < before && Seen("Buy and open") == 2 && Seen("It is in your stash.") == 1);
            UiShots.Beside(Players.Local.GetComponent<PlayerInteractor>(), sign);
            yield return new WaitForSecondsRealtime(0.3f);
            Say("walking away closes a menu", !gambler.IsOpen && !input.MenuOpen);

            // The rack.
            save.areas[(int)Area.TrophyHall] = 1;
            Give("WarHammer", 1);
            yield return new WaitForSecondsRealtime(6f);
            var rack = UiShots.Menu<WeaponRack>();
            yield return Open(rack);
            string hammer = hub.FindItem("WarHammer").displayName;
            yield return Click(hammer);
            Say("a weapon is hung", save.weaponRack[0].id == "WarHammer" && Seen("Take down") == 1);
            yield return Click("Take down");
            Say("and taken down", TrophyRules.IsFree(save.weaponRack[0]) && Seen("Free") == 1);
            yield return Press(Key.Escape);

            // Decorations.
            save.decorOwned.Clear();
            System.Array.Clear(save.decor, 0, save.decor.Length);
            Give("Blackwood", 8);
            var decor = UiShots.Menu<DecorTable>();
            yield return Open(decor);
            int well = DecorRules.PlaceOf(null, DecorKind.Centrepiece);
            yield return ClickFirst("Buy and use");
            Say("a decoration is bought and put in place", save.decorOwned.Count == 1 && save.decor.Any(style => style > 0));
            yield return ClickFirst("Use this");
            Say("and changed back for nothing", save.decor[well] == 0 && save.decorOwned.Count == 1);
            yield return Click("Smithy");
            Say("another area is chosen", Seen(DecorRules.Name(DecorKind.Rug)) == 1 && Seen(DecorRules.Name(DecorKind.Centrepiece)) == 0);
            yield return Press(Key.Escape);

            // The ring.
            save.areas[(int)Area.Training] = 1;
            yield return new WaitForSecondsRealtime(6f);
            var ring = UiShots.Menu<SparringRing>();
            yield return Open(ring);
            yield return Click("Practise");
            yield return new WaitForSecondsRealtime(0.3f);
            Say("practice begins", ring.IsOn && !ring.IsOpen);
            yield return Open(ring);
            yield return Click("End it");
            yield return new WaitForSecondsRealtime(0.3f);
            Say("and ends", !ring.IsOn && !ring.IsOpen);

            // Stories.
            save.areas[(int)Area.Library] = 3;
            save.quests.RemoveAll(quest => !string.IsNullOrEmpty(quest.story));
            System.Array.Clear(save.storyParts, 0, save.storyParts.Length);
            yield return new WaitForSecondsRealtime(6f);
            var desk = UiShots.Menu<StoryDesk>();
            yield return Open(desk);
            yield return Click(StoryRules.All[0].Title);
            yield return Click("Take this on");
            Say("a story's next part is taken on", StoryRules.Current(save, StoryRules.All[0]) != null && Seen("Take this on") == 0);
            yield return Click(StoryRules.All[1].Title);
            Say("another story is turned to", Seen(StoryRules.All[1].Steps[0].Title) == 1);
            yield return Press(Key.Escape);
            Say("no menu is left open", !input.MenuOpen && !MenuPage.AnyOpen);

            // Down.
            yield return Open(gate);
            yield return Click("Danger 4");
            yield return new WaitForSecondsRealtime(7f);
            var runner = Object.FindAnyObjectByType<Deepfall.Dungeon.DungeonRunner>();
            Say("a portal sets out at the danger chosen", runner != null && runner.DangerLevel == 4);
            Debug.Log($"DEEPFALL: clicks: {s_good} of {s_good + s_bad} as they should be.");
        }
    }
}

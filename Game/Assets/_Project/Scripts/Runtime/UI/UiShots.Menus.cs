using System.Collections;
using System.Linq;
using Deepfall.Hub;
using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.Player;
using Deepfall.Progression;
using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>-deepfallPart menus: the menus of the hub's places (0.19.5), and the fullest of them with the largest words on plain backs.</summary>
    public sealed partial class UiShots
    {
        /// <summary>Puts the player where they would stand to use one of the hub's places.</summary>
        internal static void Beside(PlayerInteractor interactor, HubMenu menu)
        {
            var motor = interactor.GetComponent<PlayerMotor>();
            Transform at = menu.transform;
            if (menu is AreaSign)
            {
                motor.Teleport(at.position + at.forward * 1.6f - Vector3.up * 1.3f, Quaternion.LookRotation(-at.forward));
            }
            else if (menu is ExpeditionGate)
            {
                motor.Teleport(at.parent.position - at.parent.forward * 2f + Vector3.up * 0.05f, Quaternion.LookRotation(at.parent.forward));
            }
            else if (menu is StationMenu)
            {
                Vector3 back = Vector3.ProjectOnPlane(-at.position, Vector3.up).normalized, before = at.position + back * 1.7f;
                motor.Teleport(new Vector3(before.x, menu.GetComponent<Collider>().bounds.min.y + 0.05f, before.z), Quaternion.LookRotation(-back));
            }
            else
            {
                StandBy(interactor, menu);
            }
        }

        internal static T Menu<T>(System.Func<T, bool> which = null) where T : HubMenu => FindObjectsByType<T>().First(menu => which == null || which(menu));

        private IEnumerator Of(HubMenu menu, string name)
        {
            var interactor = Players.Local.GetComponent<PlayerInteractor>();
            Beside(interactor, menu);
            yield return new WaitForSecondsRealtime(0.25f);
            menu.Interact(interactor);
            yield return Shot(name);
            menu.Close();
        }

        private IEnumerator MenuShots(HubController hub)
        {
            QuitOnError();
            hub.CloseResult();
            hub.CloseResult();
            var bag = Players.Local.GetComponent<PlayerInventory>();
            hub.Data.copper = 64 * Money.CopperPerSilver;
            foreach ((string id, int count) in new[] { ("IronIngot", 9), ("Blackwood", 5), ("TannedHide", 5), ("Bitterroot", 3), ("GraveDust", 6), ("Saltpetre", 2), ("EmptyBottle", 3), ("Cloth", 6), ("ScrapMetal", 20) })
            {
                ItemDefinition item = hub.FindItem(id);
                for (int left = count; left > 0; left -= item.maxStack)
                {
                    bag.Backpack.TryAdd(new ItemStack(item, Mathf.Min(left, item.maxStack)));
                }
            }

            foreach (string id in new[] { "Cutlass", "FlintlockPistol", "IronHelm", "MailShirt", "PlatedGauntlets" })
            {
                ItemDefinition item = hub.FindItem(id);
                if (item != null)
                {
                    bag.Equipment.Equip(new ItemStack(item) { Grade = item.weapon != null ? 2 : 0 }, item.equipSlot);
                }
            }

            float wear = 0.92f;
            foreach (ItemStack stack in bag.Equipment.All.ToArray())
            {
                if (stack.Definition.HasCondition)
                {
                    stack.Condition = wear;
                    wear = Mathf.Max(0f, wear - 0.31f);
                }
            }

            int[] areas = hub.Data.areas;
            hub.Data.areaFound[(int)Area.Blacksmith] = 1;
            yield return Of(Menu<AreaSign>(s => s.Area == Area.Blacksmith), "9a_sign_smithy");
            yield return Of(Menu<AreaSign>(s => s.Area == Area.Training), "9a_sign_training");
            yield return Of(Menu<AreaSign>(s => s.Area == Area.Garden), "9a_sign_garden");
            yield return Of(Menu<AreaSign>(s => s.Area == Area.Merchant), "9a_sign_merchant");
            yield return Of(Menu<ExpeditionGate>(g => g.ExpeditionName == ExpeditionRules.Shallows), "9c_gate_shallows");
            yield return Of(Menu<ExpeditionGate>(g => g.ExpeditionName == ExpeditionRules.Abyss), "9c_gate_broken");
            for (int i = 0; i < areas.Length; i++)
            {
                areas[i] = 2;
            }

            areas[(int)Area.Library] = 3;
            for (int p = 1; p < hub.Data.portals.Length; p++)
            {
                hub.Data.portals[p] = 1;
            }

            hub.Data.gateOpen = 1;
            yield return new WaitForSecondsRealtime(4f);
            yield return Menus(hub, string.Empty);

            (int size, bool plain) = (Reading.TextSize, Reading.Plain);
            Reading.Use(2, true);
            yield return Menus(hub, "_largest");
            Reading.Use(size, plain);
        }

        private IEnumerator Menus(HubController hub, string size)
        {
            int[] areas = hub.Data.areas;
            yield return Of(Menu<AreaSign>(s => s.Area == Area.Blacksmith), "9a_sign_upgrade" + size);
            yield return Of(Menu<AreaSign>(s => s.Area == Area.Library), "9a_sign_finished" + size);
            areas[(int)Area.Library] = 0;
            hub.Data.areaFound[(int)Area.Library] = 0;
            yield return Of(Menu<AreaSign>(s => s.Area == Area.Library), "9a_sign_library" + size);
            areas[(int)Area.Library] = 2;
            yield return Of(Menu<StationMenu>(s => s.Station == Station.Medical), "9b_bench_medical" + size);
            yield return Of(Menu<StationMenu>(s => s.Station == Station.Alchemy), "9b_bench_alchemy" + size);
            yield return Of(Menu<Workbench>(b => b.Trade == Trade.Blacksmith), "9b_bench_smith" + size);
            yield return Of(Menu<Workbench>(b => b.Trade == Trade.Armourer), "9b_bench_armour" + size);
            yield return Of(Menu<ExpeditionGate>(g => g.ExpeditionName == ExpeditionRules.Deep), "9c_gate_deep" + size);
            yield return Of(Menu<ExpeditionGate>(g => g.ExpeditionName == ExpeditionRules.Endless), "9c_gate_endless" + size);

            var gambler = Menu<GamblerTable>();
            hub.Data.cratesTaken = 0;
            hub.Data.copper = 900 * Money.CopperPerSilver;
            yield return Of(gambler, "9d_gambler" + size);
            hub.Data.cratesTaken = 2;
            hub.Data.copper = 3 * Money.CopperPerSilver;
            yield return Of(gambler, "9d_gambler_poor" + size);

            var rack = Menu<WeaponRack>();
            hub.Data.weaponRack[0] = new Deepfall.Persistence.SavedItem { id = "Cutlass", count = 1, condition = 0.6f, grade = 2 };
            var bag = Players.Local.GetComponent<PlayerInventory>();
            foreach (string id in new[] { "Musket", "WarHammer", "Dagger", "FlintlockPistol", "HuntingSpear", "Reaver'sCutlass" })
            {
                bag.Backpack.TryAdd(new ItemStack(hub.FindItem(id)));
            }

            yield return Of(rack, "9e_rack" + size);
            hub.Data.copper = 64 * Money.CopperPerSilver;
            var decor = Menu<DecorTable>();
            hub.Data.decorOwned.Add("everflame");
            yield return Of(decor, "9f_decor_plaza" + size);

            var ring = Menu<SparringRing>();
            hub.Data.foesBeaten = new System.Collections.Generic.List<string> { "Hollow", "Brigand", "GraveWarden", "CarrionAbbot" };
            yield return Of(ring, "9g_ring" + size);
            ring.Ask(SparringRules.Dummies);
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Of(ring, "9g_ring_on" + size);
            ring.Ask(-2);
            yield return new WaitForSecondsRealtime(0.3f);

            var desk = Menu<StoryDesk>();
            hub.Data.quests.RemoveAll(quest => !string.IsNullOrEmpty(quest.story));
            hub.Data.storyParts[1] = 0;
            hub.Data.storyParts[2] = 0;
            yield return Of(desk, "9h_story_new" + size);
            hub.Data.storyParts[1] = StoryRules.All[1].Steps.Length - 1;
            StoryRules.Begin(hub.Data, StoryRules.All[1], 3);
            desk.Show(1);
            yield return Of(desk, "9h_story_last" + size);
            hub.Data.storyParts[1] = StoryRules.All[1].Steps.Length;
            yield return Of(desk, "9h_story_told" + size);
            desk.Show(2);
            yield return Of(desk, "9h_story_locked" + size);
            desk.Show(0);
        }
    }
}

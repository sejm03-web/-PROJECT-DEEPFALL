using Deepfall.Hub;
using Deepfall.Items;
using Deepfall.Net;
using Deepfall.Progression;
using Deepfall.World;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>The medical and alchemy stations (0.10.2).</summary>
    public static partial class PlayerTestLevelBuilder
    {
        private const float StationTop = 0.86f;
        private const float BayX = HallSide - BayFar;

        private static void CreateStationItems(ItemSet set)
        {
            set.StrongPotion = Item("Strong Potion", "Twice boiled and twice strained. It burns all the way down, and then nothing hurts.", ItemCategory.Consumable, 1, 1, 2, 260, new Color(0.6f, 0.05f, 0.12f),
                d => d.healAmount = 110f);
            Price(set.StrongPotion, ItemRarity.Uncommon, 260);
        }

        private static void BuildCraftStations(Transform plaza, HubController controller, HideoutShare hideout, ItemSet i, float craftBearing, float medicalBearing, LevelMaterials m)
        {
            Transform hub = OpenArea(plaza, "Medical", Progression.Area.Medical, -1f, controller, hideout, m);
            House(hub, -1f, m.Paper, m);
            CraftStation medical = CraftBench(hub, controller, "MedicalStation", Station.Medical, 2.2f, m);
            Transform[] care = Stages(hub, medical.gameObject, hideout, Station.Medical);
            Transform cot = Corner(care[0], 2.2f), clinic = Corner(care[1], 2.2f);
            SetRecipes(medical,
                Make(1, i.Bandage, 1, 0, (i.Cloth, 2)),
                Make(2, i.HealthPotion, 1, 0, (i.Bottle, 1), (i.Bitterroot, 2)),
                Make(3, i.StrongPotion, 1, 0, (i.HealthPotion, 1), (i.Bitterroot, 3), (i.GraveDust, 1)));
            Rubble(cot, 0f, m);
            Prop(cot, "Clutter/Bowl", new Vector3(-7.2f, StationTop, 0.35f), 20f);
            Prop(cot, "Clutter/Bone", new Vector3(-7.3f, StationTop, -0.25f), 70f);

            Ornament(Box("Linen", clinic, new Vector3(-7.5f, StationTop + 0.06f, -0.40f), new Vector3(0.36f, 0.12f, 0.26f), Quaternion.Euler(0f, 8f, 0f), m.Paper));
            Ornament(Box("Linen_Top", clinic, new Vector3(-7.48f, StationTop + 0.15f, -0.39f), new Vector3(0.3f, 0.07f, 0.22f), Quaternion.Euler(0f, -6f, 0f), m.Paper));
            Prop(clinic, "Clutter/Bowl_Full", new Vector3(-7.25f, StationTop, 0.05f), 0f);
            Prop(clinic, "Clutter/Potion_Red", new Vector3(-7.62f, StationTop, 0.35f), 30f);
            Prop(clinic, "Clutter/Potion_Red", new Vector3(-7.35f, StationTop, 0.45f), 100f);
            Prop(clinic, "Clutter/Book_Open", new Vector3(-7.2f, StationTop, -0.35f), 90f);
            StationLight(clinic, new Vector3(-7f, 2.1f, 0.00f), new Color(1f, 0.86f, 0.68f));
            FurnishInfirmary(care[2], care[3], m);
            PutAway(care, Station.Medical);
            Merchant medic = TraderCounter(hub, controller, "Medic", new Vector3(-14.4f, 0f, -2.9f), new Vector3(-13.2f, 0.95f, -0.9f), m.Wood);
            ConfigureWares(medic, new (ItemDefinition item, int stock)[] { (i.Bandage, 0), (i.Cloth, 4) });
            AddWares(medic, false, (i.HealthPotion, 2, 0), (i.Bitterroot, 3, 0), (i.GraveSalt, 1, 0), (i.WolfTooth, 1, 0), (i.Bottle, 3, 0), (i.Blackwood, 2, 1), (i.HolyWater, 2, 1), (i.Charm, 1, 4), (i.CatsEye, 1, 4));
            SetTrader(medic, Trader.Medic);
            Npc(hub, "Maud the Medic", "Bandages, potions and roots", medic.GetComponent<LootContainer>(), new Vector3(-13.85f, 0f, -3.45f), 90f, m.Paper, m.Rag, m);
            SettleArea(hub.parent, -1f, medicalBearing);

            hub = OpenArea(plaza, "Crafting", Progression.Area.Crafting, -1f, controller, hideout, m);
            House(hub, -1f, m.TrainerBlue, m);

            CraftStation alchemy = CraftBench(hub, controller, "AlchemyStation", Station.Alchemy, -2.2f, m);
            Transform[] craft = Stages(hub, alchemy.gameObject, hideout, Station.Alchemy);
            Transform wreck = Corner(craft[0], -2.2f), still = Corner(craft[1], -2.2f);
            SetRecipes(alchemy,
                Make(1, i.Firebomb, 1, 0, (i.Bottle, 1), (i.Cloth, 1), (i.Saltpetre, 1)),
                Make(2, i.HolyWater, 1, 0, (i.Bottle, 1), (i.GraveDust, 2)),
                Make(2, i.SmokeBomb, 1, 0, (i.Cloth, 1), (i.Saltpetre, 2)),
                Make(3, i.Grenade, 1, 0, (i.Scrap, 2), (i.Saltpetre, 5)));
            Rubble(wreck, 0f, m);
            Prop(wreck, "Clutter/Bottle", new Vector3(-7.25f, StationTop, 0.35f), 0f);
            Prop(wreck, "Clutter/Cauldron_Small", new Vector3(-7.4f, StationTop, -0.25f), 40f);

            Prop(still, "Clutter/Cauldron_Small_Stand", new Vector3(-7.45f, StationTop, 0.00f), 90f);
            Prop(still, "Clutter/Cauldron_Small", new Vector3(-7.45f, StationTop + 0.12f, 0.00f), 90f);
            Prop(still, "Clutter/Flask", new Vector3(-7.3f, StationTop, 0.45f), 0f);
            Prop(still, "Clutter/Flask_Small", new Vector3(-7.6f, StationTop, 0.40f), 0f);
            Prop(still, "Clutter/Potion_Green", new Vector3(-7.25f, StationTop, -0.40f), 30f);
            Prop(still, "Clutter/Potion_Blue", new Vector3(-7.55f, StationTop, -0.47f), 80f);
            StationLight(still, new Vector3(-7f, 2.1f, 0.00f), new Color(0.55f, 1f, 0.6f));
            FurnishStill(craft[2], craft[3], m);
            PutAway(craft, Station.Alchemy);
            Merchant alchemist = TraderCounter(hub, controller, "Alchemist", new Vector3(-14.4f, 0f, 0.9f), new Vector3(-13.2f, 0.95f, 2.9f), m.Wood);
            ConfigureWares(alchemist, new (ItemDefinition item, int stock)[] { (i.Firebomb, 0), (i.Bottle, 5) });
            AddWares(alchemist, false, (i.Saltpetre, 4, 0), (i.GraveDust, 4, 0), (i.SmokeBomb, 2, 0), (i.HolyWater, 2, 0), (i.PowderHorn, 1, 0), (i.HealthPotion, 1, 0), (i.Grenade, 1, 1), (i.Bitterroot, 3, 1), (i.Blackwood, 2, 2), (i.Grenade, 3, 4));
            SetTrader(alchemist, Trader.Alchemist);
            Npc(hub, AreaRules.Person(Progression.Area.Crafting), "Flasks, bombs and powders", alchemist.GetComponent<LootContainer>(), new Vector3(-13.85f, 0f, 3.45f), 90f, m.Moss, m.OldWood, m);
            SettleArea(hub.parent, -1f, craftBearing);
        }

        /// <summary>Things on a bench are placed as if it stood at the hall's west wall; this is where it really is.</summary>
        private static Transform Corner(Transform stage, float z)
        {
            stage.localPosition = new Vector3(BayX, 0f, z);
            return stage;
        }

        private static CraftStation CraftBench(Transform hub, HubController controller, string name, Station station, float z, LevelMaterials m)
        {
            GameObject bench = Block(name, hub, new Vector3(BayX - 7.9f, 0f, z - 0.7f), new Vector3(BayX - 6.95f, StationTop, z + 0.7f), m.Wood);
            DressBlock(bench, "Furniture/Table_Small", new Vector3(2.86f, 0.86f, 1.43f), 90f);
            var craft = bench.AddComponent<CraftStation>();
            Assign(craft, "hub", controller);
            var made = new SerializedObject(craft);
            made.FindProperty("station").enumValueIndex = (int)station;
            made.ApplyModifiedPropertiesWithoutUndo();
            return craft;
        }

        /// <summary>Fallen boards across a bench nobody has used in years.</summary>
        private static void Rubble(Transform within, float z, LevelMaterials m)
        {
            Ornament(Box("Board_A", within, new Vector3(-7.4f, StationTop + 0.1f, z + 0.1f), new Vector3(0.18f, 0.04f, 1.5f), Quaternion.Euler(6f, 28f, 4f), m.Wood));
            Ornament(Box("Board_B", within, new Vector3(-7.5f, StationTop + 0.15f, z - 0.15f), new Vector3(0.16f, 0.04f, 1.2f), Quaternion.Euler(-9f, -40f, 0f), m.Wood));
            Ornament(Box("Board_C", within, new Vector3(-6.78f, 0.45f, z + 0.35f), new Vector3(0.04f, 1.1f, 0.16f), Quaternion.Euler(12f, 0f, 24f), m.Wood));
        }

        /// <summary>For the eye only: it never gets between the player and the bench.</summary>
        private static void Ornament(GameObject box)
        {
            Object.DestroyImmediate(box.GetComponent<Collider>());
        }

        private static void StationLight(Transform within, Vector3 at, Color colour)
        {
            Light light = CreatePointLight("StationLight", within, at, 3.5f, 1.3f);
            light.color = colour;
        }
    }
}

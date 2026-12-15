using Deepfall.Combat;
using Deepfall.Hub;
using Deepfall.Items;
using Deepfall.Progression;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Quests and reputation (milestone 3, stage 5): the quest items, the double-barrel pistol the
    /// blacksmith sells at reputation 4, and the quest board in the hub.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        private static void CreateQuestItems(ItemSet set)
        {
            set.Ledger = QuestItem("Drowned Ledger", "A waterlogged account book. The merchant wants it back.", 1, 2, new Color(0.3f, 0.4f, 0.45f));
            set.Chart = QuestItem("Smugglers Chart", "A smuggler's chart of the deep tunnels. For the merchant.", 2, 1, new Color(0.75f, 0.68f, 0.5f));
            set.Satchel = QuestItem("Smugglers Satchel", "A smuggler's satchel with hidden pockets. Hand it to the merchant to have yours altered to match.", 2, 2, new Color(0.45f, 0.32f, 0.2f));

            WeaponDefinition doubleBarrel = LoadOrCreateWeapon("DoubleBarrelPistol", w =>
            {
                ConfigurePistol(w);
                w.displayName = "Double-barrel Pistol";
                w.firearm.barrels = 2;
                w.traitDescription = "Two shots before reloading; the reload takes longer and uses two powder and shot.";
                w.firearm.reloadStages = new[]
                {
                    new ReloadStage { name = "Half-cocking both locks", duration = 0.7f },
                    new ReloadStage { name = "Pouring powder twice", duration = 1.8f },
                    new ReloadStage { name = "Ramming both balls", duration = 2f },
                    new ReloadStage { name = "Priming and cocking", duration = 1f },
                };
            });
            set.DoubleBarrel = WeaponItem("Double-barrel Pistol", "Two shots before reloading, and a longer reload. Sold by the blacksmith to trusted customers.", 2, 1, doubleBarrel, new Color(0.35f, 0.3f, 0.32f));
            LinkAmmunition(doubleBarrel, set.Powder);
            Price(set.DoubleBarrel, ItemRarity.Rare, 1300);
        }

        /// <summary>A quest item: worth nothing to a trader, so it can't be sold, and it takes up space.</summary>
        private static ItemDefinition QuestItem(string name, string description, int width, int height, Color colour)
        {
            ItemDefinition item = Item(name, description, ItemCategory.QuestItem, width, height, 1, 0, colour);
            Price(item, ItemRarity.Common, 0);
            return item;
        }

        /// <summary>The quest board: a noticeboard against the south wall, east of the start.</summary>
        private static void BuildQuestBoard(Transform hub, HubController controller, LevelMaterials m)
        {
            GameObject board = Block("QuestBoard", hub, new Vector3(3.6f, 0f, -5.9f), new Vector3(5f, 1.8f, -5.6f), m.Wood);
            var questBoard = board.AddComponent<QuestBoard>();
            Assign(questBoard, "hub", controller);
            Light light = CreatePointLight("QuestBoardLight", hub, new Vector3(4.3f, 2.4f, -4.8f), 4f, 1.4f);
            light.color = new Color(1f, 0.85f, 0.55f);
        }

        /// <summary>Which trader a counter belongs to, so its stock and prices follow that trader's reputation.</summary>
        private static void SetTrader(Merchant merchant, Trader trader)
        {
            var serialized = new SerializedObject(merchant);
            serialized.FindProperty("trader").enumValueIndex = (int)trader;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

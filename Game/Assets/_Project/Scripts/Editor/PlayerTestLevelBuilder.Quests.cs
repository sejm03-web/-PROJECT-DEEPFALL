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
                    new ReloadStage { name = "Half-cocking both locks", duration = 1.2f },
                    new ReloadStage { name = "Pouring powder twice", duration = 3f },
                    new ReloadStage { name = "Ramming both balls", duration = 3.6f },
                    new ReloadStage { name = "Priming and cocking", duration = 1.8f },
                };
            });
            set.DoubleBarrel = WeaponItem("Double-barrel Pistol", "Two shots before reloading, and a longer reload. Sold by the blacksmith to trusted customers.", 2, 1, doubleBarrel, new Color(0.35f, 0.3f, 0.32f));
            LinkAmmunition(doubleBarrel, set.Powder);
            Price(set.DoubleBarrel, ItemRarity.Rare, 1300);
        }

        /// <summary>
        /// The three Legendary rewards for reputation level 5 quests: named items with a line of history
        /// and one unusual property each. Never found or sold, only earned.
        /// </summary>
        private static void CreateLegendaries(ItemSet set)
        {
            set.Lodestone = Trinket("Prospector's Lodestone", "A lodestone in a brass cage, carried by the expedition that first mapped the Forgotten Depths. It pulls towards hidden things. Chests and crates you open hold an extra roll of loot.", AccessoryEffect.Prospector, ItemRarity.Legendary, 15000, new Color(0.55f, 0.45f, 0.3f));

            string flamePath = $"{ThrowablesFolder}/AshfallFlame.asset";
            var flame = AssetDatabase.LoadAssetAtPath<ThrowableDefinition>(flamePath);
            if (flame == null)
            {
                flame = ScriptableObject.CreateInstance<ThrowableDefinition>();
                flame.displayName = "Ashfall's flame";
                flame.fireRadius = 1f;
                flame.fireDuration = 3f;
                flame.damagePerSecond = 12f;
                AssetDatabase.CreateAsset(flame, flamePath);
            }

            WeaponDefinition ashfall = LoadOrCreateWeapon("Ashfall", w =>
            {
                ConfigureCutlass(w);
                w.displayName = "Ashfall";
                w.heavyFire = flame;
                w.traitDescription = "Legendary: heavy attacks that land set the target alight. " + w.traitDescription;
            });
            set.Ashfall = WeaponItem("Ashfall", "A cutlass forged from the iron bars of the Carrion Abbot's burnt chapel. The edge never quite cools.", 1, 3, ashfall, new Color(0.75f, 0.35f, 0.2f));
            Price(set.Ashfall, ItemRarity.Legendary, 18000);

            set.PenitentsMail = Item("Penitent's Mail", "Mail worn by the penitent monks of the old abbey, said never to have let a wound bleed through. You can't start bleeding.", ItemCategory.Armour, 2, 3, 1, 16000, new Color(0.42f, 0.4f, 0.45f), d =>
            {
                d.equipSlot = EquipSlot.Chest;
                d.protection = 0.2f;
                d.armourWeight = ArmourWeight.Medium;
                d.effect = AccessoryEffect.BleedImmunity;
            });
            Price(set.PenitentsMail, ItemRarity.Legendary, 16000);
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
            DressBlock(board, "Furniture/Shelf", new Vector3(1.99f, 2.33f, 0.57f), 0f);
            var questBoard = board.AddComponent<QuestBoard>();
            Assign(questBoard, "hub", controller);
            // Paper notes, one per quest on offer or taken, pinned in two rows on the board's face.
            var notes = new Object[8];
            for (int n = 0; n < notes.Length; n++)
            {
                float x = 3.85f + (n % 4) * 0.33f + ((n / 4) % 2) * 0.1f;
                float y = 1.35f - (n / 4) * 0.45f;
                float tilt = ((n * 37) % 11 - 5) * 1.6f;
                GameObject note = Block($"Note_{n}", hub, Vector3.zero, new Vector3(0.24f, 0.32f, 0.01f), m.Paper);
                note.transform.position = new Vector3(x, y, -5.43f);
                note.transform.rotation = Quaternion.Euler(0f, 0f, tilt);
                Object.DestroyImmediate(note.GetComponent<Collider>());
                notes[n] = note.GetComponent<Renderer>();
            }

            var pinned = board.AddComponent<QuestBoardNotes>();
            Assign(pinned, "hub", controller);
            Assign(pinned, "notes", notes);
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

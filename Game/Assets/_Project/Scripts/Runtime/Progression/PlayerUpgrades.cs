using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Items;
using Deepfall.Persistence;
using UnityEngine;

namespace Deepfall.Progression
{
    /// <summary>
    /// Applies the permanent upgrades to the player: maximum health and stamina, stamina recovery,
    /// reload speed and the sizes of the backpack and pouch. The hub and the dungeon apply them
    /// before loading what the player carries; anywhere else (such as the test level) they are read
    /// from the save when the scene starts.
    /// </summary>
    public sealed class PlayerUpgrades : MonoBehaviour
    {
        [SerializeField] private UpgradeSettings settings;
        [SerializeField] private Health health;
        [SerializeField] private Stamina stamina;
        [SerializeField] private PlayerFirearm firearm;
        [SerializeField] private PlayerInventory inventory;

        private bool _capturedBase;
        private float _baseHealth;
        private float _baseStamina;

        public UpgradeSettings Settings => settings;

        /// <summary>True once upgrades have been applied in this scene.</summary>
        public bool Applied { get; private set; }

        private void Start()
        {
            if (!Applied)
            {
                SaveData save = SaveSystem.Load();
                Apply(save.upgrades, save.satchelColumns, save.capeWorn, save.character);
            }
        }

        /// <summary>Applies upgrade ranks, plus any backpack columns from the Smuggler's Satchel quest, puts on a cape, and says who you play.</summary>
        public void Apply(int[] ranks, int extraColumns = 0, string cape = null, int character = 0)
        {
            Cape worn = CapeRules.Find(cape);
            if (!_capturedBase)
            {
                _capturedBase = true;
                _baseHealth = health.Model.Max;
                _baseStamina = stamina.Model.Max;
            }

            health.Model.SetMax(UpgradeRules.MaxHealth(settings, ranks, _baseHealth) + (worn != null ? worn.Health : 0f), fillToMax: true);
            stamina.Model.SetMax(UpgradeRules.MaxStamina(settings, ranks, _baseStamina) + (worn != null ? worn.Stamina : 0f), fillToMax: true);
            stamina.SetTrainedRegen(UpgradeRules.StaminaRecovery(settings, ranks, stamina.BaseRegen));
            inventory.WearCape(worn);
            inventory.Character = character;
            firearm.ReloadSpeed = UpgradeRules.ReloadSpeed(settings, ranks);
            PlayerThrowing.Power = UpgradeRules.ThrowingPower(settings, ranks);
            ItemStack.MoreThrown = UpgradeRules.ThrowingStack(settings, ranks);
            inventory.SetGridSizes(UpgradeRules.BackpackRows(settings, ranks, inventory.BaseBackpackSize.y), UpgradeRules.PouchSize(settings, ranks), extraColumns);
            Applied = true;
        }
    }
}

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
        private float _baseRecovery;

        public UpgradeSettings Settings => settings;

        /// <summary>True once upgrades have been applied in this scene.</summary>
        public bool Applied { get; private set; }

        private void Start()
        {
            if (!Applied)
            {
                SaveData save = SaveSystem.Load();
                Apply(save.upgrades, save.satchelColumns);
            }
        }

        /// <summary>Applies upgrade ranks, plus any backpack columns from the Smuggler's Satchel quest.</summary>
        public void Apply(int[] ranks, int extraColumns = 0)
        {
            if (!_capturedBase)
            {
                _capturedBase = true;
                _baseHealth = health.Model.Max;
                _baseStamina = stamina.Model.Max;
                _baseRecovery = stamina.Model.RegenPerSecond;
            }

            health.Model.SetMax(UpgradeRules.MaxHealth(settings, ranks, _baseHealth), fillToMax: true);
            stamina.Model.SetMax(UpgradeRules.MaxStamina(settings, ranks, _baseStamina), fillToMax: true);
            stamina.Model.RegenPerSecond = UpgradeRules.StaminaRecovery(settings, ranks, _baseRecovery);
            firearm.ReloadSpeed = UpgradeRules.ReloadSpeed(settings, ranks);
            inventory.SetGridSizes(UpgradeRules.BackpackRows(settings, ranks, inventory.BaseBackpackSize.y), UpgradeRules.PouchSize(settings, ranks), extraColumns);
            Applied = true;
        }
    }
}

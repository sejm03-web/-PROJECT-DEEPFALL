using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.Player;
using Deepfall.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Deepfall.Hub
{
    /// <summary>Which trade a workbench serves.</summary>
    public enum Trade
    {
        Blacksmith,
        Armourer,
    }

    /// <summary>
    /// The blacksmith's anvil or the armourer's bench: repairs and reinforces the weapons or armour the
    /// player has equipped (only what is worn or in hand, so the list stays short), and the blacksmith also turns scrap
    /// into powder and shot. A placeholder menu drawn with Unity's immediate-mode GUI, like the trainer.
    /// </summary>
    public sealed class Workbench : MonoBehaviour, IInteractable, IReputed
    {
        [SerializeField] private HubController hub;
        [SerializeField] private Trade trade = Trade.Blacksmith;
        [SerializeField, Min(1f)] private float reach = 3.5f;

        [Header("Blacksmith: making powder and shot")]
        [SerializeField, Deepfall.Core.Optional] private ItemDefinition craftInput;
        [SerializeField, Min(1)] private int craftInputCount = 5;
        [SerializeField, Deepfall.Core.Optional] private ItemDefinition craftOutput;
        [SerializeField, Min(1)] private int craftOutputCount = 3;

        private PlayerInputHandler _input;
        private Transform _player;
        private int _openedFrame;
        private Vector2 _scroll;
        private GUIStyle _title;
        private float _styledFor;
        private GUIStyle _text;
        private GUIStyle _button;

        public Trade Trade => trade;

        public string Standing => hub != null ? hub.ReputationStanding(HubController.TraderFor(trade)) : string.Empty;

        public int StandingLevel => hub != null ? hub.ReputationLevel(HubController.TraderFor(trade)) : 0;
        public bool IsOpen { get; private set; }

        /// <summary>Highest reinforcement level this bench will do: Masterwork needs reputation.</summary>
        public int MaxReinforcement => hub != null ? hub.MaxReinforcement(trade) : 1;

        public string GetPrompt(PlayerInteractor interactor) => trade == Trade.Blacksmith
            ? "Use the blacksmith's anvil (repair and reinforce weapons)"
            : "Use the armourer's bench (repair and reinforce armour)";

        public bool CanInteract(PlayerInteractor interactor) => !IsOpen;

        public void Interact(PlayerInteractor interactor)
        {
            _input = interactor.GetComponent<PlayerInputHandler>();
            _player = interactor.transform;
            IsOpen = true;
            _openedFrame = Time.frameCount;
            _input.MenuOpen = true;
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            _input.MenuOpen = false;
        }

        /// <summary>Weapons for the blacksmith; armour for the armourer.</summary>
        public static bool Serves(Trade trade, ItemDefinition item)
        {
            return trade == Trade.Blacksmith ? item.weapon != null : item.weapon == null && item.protection > 0f;
        }

        private void Update()
        {
            if (!IsOpen)
            {
                return;
            }

            Keyboard keyboard = Keyboard.current;
            bool escape = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
            bool far = _player == null || Vector3.Distance(_player.position, transform.position) > reach;
            if (escape || far || !_input.ControlsEnabled || !_input.MenuOpen || (_input.InteractPressedInMenu && Time.frameCount != _openedFrame))
            {
                Close();
            }
        }

        private void OnGUI()
        {
            if (!IsOpen || hub == null)
            {
                return;
            }

            if (_title == null || UiTheme.Rescaled(ref _styledFor))
            {
                _title = new GUIStyle(UiTheme.Title) { fontSize = UiTheme.FontSize(30, UiTheme.Unit), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                _text = new GUIStyle(UiTheme.Body) { fontSize = UiTheme.FontSize(17 + 2, UiTheme.Unit), richText = true, wordWrap = true };
                _button = new GUIStyle(UiTheme.Button) { fontSize = UiTheme.FontSize(16 + 1, UiTheme.Unit), wordWrap = true };
            }

            GUI.color = new Color(0f, 0f, 0f, 0.78f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float width = UiTheme.U(1000f);
            UiTheme.BeginBoard(new Rect((Screen.width - width) / 2f, Screen.height * 0.06f, width, Screen.height * 0.9f));
            GUILayout.Label(trade == Trade.Blacksmith ? "BLACKSMITH" : "ARMOURER", _title, GUILayout.Height(UiTheme.U(48f)));
            UiTheme.LayoutDivider();
            GUILayout.Label($"Purse: <b>{Money.Rich(hub.Purse)}</b>    {Standing}", _text);
            GUILayout.Label("<color=#a89f8c>Gear wears with use. Broken gear isn't lost: a broken weapon does half damage, broken armour stops nothing, a broken gun won't fire. Materials are taken from your stash first, then your backpack and pouch.</color>", _text);
            GUILayout.Space(UiTheme.U(8f));

            if (craftInput != null && craftOutput != null)
            {
                GUILayout.BeginHorizontal(UiTheme.Box);
                GUILayout.Label($"Make <b>{craftOutputCount} {craftOutput.displayName}</b> from {craftInputCount} {craftInput.displayName} (you have {hub.CountOwned(craftInput)}).", _text);
                GUI.enabled = hub.CountOwned(craftInput) >= craftInputCount;
                if (GUILayout.Button("Make", _button, GUILayout.Width(UiTheme.U(200f)), GUILayout.Height(UiTheme.U(40f))))
                {
                    GameAudio.Play2D(SoundChoice.Item(craftOutput), 0.8f);
                    hub.TryCraft(craftInput, craftInputCount, craftOutput, craftOutputCount);
                }

                GUI.enabled = true;
                GUILayout.EndHorizontal();
                GUILayout.Space(UiTheme.U(6f));
            }

            List<ItemStack> gear = hub.EquippedGear(item => Serves(trade, item));
            _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.Height(Screen.height * 0.58f));
            if (gear.Count == 0)
            {
                GUILayout.Label(trade == Trade.Blacksmith ? "You have no weapons equipped. Equip the weapon you want worked on." : "You have no armour equipped. Wear the armour you want worked on.", _text);
            }

            foreach (ItemStack stack in gear)
            {
                DrawRow(stack);
            }

            GUILayout.EndScrollView();

            GUILayout.Space(UiTheme.U(8f));
            if (GUILayout.Button("Leave (Esc)", _button, GUILayout.Height(UiTheme.U(40f))))
            {
                Close();
            }

            GUILayout.EndArea();
        }

        private void DrawRow(ItemStack stack)
        {
            ItemDefinition item = stack.Definition;
            GUILayout.BeginHorizontal(UiTheme.Box);

            string reinforced = GearRules.ReinforcementName(item, stack.Reinforced);
            string condition = stack.Broken ? "<color=#e06050>broken</color>" : $"{Mathf.RoundToInt(stack.Condition * 100f)}%";
            GUILayout.Label($"<b>{item.displayName}</b>{(reinforced != null ? $" <color=#d8c47a>({reinforced})</color>" : string.Empty)}\nCondition {condition}", _text, GUILayout.Width(UiTheme.U(360f)));

            int repairMaterials = GearRules.RepairCost(item, stack.Condition).materials;
            int repairCopper = hub.RepairCopper(stack, trade);
            string repairBlocker = Workshop.RepairBlocker(stack, hub.Purse, hub.CountOwned(item.repairMaterial), hub.RepairFactor(trade));
            string repairLabel = repairBlocker ?? $"Repair: {Money.Rich(repairCopper)}{MaterialText(item.repairMaterial, repairMaterials)}";
            GUI.enabled = repairBlocker == null;
            if (GUILayout.Button(repairLabel, _button, GUILayout.Width(UiTheme.U(300f)), GUILayout.Height(UiTheme.U(56f))))
            {
                GameAudio.Play2D(Sound.Repair, 0.8f);
                hub.TryRepair(stack, trade);
            }

            (int reinforceCopper, int reinforceMaterials) = GearRules.ReinforceCost(item, stack.Reinforced);
            string reinforceBlocker = Workshop.ReinforceBlocker(stack, MaxReinforcement, hub.Purse, hub.CountOwned(item.reinforceMaterial));
            string next = GearRules.ReinforcementName(item, stack.Reinforced + 1) ?? "Reinforce";
            string effect = item.weapon != null ? "+10% damage" : "+25% protection";
            string reinforceLabel = reinforceBlocker ?? $"{next} ({effect}): {Money.Rich(reinforceCopper)}{MaterialText(item.reinforceMaterial, reinforceMaterials)}";
            GUI.enabled = reinforceBlocker == null;
            if (GUILayout.Button(reinforceLabel, _button, GUILayout.Width(UiTheme.U(300f)), GUILayout.Height(UiTheme.U(56f))))
            {
                GameAudio.Play2D(Sound.Repair, 0.9f);
                hub.TryReinforce(stack, MaxReinforcement);
            }

            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }

        private static string MaterialText(ItemDefinition material, int count) => material != null && count > 0 ? $" and {count} {material.displayName}" : string.Empty;
    }
}

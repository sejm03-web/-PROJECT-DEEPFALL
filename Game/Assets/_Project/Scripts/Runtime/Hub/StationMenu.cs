using Deepfall.Audio;
using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.Player;
using Deepfall.Progression;
using Deepfall.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Deepfall.Hub
{
    /// <summary>
    /// The menu every station of the hideout shares (0.10.2): its level and the next one's price, and what can be made
    /// there. A placeholder drawn with Unity's immediate-mode GUI, like the trainer.
    /// </summary>
    public abstract class StationMenu : MonoBehaviour, IInteractable
    {
        [SerializeField] private HubController hub;
        [SerializeField, Min(1f)] private float reach = 3.5f;

        [Tooltip("What can be made here, some of it only once the station has been upgraded.")]
        [SerializeField] private Recipe[] recipes = new Recipe[0];

        private PlayerInputHandler _input;
        private Transform _player;
        private int _openedFrame;
        private Vector2 _scroll;
        private GUIStyle _title;
        private float _styledFor;

        protected HubController Hub => hub;
        protected GUIStyle Text { get; private set; }
        protected GUIStyle Button { get; private set; }

        public abstract Station Station { get; }
        public Recipe[] Recipes => recipes;
        public bool IsOpen { get; private set; }

        protected abstract string Title { get; }

        /// <summary>What the place is for, before the line about materials.</summary>
        protected abstract string Words { get; }

        /// <summary>Beside the purse: reputation, for those who keep one.</summary>
        protected virtual string Aside => string.Empty;

        public abstract string GetPrompt(PlayerInteractor interactor);

        /// <summary>Anything done here besides making things.</summary>
        protected virtual void DrawWork()
        {
        }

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
            if (!IsOpen || Hub == null)
            {
                return;
            }

            if (_title == null || UiTheme.Rescaled(ref _styledFor))
            {
                _title = new GUIStyle(UiTheme.Title) { fontSize = UiTheme.FontSize(30, UiTheme.Unit), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                Text = new GUIStyle(UiTheme.Body) { fontSize = UiTheme.FontSize(17 + 2, UiTheme.Unit), richText = true, wordWrap = true };
                Button = new GUIStyle(UiTheme.Button) { fontSize = UiTheme.FontSize(16 + 1, UiTheme.Unit), wordWrap = true, richText = true };
            }

            GUI.color = new Color(0f, 0f, 0f, 0.78f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float width = UiTheme.U(1000f);
            UiTheme.BeginBoard(new Rect((Screen.width - width) / 2f, Screen.height * 0.06f, width, Screen.height * 0.9f));
            GUILayout.Label(Title, _title, GUILayout.Height(UiTheme.U(48f)));
            UiTheme.LayoutDivider();
            GUILayout.Label($"Purse: <b>{Money.Rich(Hub.Purse)}</b>    {Aside}", Text);
            GUILayout.Label($"<color=#a89f8c>{Words}Materials are taken from your stash first, then your backpack and pouch.</color>", Text);
            GUILayout.Space(UiTheme.U(8f));

            if (Deepfall.Net.CoopSession.Active && !Deepfall.Net.CoopSession.IsHost)
            {
                GUILayout.Label("<color=#a89f8c>The hideout you see is your host's. The levels here are your own.</color>", Text);
            }

            DrawUpgrade();
            _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.Height(Screen.height * 0.56f));
            DrawWork();
            foreach (Recipe recipe in recipes)
            {
                DrawRecipe(recipe);
            }

            GUILayout.EndScrollView();

            GUILayout.Space(UiTheme.U(8f));
            if (GUILayout.Button("Leave (Esc)", Button, GUILayout.Height(UiTheme.U(40f))))
            {
                Close();
            }

            GUILayout.EndArea();
        }

        /// <summary>An amount needed and how many the player has, red while it is too few.</summary>
        private string Needed(ItemDefinition item, int count)
        {
            int owned = Hub.CountOwned(item);
            return $"{count} {item.displayName} <color={(owned >= count ? "#a89f8c" : "#e06050")}>(you have {owned})</color>";
        }

        /// <summary>The station's level, and what the next one takes and brings.</summary>
        private void DrawUpgrade()
        {
            int level = Hub.StationLevel(Station);
            StationCost? next = StationRules.NextCost(Hub.Data.stations, Station);
            GUILayout.BeginHorizontal(UiTheme.Box);
            string words = level > 0 ? $"<b>{StationRules.Name(Station)}, level {level} of {StationRules.MaxLevel}</b>" : $"<b>{StationRules.Name(Station)}: broken</b>";
            if (next == null)
            {
                GUILayout.Label($"{words}: fully upgraded.", Text);
                GUILayout.EndHorizontal();
                return;
            }

            string brings = string.Empty;
            foreach (Recipe recipe in recipes)
            {
                if (recipe.level == level + 1)
                {
                    brings += (brings.Length > 0 ? ", " : string.Empty) + recipe.output.displayName;
                }
            }

            string takes = Money.Rich(next.Value.Copper);
            if (Hub.Purse < next.Value.Copper)
            {
                takes += " <color=#e06050>(more than you have)</color>";
            }

            foreach ((string id, int count) in next.Value.Materials)
            {
                takes += ", " + Needed(Hub.FindItem(id), count);
            }

            GUILayout.Label($"{words}\n{(level > 0 ? $"Level {level + 1}" : "Repairing it")} lets you make: {brings}.\nTakes {takes}.", Text);
            GUI.enabled = Hub.StationBlocker(Station) == null;
            if (GUILayout.Button(level > 0 ? "Upgrade" : "Repair", Button, GUILayout.Width(UiTheme.U(160f)), GUILayout.Height(UiTheme.U(56f))))
            {
                GameAudio.Play2D(Sound.Repair, 1f);
                Hub.TryUpgradeStation(Station);
            }

            GUI.enabled = true;
            GUILayout.EndHorizontal();
            GUILayout.Space(UiTheme.U(6f));
        }

        private void DrawRecipe(Recipe recipe)
        {
            GUILayout.BeginHorizontal(UiTheme.Box);
            if (Hub.StationLevel(Station) < recipe.level)
            {
                GUILayout.Label($"<color=#b5ac98>{recipe.outputCount} {recipe.output.displayName}: {(recipe.level == 1 ? "repair the station first" : $"needs level {recipe.level}")}.</color>", Text);
                GUILayout.EndHorizontal();
                return;
            }

            int most = recipe.Times(Hub.CountOwned, Hub.Purse);
            string from = string.Empty;
            foreach (Ingredient each in recipe.ingredients)
            {
                from += (from.Length > 0 ? ", " : string.Empty) + Needed(each.item, each.count);
            }

            if (recipe.copper > 0)
            {
                from += $" and {Money.Rich(recipe.copper)}";
            }

            GUILayout.Label($"Make <b>{recipe.outputCount} {recipe.output.displayName}</b> from {from}.", Text);
            MakeButton(recipe, "Make", 1, most >= 1);
            MakeButton(recipe, "x5", 5, most >= 5);
            MakeButton(recipe, most > 1 ? $"All (x{most})" : "All", most, most > 1);
            GUILayout.EndHorizontal();
        }

        private void MakeButton(Recipe recipe, string label, int times, bool possible)
        {
            GUI.enabled = possible;
            if (GUILayout.Button(label, Button, GUILayout.Width(UiTheme.U(110f)), GUILayout.Height(UiTheme.U(40f))))
            {
                GameAudio.Play2D(SoundChoice.Item(recipe.output), 0.8f);
                Hub.TryCraft(recipe, Station, times);
            }

            GUI.enabled = true;
        }
    }
}

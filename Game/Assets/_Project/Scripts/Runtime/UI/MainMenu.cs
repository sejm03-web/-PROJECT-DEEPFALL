using System;
using System.Collections;
using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Hub;
using Deepfall.Items;
using Deepfall.Persistence;
using Deepfall.Player;
using Deepfall.Progression;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>
    /// The main menu (0.19.8), over the player's own hub as they left it: it opens once as the game starts, and again from
    /// the hub's pause menu. The hub does what is chosen (<see cref="HubController"/>). Nothing is saved while it is open.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class MainMenu : MonoBehaviour
    {
        private const float Left = 96f, FirstHigh = 104f, Step = 70f, Top = 392f;

        public const string Thanks = "Your feedback is appreciated. Enjoy the playtest!";

        private sealed class Entry
        {
            public Text Name;
            public GameObject Lit;
            public Action Act;
        }

        private static MainMenu _open;

        /// <summary>True from before it is seen until the hub is in view again.</summary>
        public static bool IsOpen => _open != null;

        private readonly List<Entry> _entries = new List<Entry>();
        private readonly UiControls _controls = new UiControls();
        private readonly List<Renderer> _hidden = new List<Renderer>();
        private HubController _hub;
        private PlayerInputHandler _input;
        private Camera _own;
        private Camera _eye;
        private Canvas _canvas;
        private RectTransform _page;
        private RectTransform _list;
        private Image _black;
        private Canvas _settingsCanvas;
        private SettingsPanel _settings;
        private bool _inSettings;
        private SaveSlotPage _slots;
        private int _on;
        private bool _leaving;

        public static MainMenu Open(HubController hub)
        {
            var menu = new GameObject("Main menu").AddComponent<MainMenu>();
            menu._hub = hub;
            _open = menu;
            MusicDirector.AtMenu = true;
            menu.Lay();
            return menu;
        }

        /// <summary>The save slots, while they are up.</summary>
        public SaveSlotPage Slots => _slots;

        private void Lay()
        {
            // The words and the dark are canvases side by side, so that one can go without the other.
            _canvas = UiKit.Layer(Part("Words"), 19);
            Image shade = UiKit.Picture(_canvas.transform, "Shade");
            shade.color = new Color(0.016f, 0.014f, 0.018f, 0.97f);
            UiKit.Stretch(shade.rectTransform);
            shade.rectTransform.anchorMax = new Vector2(0.64f, 1f);

            _page = UiKit.Page("Page", _canvas.transform);
            var title = UiKit.Rect("Title", _page).gameObject.AddComponent<RawImage>();
            title.texture = Resources.Load<Texture2D>("UI/Title");
            title.raycastTarget = false;
            // The name as the start-up forges it, with room around it for its glow (0.20.6).
            UiKit.At(title.rectTransform, 30f, 0f, title.texture.width * 0.5f, title.texture.height * 0.5f);
            UiKit.Rule(_page, 486f, 306f, 720f);

            // On the dark side: over the lit water at the right it was lost (0.19.10).
            Text thanks = UiKit.Shaded(UiKit.Words(_page, "Thanks", 20, TextAnchor.LowerLeft, UiKit.Soft));
            thanks.text = Thanks;
            UiKit.At(thanks.rectTransform, Left + 42f, 930f, 700f, 40f);
            LayList();

            // Over everything while the view changes hands.
            _black = UiKit.Fill(UiKit.Layer(Part("Dark"), 60).transform, "Black", Color.black);
            UiKit.Stretch(_black.rectTransform);
            Hold(true);
        }

        private GameObject Part(string name)
        {
            var part = new GameObject(name);
            part.transform.SetParent(transform, false);
            return part;
        }

        /// <summary>Lists what can be chosen, with the save as it now stands.</summary>
        public void LayList()
        {
            if (_list != null)
            {
                _list.gameObject.SetActive(false);
                Destroy(_list.gameObject);
            }

            _controls.Clear();
            _entries.Clear();
            _on = 0;
            _list = UiKit.At(UiKit.Rect("List", _page), Left, Top, 640f, 420f);
            SlotSummary now = SaveSystem.Summarise(SaveSystem.Slot);
            float y = 0f;
            Add(ref y, now.Empty ? "New game" : "Continue", Under(now, SaveSystem.Slot), () => Play(SaveSystem.Slot), !now.Unreadable);
            Add(ref y, "Save slots", null, ShowSlots);
            Add(ref y, "Settings", null, () => ShowSettings(SettingsPanel.Section.Sound));
            Add(ref y, "Credits", null, () => ShowSettings(SettingsPanel.Section.Credits));
            Add(ref y, "Quit", null, Quit);
            Light();
        }

        /// <summary>Whose save it is and what is in the purse, under Continue.</summary>
        public static string Under(SlotSummary slot, int number) =>
            slot.Unreadable ? "This save can't be read. Choose another slot."
            : slot.Empty ? $"Slot {number}"
            : $"{CharacterRules.All[Mathf.Clamp(slot.Character, 1, CharacterRules.All.Count) - 1].Name}  ·  Slot {number}  ·  {Money.Rich(slot.Copper)}";

        private void Add(ref float y, string words, string under, Action act, bool can = true)
        {
            float high = under != null ? FirstHigh : Step;
            RectTransform row = UiKit.At(UiKit.Rect(words, _list), 0f, y, 560f, high);
            RectTransform lit = UiKit.Stretch(UiKit.Rect("Lit", row));
            Image wash = UiKit.Picture(lit, "Shade");
            wash.color = new Color(UiTheme.Gold.r, UiTheme.Gold.g, UiTheme.Gold.b, 0.24f);
            UiKit.Stretch(wash.rectTransform);
            Image edge = UiKit.Fill(lit, "Edge", UiTheme.Gold);
            UiKit.At(edge.rectTransform, -1f, 0f, 2f, high);
            UiKit.Sign(lit, "Spark", 0f, high * 0.5f, 0.8f).color = UiTheme.Gold;
            Text name = UiKit.Shaded(UiKit.Words(row, "Name", 36, TextAnchor.MiddleLeft, UiTheme.Parchment, true));
            name.text = words;
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.At(name.rectTransform, 40f, under != null ? 10f : 0f, 500f, under != null ? 48f : high);
            if (under != null)
            {
                Text below = UiKit.Shaded(UiKit.Words(row, "Under", 22, TextAnchor.UpperLeft, UiKit.Soft));
                below.text = under;
                below.horizontalOverflow = HorizontalWrapMode.Overflow;
                UiKit.At(below.rectTransform, 42f, 60f, 500f, 34f);
            }

            int index = _entries.Count;
            _entries.Add(new Entry { Name = name, Lit = lit.gameObject, Act = can ? act : null });
            _controls.Area(row, () =>
            {
                if (can)
                {
                    act();
                }
            }, on =>
            {
                if (on)
                {
                    _on = index;
                    Light();
                }
            }, () => can);
            y += under != null ? high + 14f : high;
        }

        private void Light()
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                _entries[i].Lit.SetActive(i == _on);
                _entries[i].Name.color = _entries[i].Act == null ? UiKit.Quiet : i == _on ? UiTheme.Hex(0xf3d587) : UiTheme.Parchment;
            }
        }

        // ------------------------------------------------------------ The view

        /// <summary>Waits for everything in the hub to have started, so that nothing takes this eye for the player's own.</summary>
        private IEnumerator Start()
        {
            Hold(true);
            yield return null;
            Hold(true);
            LookOut();
            yield return Fade(1f, 0f, 1.1f);
        }

        /// <summary>Across the plaza, with the fountain and the hearth to the right of the words.</summary>
        private void LookOut()
        {
            _own = Camera.main;
            if (_own == null)
            {
                return;
            }

            _eye = new GameObject("Menu eye").AddComponent<Camera>();
            _eye.CopyFrom(_own);
            _eye.fieldOfView = 50f;
            UniversalAdditionalCameraData data = _eye.GetUniversalAdditionalCameraData(), had = _own.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = had.renderPostProcessing;
            data.antialiasing = had.antialiasing;
            data.antialiasingQuality = had.antialiasingQuality;
            data.volumeLayerMask = had.volumeLayerMask;
            // Fires near the eye burn brighter and people look towards it, as they do for the player.
            _eye.tag = "MainCamera";
            _own.tag = "Untagged";
            _own.enabled = false;
            foreach (Renderer part in _input != null ? _input.transform.root.GetComponentsInChildren<Renderer>(true) : Array.Empty<Renderer>())
            {
                if (!part.forceRenderingOff)
                {
                    part.forceRenderingOff = true;
                    _hidden.Add(part);
                }
            }

            Drift();
        }

        private void Drift()
        {
            if (_eye == null)
            {
                return;
            }

            float t = Time.unscaledTime;
            var at = new Vector3(-9f + Mathf.Sin(t * 0.11f) * 0.25f, 4.6f + Mathf.Sin(t * 0.17f) * 0.12f, 0.3f + Mathf.Sin(t * 0.083f) * 0.45f);
            _eye.transform.SetPositionAndRotation(at, Quaternion.LookRotation(new Vector3(9f, 2.1f, 2.6f) - at));
        }

        private void LookBack()
        {
            if (_own != null)
            {
                _own.tag = "MainCamera";
                _own.enabled = true;
            }

            if (_eye != null)
            {
                Destroy(_eye.gameObject);
                _eye = null;
            }

            foreach (Renderer part in _hidden)
            {
                if (part != null)
                {
                    part.forceRenderingOff = false;
                }
            }

            _hidden.Clear();
        }

        private void Hold(bool held)
        {
            if (_input == null)
            {
                _input = Players.Local != null ? Players.Local.GetComponent<PlayerInputHandler>() : null;
            }

            if (_input != null)
            {
                _input.Paused = held;
                _input.MenuOpen = held;
            }
        }

        private IEnumerator Fade(float from, float to, float takes)
        {
            _black.enabled = true;
            for (float t = 0f; t < 1f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f) / takes)
            {
                _black.color = new Color(0f, 0f, 0f, Mathf.SmoothStep(from, to, t));
                yield return null;
            }

            _black.color = new Color(0f, 0f, 0f, to);
            _black.enabled = to > 0f;
        }

        // ------------------------------------------------------------ Each frame

        private void Update()
        {
            Drift();
            if (_leaving || Opening.Playing)
            {
                return;
            }

            Keyboard keys = Keyboard.current;
            bool escape = keys != null && keys.escapeKey.wasPressedThisFrame && !ControlKeys.Settling;
            if (_inSettings)
            {
                if (escape)
                {
                    CloseSettings();
                }
                else
                {
                    _settings.Step();
                }

                return;
            }

            if (_slots != null)
            {
                if (escape)
                {
                    _slots.Back();
                }
                else
                {
                    _slots.Step();
                }

                return;
            }

            if (keys != null)
            {
                int way = (keys.downArrowKey.wasPressedThisFrame ? 1 : 0) - (keys.upArrowKey.wasPressedThisFrame ? 1 : 0);
                if (way != 0)
                {
                    _on = (_on + way + _entries.Count) % _entries.Count;
                    Light();
                    GameAudio.Play2D(Sound.UiHover, 0.25f, ignorePause: true);
                }

                if ((keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame) && _entries[_on].Act != null)
                {
                    GameAudio.Play2D(Sound.UiClick, 0.6f, ignorePause: true);
                    _entries[_on].Act();
                    return;
                }
            }

            _controls.Step();
        }

        // ------------------------------------------------------------ What can be chosen

        /// <summary>Goes on into the hub with a save, or starts a new game in an empty slot.</summary>
        public void Play(int slot)
        {
            if (!_leaving)
            {
                _leaving = true;
                _hub.ChooseSlot(slot);
            }
        }

        /// <summary>Gives the hub back to the player, then says so.</summary>
        public void Leave(Action after)
        {
            _leaving = true;
            StopAllCoroutines();
            StartCoroutine(Leaving(after));
        }

        private IEnumerator Leaving(Action after)
        {
            yield return Fade(_black.enabled ? _black.color.a : 0f, 1f, 0.35f);
            CloseSlots();
            LookBack();
            MusicDirector.AtMenu = false;
            _canvas.enabled = false;
            yield return null;
            // The hub counts as open from here: news and hints may show as the dark lifts.
            _open = null;
            Hold(false);
            after?.Invoke();
            yield return Fade(1f, 0f, 0.5f);
            Destroy(gameObject);
        }

        public void ShowSlots()
        {
            if (_slots == null)
            {
                _slots = new SaveSlotPage(Play, slot =>
                {
                    _hub.DeleteSlot(slot);
                    LayList();
                }, CloseSlots);
                _canvas.enabled = false;
            }
        }

        private void CloseSlots()
        {
            _slots?.Destroy();
            _slots = null;
            _canvas.enabled = true;
        }

        public void ShowSettings(SettingsPanel.Section section)
        {
            if (_settings == null)
            {
                _settingsCanvas = UiKit.Layer(new GameObject("Menu settings"), 21);
                UiKit.Dim(_settingsCanvas.transform, 0.93f);
                PlayerLook look = Players.Local != null ? Players.Local.GetComponentInChildren<PlayerLook>(true) : null;
                _settings = new SettingsPanel(UiKit.Page("Page", _settingsCanvas.transform), look, _own, "Back", CloseSettings);
            }

            _settingsCanvas.enabled = true;
            _canvas.enabled = false;
            _inSettings = true;
            _settings.Show(true);
            _settings.Turn(section);
        }

        public void CloseSettings()
        {
            _settings.Leave();
            _settings.Show(false);
            _settingsCanvas.enabled = false;
            _canvas.enabled = true;
            _inSettings = false;
            GameSettings.Save();
        }

        private static void Quit()
        {
            GameSettings.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnDestroy()
        {
            if (_open == this)
            {
                _open = null;
            }

            MusicDirector.AtMenu = false;
            _slots?.Destroy();
            if (_settingsCanvas != null)
            {
                Destroy(_settingsCanvas.gameObject);
            }

            LookBack();
        }
    }
}

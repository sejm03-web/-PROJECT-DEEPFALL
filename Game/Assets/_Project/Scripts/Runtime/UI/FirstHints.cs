using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Dungeon;
using Deepfall.Enemies;
using Deepfall.Hub;
using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.Net;
using Deepfall.Player;
using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>
    /// A single line the first time something matters (0.13.5): once for each save, one at a time, and never in a fight
    /// unless it helps there. Each player in a group has their own. Can be turned off in the settings.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class FirstHints : MonoBehaviour
    {
        private const float LookEvery = 0.3f, Shown = 8f, Between = 5f, Fade = 0.5f, SeenFrom = 9f;

        private static FirstHints _current;

        private PlayerPresence _player;
        private PlayerInteractor _interactor;
        private PlayerInventory _inventory;
        private PlayerFirearm _firearm;
        private Stamina _stamina;
        private Bleeding _wounds;
        private HubController _hub;
        private DungeonRunner _runner;
        private Captive[] _captives;
        private DangerShrine[] _shrines;
        private Stairwell[] _stairs;
        private ExitPoint[] _exits;
        private ShieldGuard[] _shields;
        private float _here;
        private float _look;
        private float _gather;
        private float _since = 100f;
        private string _words;
        private Canvas _canvas;
        private CanvasGroup _group;
        private RectTransform _slip;
        private UnityEngine.UI.Text _text;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            _current = new GameObject("FirstHints").AddComponent<FirstHints>();
            DontDestroyOnLoad(_current.gameObject);
        }

        private void Awake()
        {
            _canvas = UiKit.Layer(gameObject, UiKit.InPlay);
            _slip = UiKit.Slip(transform, "Hint", 0.86f);
            _slip.anchorMin = _slip.anchorMax = _slip.pivot = new Vector2(0.5f, 1f);
            _slip.anchoredPosition = new Vector2(0f, -210f);
            _group = _slip.gameObject.AddComponent<CanvasGroup>();
            _text = UiKit.Words(_slip, "Words", 22, TextAnchor.MiddleCenter, UiKit.Bright);
            _canvas.enabled = false;
        }

        /// <summary>For pictures: shows one now, seen or not.</summary>
        public static void Show(FirstHint hint)
        {
            _current._words = HintRules.Words(hint, ControlKeys.Name);
            _current._since = 0f;
        }

        private void Update()
        {
            // One already up waits for a new floor's title or a banner to go, rather than lie across it.
            _since += (Arrival.Showing || Moments.Bannered) && _since < Shown ? 0f : Time.deltaTime;
            Draw();
            if (_player == null)
            {
                Meet();
                return;
            }

            _here += Time.deltaTime;
            _look -= Time.deltaTime;
            if (_look > 0f || _here < 3f || Arrival.Showing || Moments.Bannered || _since < Shown + Between || !GameSettings.Hints || Cursor.lockState != CursorLockMode.Locked)
            {
                return;
            }

            _look = LookEvery;
            List<string> seen = _hub != null ? _hub.Records?.hintsSeen : _runner != null ? _runner.Records?.hintsSeen : null;
            if (seen == null)
            {
                return;
            }

            if (Time.time > _gather)
            {
                // Things come and go as floors are built, but slowly.
                _gather = Time.time + 4f;
                Gather();
            }

            FirstHint? next = HintRules.Pick(seen, Due, MusicDirector.Now != Intensity.None);
            if (next != null)
            {
                seen.Add(next.Value.ToString());
                Show(next.Value);
                Debug.Log($"DEEPFALL: first hint: {next.Value}.");
            }
        }

        private void Meet()
        {
            _player = Players.Local;
            if (_player == null)
            {
                return;
            }

            _interactor = _player.GetComponentInChildren<PlayerInteractor>();
            _inventory = _player.GetComponentInChildren<PlayerInventory>();
            _firearm = _player.GetComponentInChildren<PlayerFirearm>();
            _stamina = _player.GetComponentInChildren<Stamina>();
            _wounds = _player.GetComponentInChildren<Bleeding>();
            _hub = FindAnyObjectByType<HubController>();
            _runner = FindAnyObjectByType<DungeonRunner>();
            _here = 0f;
            _gather = 0f;
            _since = 100f;
        }

        private void Gather()
        {
            if (_runner != null)
            {
                _captives = FindObjectsByType<Captive>();
                _shrines = FindObjectsByType<DangerShrine>();
                _stairs = FindObjectsByType<Stairwell>();
                _exits = FindObjectsByType<ExitPoint>();
                _shields = FindObjectsByType<ShieldGuard>();
            }
        }

        private bool Due(FirstHint hint)
        {
            if (!_player.IsAlive)
            {
                return false;
            }

            switch (hint)
            {
                case FirstHint.Bleeding: return _wounds != null && _wounds.IsBleeding;
                case FirstHint.EmptyGun: return _runner != null && _firearm != null && _firearm.Active && !_firearm.IsLoaded && !_firearm.IsReloading && _firearm.AmmunitionCarried > 0;
                case FirstHint.Winded: return _stamina != null && _stamina.Model.IsExhausted;
                case FirstHint.Shield: return Facing(_shields, each => each.Held && each.Raised);
                case FirstHint.Captive: return Facing(_captives, each => !each.IsFree);
                case FirstHint.Shrine: return Facing(_shrines, each => !each.IsSpent);
                case FirstHint.Stairs: return _runner != null && _runner.CanDescend && Facing(_stairs, each => true);
                case FirstHint.Exit: return _runner != null && !_runner.IsExtracting && !_runner.BossAlive && Facing(_exits, each => true);
                case FirstHint.Search: return _runner != null && _interactor != null && _interactor.CurrentTarget is LootContainer;
                case FirstHint.Grade: return Carries(stack => stack.Grade > Grades.Plain);
                case FirstHint.Worn: return _hub != null && Wears(stack => stack.Condition < 0.35f);
                case FirstHint.Spoils: return _hub != null && _hub.Records.rewards.Count > 0;
                case FirstHint.Ruin: return _hub != null && _interactor != null && _interactor.CurrentTarget is AreaSign;
                case FirstHint.SetOut: return _hub != null && _here > 6f;
                default: return false;
            }
        }

        /// <summary>Whether one of these is close by and in plain sight: a hint must never tell of something behind a wall.</summary>
        private bool Facing<T>(T[] things, System.Predicate<T> wanted) where T : MonoBehaviour
        {
            Camera view = Camera.main;
            if (things == null || view == null)
            {
                return false;
            }

            Vector3 eye = view.transform.position;
            foreach (T each in things)
            {
                if (each == null || !each.isActiveAndEnabled || !wanted(each))
                {
                    continue;
                }

                Vector3 at = each.transform.position + Vector3.up;
                Vector3 way = at - eye;
                if (way.sqrMagnitude < SeenFrom * SeenFrom && Vector3.Dot(way.normalized, view.transform.forward) > 0.8f
                    && EnemyPerception.HasLineOfSight(eye, at, _player.transform, each.transform))
                {
                    return true;
                }
            }

            return false;
        }

        private bool Carries(System.Predicate<ItemStack> wanted)
        {
            if (_inventory == null)
            {
                return false;
            }

            foreach (GridItem item in _inventory.Backpack.Items)
            {
                if (wanted(item.Stack))
                {
                    return true;
                }
            }

            return Wears(wanted);
        }

        private bool Wears(System.Predicate<ItemStack> wanted)
        {
            foreach (EquipSlot slot in Equipment.Slots)
            {
                ItemStack worn = _inventory != null ? _inventory.Equipment.Get(slot) : null;
                if (worn != null && wanted(worn))
                {
                    return true;
                }
            }

            return false;
        }

        private int _sizedFor;

        private void Draw()
        {
            bool shown = _since < Shown && !string.IsNullOrEmpty(_words) && _player != null && Screens.Playing && !Arrival.Showing && !Moments.Bannered;
            _canvas.enabled = shown;
            if (!shown)
            {
                return;
            }

            _group.alpha = Mathf.Clamp01(Mathf.Min(_since, Shown - _since) / Fade);
            if (_text.text != _words || _sizedFor != Reading.Version)
            {
                // As wide as its words, up to a line that is still easy to read, and then on to the next.
                // It never reaches as far as the goals at the left.
                const float most = 760f;
                _text.text = _words;
                _sizedFor = Reading.Version;
                _text.rectTransform.sizeDelta = new Vector2(most, 40f);
                float wide = Mathf.Min(most, _text.preferredWidth + 2f);
                _text.rectTransform.sizeDelta = new Vector2(wide, 40f);
                float high = _text.preferredHeight;
                _slip.sizeDelta = new Vector2(wide + 60f, high + 24f);
                UiKit.At(_text.rectTransform, 30f, 12f, wide, high);
            }
        }
    }
}

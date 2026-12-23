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
        private GUIStyle _text;
        private float _styledFor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            _current = new GameObject("FirstHints").AddComponent<FirstHints>();
            DontDestroyOnLoad(_current.gameObject);
        }

        /// <summary>For pictures: shows one now, seen or not.</summary>
        public static void Show(FirstHint hint)
        {
            _current._words = HintRules.Words(hint, ControlKeys.Name);
            _current._since = 0f;
        }

        private void Update()
        {
            _since += Time.deltaTime;
            if (_player == null)
            {
                Meet();
                return;
            }

            _here += Time.deltaTime;
            _look -= Time.deltaTime;
            if (_look > 0f || _here < 3f || _since < Shown + Between || !GameSettings.Hints || Cursor.lockState != CursorLockMode.Locked)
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
            if (hint == FirstHint.Down)
            {
                return PlayerDowned.Local != null && PlayerDowned.Local.IsDown;
            }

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

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || _since > Shown || string.IsNullOrEmpty(_words) || _player == null || Cursor.lockState != CursorLockMode.Locked)
            {
                return;
            }

            if (_text == null || UiTheme.Rescaled(ref _styledFor))
            {
                _text = UiTheme.Variant(UiTheme.Number, 21, Color.white, TextAnchor.MiddleCenter);
            }

            Color old = UiTheme.Strength(Mathf.Clamp01(Mathf.Min(_since, Shown - _since) / Fade));
            float width = Mathf.Min(_text.CalcSize(new GUIContent(_words)).x + UiTheme.U(56f), Screen.width * 0.9f), height = UiTheme.U(46f);
            var rect = new Rect((Screen.width - width) * 0.5f, Screen.height * 0.23f, width, height);
            UiTheme.SoftFill(rect, new Color(0.03f, 0.035f, 0.04f, 0.72f));
            Color ink = GUI.color;
            GUI.color = new Color(UiTheme.Parchment.r, UiTheme.Parchment.g, UiTheme.Parchment.b, ink.a);
            GUI.Label(rect, _words, _text);
            GUI.color = old;
        }
    }
}

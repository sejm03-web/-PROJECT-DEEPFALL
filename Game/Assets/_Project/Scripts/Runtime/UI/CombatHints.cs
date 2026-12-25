using System.Collections.Generic;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>
    /// Help in the thick of a fight (0.7.1): a reload bar in the middle of the screen, step by step, with the time left;
    /// a pulsing reminder when the gun in hand is empty; and a drop of blood over every enemy that is bleeding.
    /// </summary>
    public sealed class CombatHints : MonoBehaviour
    {
        private const float MarkRange = 16f;
        private static readonly Color Blood = new Color(0.78f, 0.08f, 0.06f);

        private readonly HashSet<Bleeding> _noted = new HashSet<Bleeding>();
        private PlayerPresence _player;
        private PlayerFirearm _firearm;
        private Deepfall.Items.PlayerInventory _inventory;
        private readonly List<Image> _drops = new List<Image>();
        private readonly List<Image> _ticks = new List<Image>();
        private Canvas _canvas;
        private Work _loading;
        private Work _mending;
        private KeySign _reload;
        private RectTransform _reminder;
        private CanvasGroup _reminderGroup;
        private Text _none;
        private Sprite _drop;
        private ReloadStage[] _ticked;

        /// <summary>A task under way: what it is and how long is left, over a bar.</summary>
        private sealed class Work
        {
            public readonly float Wide;
            public readonly RectTransform Rect;
            public readonly Text Words;
            public readonly UiBar Bar;

            public Work(Transform parent, string name, float wide, Color colour)
            {
                Wide = wide;
                Rect = UiKit.Rect(name, parent);
                Rect.sizeDelta = new Vector2(600f, 54f);
                UiKit.At(UiKit.Plate(Rect).rectTransform, (600f - Wide) * 0.5f - 24f, -4f, Wide + 48f, 62f);
                Words = UiKit.Shaded(UiKit.Words(Rect, "Words", 21, TextAnchor.MiddleCenter, UiKit.Bright));
                Words.horizontalOverflow = HorizontalWrapMode.Overflow;
                UiKit.At(Words.rectTransform, 0f, 0f, 600f, 30f);
                Bar = new UiBar(Rect, "Bar", Wide, 14, colour);
                UiKit.At(Bar.Rect, (600f - Wide) * 0.5f, 34f, Wide, 14f);
            }

            /// <summary>Stands it with its top this far below the middle of the screen, and this far across.</summary>
            public void Stand(float across, float below)
            {
                Rect.anchorMin = Rect.anchorMax = new Vector2(0.5f, 0.5f);
                Rect.pivot = new Vector2(0.5f, 1f);
                Rect.anchoredPosition = new Vector2(across, -below);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var hints = new GameObject("CombatHints");
            hints.AddComponent<CombatHints>();
            DontDestroyOnLoad(hints);
        }

        private void Awake()
        {
            // Over the character screen too, for gear can be mended there.
            _canvas = UiKit.Layer(gameObject, 25);
            _loading = new Work(transform, "Loading", 340f, UiTheme.Hex(0xe3b957));
            _loading.Stand(0f, 122f);
            _mending = new Work(transform, "Mending", 290f, UiTheme.Hex(0xe3b957));
            _reminder = UiKit.Slip(transform, "Reminder", 0.8f);
            _reminder.anchorMin = _reminder.anchorMax = new Vector2(0.5f, 0.5f);
            _reminder.pivot = new Vector2(0.5f, 1f);
            _reminder.anchoredPosition = new Vector2(0f, -122f);
            _reminderGroup = _reminder.gameObject.AddComponent<CanvasGroup>();
            _reload = new KeySign(_reminder, 22);
            _none = UiKit.Words(_reminder, "None", 22, TextAnchor.MiddleCenter, UiTheme.Hex(0xf0906a));
            _none.text = "No powder and shot";
            UiKit.Stretch(_none.rectTransform);
            Hide();
        }

        private void Hide()
        {
            Show(_loading.Rect, false);
            Show(_mending.Rect, false);
            Show(_reminder, false);
        }

        private static void Show(RectTransform rect, bool shown)
        {
            if (rect.gameObject.activeSelf != shown)
            {
                rect.gameObject.SetActive(shown);
            }
        }

        /// <summary>Seconds of loading left at this speed.</summary>
        public static float SecondsLeft(ReloadStage[] stages, int stage, float progress, float speed)
        {
            float left = 0f;
            for (int i = stage; i < stages.Length; i++)
            {
                left += stages[i].duration * (i == stage ? 1f - progress : 1f);
            }

            return left / Mathf.Max(0.01f, speed);
        }

        private void Update()
        {
            if (_player == null)
            {
                _player = Players.Local;
                _firearm = _player != null ? _player.GetComponentInChildren<PlayerFirearm>() : null;
                _inventory = _player != null ? _player.GetComponentInChildren<Deepfall.Items.PlayerInventory>() : null;
                PlayerCombat combat = _player != null ? _player.GetComponentInChildren<PlayerCombat>() : null;
                if (combat != null)
                {
                    combat.Countered += () => HitFeedback.ShowWord(
                        combat.transform.position + Vector3.up * 1.75f + combat.transform.forward * 1.2f, "Counter", UiTheme.Gold);
                    combat.Backstabbed += () => HitFeedback.ShowWord(
                        combat.transform.position + Vector3.up * 1.75f + combat.transform.forward * 1.2f, "Backstab", UiTheme.Gold);
                }
            }

            _noted.RemoveWhere(each => each == null || !each.IsBleeding);
            foreach (Bleeding each in Bleeding.Open)
            {
                // Said once as the wound opens; the mark stays for as long as it bleeds.
                if (!Players.IsPlayer(each.gameObject) && _noted.Add(each) && Near(each))
                {
                    HitFeedback.ShowWord(each.transform.position + Vector3.up * 1.7f, "Bleeding", Blood);
                }
            }
        }

        private bool Near(Bleeding each) =>
            _player != null && (each.transform.position - _player.transform.position).sqrMagnitude < MarkRange * MarkRange;

        private void LateUpdate()
        {
            bool playing = Screens.Playing, alive = _player != null && _player.IsAlive;
            bool mending = alive && _inventory != null && _inventory.IsMending && (playing || InventoryScreen.PackOpen);
            bool fighting = alive && playing;
            Hide();
            int drops = fighting ? DrawWounds() : 0;
            for (int i = drops; i < _drops.Count; i++)
            {
                Show(_drops[i].rectTransform, false);
            }

            if (mending)
            {
                DrawMending();
            }

            if (fighting && _firearm != null && _firearm.Active)
            {
                DrawLoading();
            }

            _canvas.enabled = fighting || mending;
        }

        /// <summary>The work on a worn piece, under the middle of the view, or at the foot of the inventory between the hotbar and the purse.</summary>
        private void DrawMending()
        {
            Show(_mending.Rect, true);
            _mending.Stand(InventoryScreen.PackOpen ? 364f : 0f, InventoryScreen.PackOpen ? 402f : 184f);
            _mending.Words.text = $"Mending {_inventory.MendingPiece.displayName}   {_inventory.MendingLeft:0.0} s";
            _mending.Bar.Share(_inventory.MendingProgress);
        }

        private void DrawLoading()
        {
            // With a pair, one shot left is no cause for alarm: only the reload itself is shown.
            if (_firearm.IsLoaded || (_firearm.Paired && _firearm.Rounds > 0 && !_firearm.IsReloading))
            {
                return;
            }

            ReloadStage[] stages = _firearm.Settings.reloadStages;
            if (!_firearm.IsReloading)
            {
                Remind(_firearm.AmmunitionCarried > 0 || _firearm.Reload.InProgress, stages.Length);
                return;
            }

            float total = 0f, behind = 0f;
            int now = _firearm.Reload.Stage;
            float progress = _firearm.Reload.StageProgress;
            for (int i = 0; i < stages.Length; i++)
            {
                total += stages[i].duration;
                behind += i < now ? stages[i].duration : i == now ? stages[i].duration * progress : 0f;
            }

            string name = now < stages.Length ? stages[now].name : "Loaded";
            if (_firearm.Paired)
            {
                name = (_firearm.LoadingLeft ? "Left pistol: " : "Right pistol: ") + name.ToLowerInvariant();
            }

            Show(_loading.Rect, true);
            _loading.Words.text = $"{name}   {SecondsLeft(stages, now, progress, _firearm.ReloadPace):0.0} s";
            _loading.Bar.Share(total > 0f ? behind / total : 1f);
            Tick(stages, total);
        }

        /// <summary>The key to load the gun with, coming and going, or that there is nothing to load it with.</summary>
        private void Remind(bool possible, int steps)
        {
            Show(_reminder, true);
            Show(_none.rectTransform, !possible);
            _reload.Show(possible);
            if (possible)
            {
                string done = _firearm.Reload.InProgress ? $"  <color=#b3a99e>{_firearm.Reload.Stage} of {steps} done</color>" : string.Empty;
                _reload.Say(ControlKeys.Name("Reload"), $"<color=#f0906a>Reload</color>{done}");
                _reload.At(24f, 8f);
            }

            _reminder.sizeDelta = possible ? new Vector2(_reload.Wide + 48f, _reload.High + 16f) : new Vector2(_none.preferredWidth + 60f, Reading.Of(22) + 22f);
            _reminderGroup.alpha = possible ? 0.78f + 0.22f * Mathf.Sin(Time.time * 6f) : 0.9f;
        }

        /// <summary>A mark across the bar where each step of the loading ends and the next begins.</summary>
        private void Tick(ReloadStage[] stages, float total)
        {
            if (stages == _ticked)
            {
                return;
            }

            _ticked = stages;
            foreach (Image tick in _ticks)
            {
                Destroy(tick.gameObject);
            }

            _ticks.Clear();
            float at = 0f;
            for (int i = 0; i < stages.Length - 1; i++)
            {
                at += stages[i].duration / Mathf.Max(0.01f, total) * _loading.Wide;
                Image tick = UiKit.Fill(_loading.Bar.Rect, "Tick", new Color(0.02f, 0.018f, 0.022f, 0.95f));
                UiKit.At(tick.rectTransform, Mathf.Round(at) - 1f, 0f, 2f, 14f);
                _ticks.Add(tick);
            }
        }

        /// <summary>A drop over each enemy that bleeds, in plain sight. Returns how many.</summary>
        private int DrawWounds()
        {
            Camera view = Camera.main;
            int used = 0;
            if (view == null)
            {
                return used;
            }

            foreach (Bleeding each in Bleeding.Open)
            {
                if (each == null || Players.IsPlayer(each.gameObject) || !Near(each))
                {
                    continue;
                }

                Vector3 above = each.transform.position + Vector3.up * HeightOf(each);
                Vector3 at = view.WorldToScreenPoint(above + Vector3.up * 0.3f);
                if (at.z <= 0f || !EnemyPerception.HasLineOfSight(view.transform.position, above, _player.transform, each.transform))
                {
                    continue;
                }

                if (used == _drops.Count)
                {
                    Image made = UiKit.Fill(transform, "Drop", Color.white);
                    made.sprite = Drop();
                    made.rectTransform.pivot = new Vector2(0.5f, 0f);
                    _drops.Add(made);
                }

                Image drop = _drops[used++];
                Show(drop.rectTransform, true);
                drop.rectTransform.sizeDelta = Vector2.one * (Mathf.Lerp(32f, 20f, at.z / MarkRange) * (1f + 0.1f * Mathf.Sin(Time.time * 5f)));
                drop.rectTransform.position = new Vector3(at.x, at.y, 0f);
            }

            return used;
        }

        private static float HeightOf(Bleeding each)
        {
            Collider body = each.GetComponent<Collider>();
            return body != null && body.enabled ? body.bounds.max.y - each.transform.position.y : 1.6f;
        }

        /// <summary>A drop with a dark rim: round below, coming to a point above.</summary>
        private Sprite Drop()
        {
            if (_drop != null)
            {
                return _drop;
            }

            const int size = 64;
            var picture = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float up = y / (float)size, across = Mathf.Abs(x - 31.5f) / size;
                    float inner = Solid((up - 0.06f) / 0.86f, across / 0.86f, size), rim = Solid(up, across, size) * 0.75f;
                    Color colour = Color.Lerp(new Color(0.04f, 0.01f, 0.01f), Blood, inner);
                    colour.a = Mathf.Max(inner, rim);
                    picture.SetPixel(x, y, colour);
                }
            }

            picture.Apply();
            _drop = Sprite.Create(picture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0f));
            return _drop;
        }

        private static float Solid(float up, float across, int size)
        {
            if (up < 0f || up > 1f)
            {
                return 0f;
            }

            float half = up < 0.35f ? Mathf.Sqrt(Mathf.Max(0f, 0.1089f - (up - 0.35f) * (up - 0.35f))) : 0.33f * Mathf.Pow(1f - (up - 0.35f) / 0.65f, 1.35f);
            return half > 0.004f ? Mathf.Clamp01((half - across) * size * 0.7f + 0.5f) : 0f;
        }
    }
}

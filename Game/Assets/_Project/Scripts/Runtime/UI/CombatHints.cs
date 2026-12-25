using System.Collections.Generic;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Player;
using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>
    /// Help in the thick of a fight (0.7.1): a reload bar in the middle of the screen, step by step, with the time left;
    /// a flashing reminder when the gun in hand is empty; and a drop of blood over every enemy that is bleeding.
    /// </summary>
    public sealed class CombatHints : MonoBehaviour
    {
        private const float MarkRange = 16f;
        private static readonly Color Blood = new Color(0.78f, 0.08f, 0.06f);

        private readonly HashSet<Bleeding> _noted = new HashSet<Bleeding>();
        private PlayerPresence _player;
        private PlayerFirearm _firearm;
        private Deepfall.Items.PlayerInventory _inventory;
        private GUIStyle _text;
        private float _styledFor;
        private Texture2D _drop;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var hints = new GameObject("CombatHints");
            hints.AddComponent<CombatHints>();
            DontDestroyOnLoad(hints);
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

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || _player == null || !_player.IsAlive)
            {
                return;
            }

            if (_text == null || UiTheme.Rescaled(ref _styledFor))
            {
                _text = UiTheme.Variant(UiTheme.Number, 22, Color.white, TextAnchor.MiddleCenter);
                _text.richText = true;
            }

            if (_inventory != null && _inventory.IsMending)
            {
                DrawMending();
            }

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                GUI.color = Color.white;
                return;
            }

            DrawWounds();
            if (_firearm != null && _firearm.Active)
            {
                DrawLoading();
            }

            GUI.color = Color.white;
        }

        /// <summary>The work on a worn piece, under the middle of the view, or along the top with the inventory open.</summary>
        private void DrawMending()
        {
            float middle = Screen.width * 0.5f;
            float top = InventoryScreen.AnyOpen ? UiTheme.U(8f) : Screen.height * 0.5f + UiTheme.U(184f);
            Say(new Rect(middle - UiTheme.U(300f), top, UiTheme.U(600f), UiTheme.U(28f)),
                $"Mending {_inventory.MendingPiece.displayName}   {_inventory.MendingLeft:0.0} s", UiTheme.Parchment);
            float width = UiTheme.U(340f), height = UiTheme.U(12f);
            float x = middle - width * 0.5f, y = top + UiTheme.U(30f);
            UiTheme.Fill(new Rect(x - 1f, y - 1f, width + 2f, height + 2f), new Color(0f, 0f, 0f, 0.65f));
            UiTheme.Fill(new Rect(x, y, width * _inventory.MendingProgress, height), UiTheme.Gold);
        }

        private void DrawLoading()
        {
            // With a pair, one shot left is no cause for alarm: only the reload itself is shown.
            if (_firearm.IsLoaded || (_firearm.Paired && _firearm.Rounds > 0 && !_firearm.IsReloading))
            {
                return;
            }

            float middle = Screen.width * 0.5f, top = Screen.height * 0.5f + UiTheme.U(124f);
            ReloadStage[] stages = _firearm.Settings.reloadStages;
            if (!_firearm.IsReloading)
            {
                bool possible = _firearm.AmmunitionCarried > 0 || _firearm.Reload.InProgress;
                float pulse = possible ? 0.55f + 0.45f * Mathf.Sin(Time.time * 7f) : 0.7f;
                string done = _firearm.Reload.InProgress ? $"  ({_firearm.Reload.Stage}/{stages.Length} done)" : string.Empty;
                Say(new Rect(middle - UiTheme.U(300f), top, UiTheme.U(600f), UiTheme.U(34f)),
                    possible ? $"RELOAD  [{ControlKeys.Name("Reload")}]{done}" : "NO POWDER AND SHOT", new Color(0.93f, 0.5f, 0.38f, pulse));
                return;
            }

            float total = 0f;
            foreach (ReloadStage stage in stages)
            {
                total += stage.duration;
            }

            int now = _firearm.Reload.Stage;
            float progress = _firearm.Reload.StageProgress;
            float left = SecondsLeft(stages, now, progress, _firearm.ReloadPace);
            string name = now < stages.Length ? stages[now].name : "Loaded";
            if (_firearm.Paired)
            {
                name = (_firearm.LoadingLeft ? "Left pistol: " : "Right pistol: ") + name.ToLowerInvariant();
            }

            Say(new Rect(middle - UiTheme.U(300f), top, UiTheme.U(600f), UiTheme.U(30f)), $"{name}   {left:0.0} s", UiTheme.Parchment);

            float width = UiTheme.U(340f), height = UiTheme.U(12f), gap = UiTheme.U(4f);
            float x = middle - width * 0.5f, y = top + UiTheme.U(34f);
            float room = width - gap * (stages.Length - 1);
            for (int i = 0; i < stages.Length; i++)
            {
                float w = room * stages[i].duration / total;
                UiTheme.Fill(new Rect(x - 1f, y - 1f, w + 2f, height + 2f), new Color(0f, 0f, 0f, 0.65f));
                float filled = i < now ? 1f : i == now ? progress : 0f;
                Color colour = i < now ? new Color(0.72f, 0.88f, 0.54f, 0.9f) : UiTheme.Gold;
                UiTheme.Fill(new Rect(x, y, w * filled, height), colour);
                x += w + gap;
            }
        }

        private void Say(Rect rect, string text, Color colour)
        {
            GUI.color = new Color(0f, 0f, 0f, colour.a * 0.85f);
            GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), text, _text);
            GUI.color = colour;
            GUI.Label(rect, text, _text);
        }

        private void DrawWounds()
        {
            Camera view = Camera.main;
            if (view == null)
            {
                return;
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

                float size = UiTheme.U(Mathf.Lerp(30f, 18f, at.z / MarkRange)) * (1f + 0.1f * Mathf.Sin(Time.time * 5f));
                var rect = new Rect(at.x - size * 0.5f, Screen.height - at.y - size, size, size);
                GUI.color = new Color(0f, 0f, 0f, 0.6f);
                GUI.DrawTexture(new Rect(rect.x - 1.5f, rect.y - 1.5f, size + 3f, size + 3f), Drop());
                GUI.color = Blood;
                GUI.DrawTexture(rect, Drop());
            }
        }

        private static float HeightOf(Bleeding each)
        {
            Collider body = each.GetComponent<Collider>();
            return body != null && body.enabled ? body.bounds.max.y - each.transform.position.y : 1.6f;
        }

        /// <summary>A drop: round below, coming to a point above.</summary>
        private Texture2D Drop()
        {
            if (_drop != null)
            {
                return _drop;
            }

            const int size = 64;
            _drop = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float up = y / (float)size, across = Mathf.Abs(x - 31.5f) / size;
                    float half = up < 0.35f ? Mathf.Sqrt(Mathf.Max(0f, 0.1089f - (up - 0.35f) * (up - 0.35f))) : 0.33f * Mathf.Pow(1f - (up - 0.35f) / 0.65f, 1.35f);
                    _drop.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((half - across) * size * 0.7f + 0.5f) * (half > 0.004f ? 1f : 0f)));
                }
            }

            _drop.Apply();
            return _drop;
        }
    }
}

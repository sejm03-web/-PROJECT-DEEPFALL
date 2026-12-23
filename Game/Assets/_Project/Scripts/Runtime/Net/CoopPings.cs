using System.Collections.Generic;
using System.IO;
using Deepfall.Audio;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Items;
using Deepfall.Player;
using Deepfall.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Deepfall.Net
{
    /// <summary>
    /// Pings (0.5.7): press the middle mouse button to mark the spot under your crosshair for your teammates, in your
    /// colour, for a few seconds. Marking an item or an enemy names it. Each player has one mark at a time; the newest
    /// replaces the last. Marks show through walls, with how far away they are.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class CoopPings : MonoBehaviour
    {
        /// <summary>How long a mark stays, in seconds.</summary>
        public const float Life = 8f;

        /// <summary>How far a mark can reach, in metres.</summary>
        public const float Reach = 60f;

        private const float Gap = 0.4f;

        private readonly Dictionary<ulong, Mark> _marks = new Dictionary<ulong, Mark>();
        private readonly List<ulong> _expired = new List<ulong>();
        private readonly RaycastHit[] _hits = new RaycastHit[16];
        private float _next;
        private GUIStyle _style;

        private static readonly Dictionary<ulong, Vector3> Shown = new Dictionary<ulong, Vector3>();

        /// <summary>Where each player's ping is now, for the map.</summary>
        public static IReadOnlyDictionary<ulong, Vector3> Marks => Shown;

        private struct Mark
        {
            public Vector3 Position;
            public string Label;
            public float Born;
        }

        private void OnEnable() => CoopLink.On(CoopMessage.Ping, OnPing);

        private void OnDisable()
        {
            CoopLink.Off(CoopMessage.Ping, OnPing);
            Shown.Clear();
        }

        private void Update()
        {
            Mouse mouse = Mouse.current;
            if (!CoopSession.Active || mouse == null || !mouse.middleButton.wasPressedThisFrame || Time.unscaledTime < _next)
            {
                return;
            }

            // Only while playing: not in the inventory, a menu, or while down or dead.
            PlayerPresence local = Players.Local;
            Camera view = Camera.main;
            if (Cursor.lockState != CursorLockMode.Locked || local == null || !local.IsAlive || view == null)
            {
                return;
            }

            if (!TryAim(view.transform, local.transform.root, out Vector3 point, out string label))
            {
                return;
            }

            _next = Time.unscaledTime + Gap;
            ulong me = CoopLink.LocalId;
            Show(me, point, label);
            CoopLink.Send(CoopMessage.Ping, Write(me, point, label, CoopPlace.Here));
        }

        /// <summary>What is under the crosshair: the first thing that isn't you, and what to call it.</summary>
        private bool TryAim(Transform eye, Transform self, out Vector3 point, out string label)
        {
            point = default;
            label = string.Empty;
            int count = Physics.RaycastNonAlloc(eye.position, eye.forward, _hits, Reach, ~0, QueryTriggerInteraction.Collide);
            float nearest = float.MaxValue;
            Collider found = null;
            for (int i = 0; i < count; i++)
            {
                Collider collider = _hits[i].collider;
                if (collider == null || collider.transform.IsChildOf(self) || _hits[i].distance >= nearest)
                {
                    continue;
                }

                // Triggers only count where they are something to point at.
                if (collider.isTrigger && collider.GetComponentInParent<WorldItem>() == null)
                {
                    continue;
                }

                nearest = _hits[i].distance;
                point = _hits[i].point;
                found = collider;
            }

            if (found == null)
            {
                return false;
            }

            label = LabelFor(found);
            return true;
        }

        /// <summary>The name a mark shows: an item's or an enemy's, or nothing for a spot.</summary>
        public static string LabelFor(Component thing)
        {
            WorldItem item = thing.GetComponentInParent<WorldItem>();
            if (item != null && item.Stack != null && item.Stack.Definition != null)
            {
                return item.Stack.Definition.displayName;
            }

            EnemyController enemy = thing.GetComponentInParent<EnemyController>();
            if (enemy != null && enemy.Definition != null)
            {
                return enemy.Definition.displayName;
            }

            return string.Empty;
        }

        private void OnPing(ulong sender, byte[] data)
        {
            using BinaryReader reader = CoopCodec.Read(data);
            ulong owner = reader.ReadUInt64();
            Vector3 point = reader.ReadVector();
            string label = reader.ReadString();
            int place = reader.ReadInt32();
            if (CoopSession.IsHost)
            {
                CoopLink.Send(CoopMessage.Ping, data, except: sender);
            }

            if (place == CoopPlace.Here)
            {
                Show(owner, point, label);
            }
        }

        private void Show(ulong owner, Vector3 point, string label)
        {
            _marks[owner] = new Mark { Position = point, Label = label, Born = Time.unscaledTime };
            Shown[owner] = point;
            GameAudio.Play2D(Sound.UiClick, 0.5f);
        }

        public static byte[] Write(ulong owner, Vector3 point, string label, int place) => CoopCodec.Write(writer =>
        {
            writer.Write(owner);
            writer.WriteVector(point);
            writer.Write(label ?? string.Empty);
            writer.Write(place);
        });

        private void OnGUI()
        {
            if (_marks.Count == 0)
            {
                return;
            }

            Camera view = Camera.main;
            _style ??= new GUIStyle(UiTheme.Body) { fontSize = UiTheme.FontSize(14, UiTheme.Unit), fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter };
            _expired.Clear();
            foreach (KeyValuePair<ulong, Mark> pair in _marks)
            {
                Mark mark = pair.Value;
                float age = Time.unscaledTime - mark.Born;
                if (age > Life || !CoopSession.Active)
                {
                    _expired.Add(pair.Key);
                    continue;
                }

                if (view == null)
                {
                    continue;
                }

                Vector3 screen = view.WorldToScreenPoint(mark.Position);
                if (screen.z <= 0f)
                {
                    continue;
                }

                float fade = Mathf.Clamp01((Life - age) / 1.5f);
                Color colour = CoopAvatar.ColourFor(pair.Key);
                float x = screen.x;
                float y = Screen.height - screen.y;
                float pulse = 12f + 3f * Mathf.Sin(age * 6f);

                GUI.color = new Color(0f, 0f, 0f, 0.6f * fade);
                Diamond(x, y, pulse + 2f);
                GUI.color = new Color(colour.r, colour.g, colour.b, fade);
                Diamond(x, y, pulse);

                int metres = Mathf.RoundToInt(Vector3.Distance(view.transform.position, mark.Position));
                string text = string.IsNullOrEmpty(mark.Label) ? $"{metres} m" : $"{mark.Label}\n{metres} m";
                GUI.color = new Color(0f, 0f, 0f, 0.8f * fade);
                GUI.Label(new Rect(x - UiTheme.U(99f), y + pulse + UiTheme.U(3f), UiTheme.U(200f), UiTheme.U(40f)), text, _style);
                GUI.color = new Color(Mathf.Lerp(colour.r, 1f, 0.5f), Mathf.Lerp(colour.g, 1f, 0.5f), Mathf.Lerp(colour.b, 1f, 0.5f), fade);
                GUI.Label(new Rect(x - UiTheme.U(100f), y + pulse + UiTheme.U(2f), UiTheme.U(200f), UiTheme.U(40f)), text, _style);
            }

            foreach (ulong owner in _expired)
            {
                _marks.Remove(owner);
                Shown.Remove(owner);
            }

            GUI.color = Color.white;
        }

        /// <summary>A diamond of the given half-size centred on a screen point, drawn as a turned square.</summary>
        private static void Diamond(float x, float y, float size)
        {
            Matrix4x4 before = GUI.matrix;
            GUIUtility.RotateAroundPivot(45f, new Vector2(x, y));
            float side = size * 1.2f;
            GUI.DrawTexture(new Rect(x - side * 0.5f, y - side * 0.5f, side, side), Texture2D.whiteTexture);
            GUI.matrix = before;
        }
    }
}

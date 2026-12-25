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
        private readonly Dictionary<ulong, PingSign> _signs = new Dictionary<ulong, PingSign>();
        private readonly RaycastHit[] _hits = new RaycastHit[16];
        private float _next;

        private static readonly Dictionary<ulong, Vector3> Shown = new Dictionary<ulong, Vector3>();

        /// <summary>Where each player's ping is now, for the map.</summary>
        public static IReadOnlyDictionary<ulong, Vector3> Marks => Shown;

        private struct Mark
        {
            public Vector3 Position;
            public string Label;
            public float Born;
        }

        private void OnEnable()
        {
            CoopLink.On(CoopMessage.Ping, OnPing);
            Moments.Late += Draw;
        }

        private void OnDisable()
        {
            CoopLink.Off(CoopMessage.Ping, OnPing);
            Moments.Late -= Draw;
            Shown.Clear();
            _marks.Clear();
            foreach (PingSign sign in _signs.Values)
            {
                sign.Destroy();
            }

            _signs.Clear();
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
            Point(point, label);
        }

        /// <summary>Marks a spot for everyone here, in this player's colour.</summary>
        public void Point(Vector3 point, string label)
        {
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
                return item.Stack.Name;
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
        private void Draw()
        {
            if (_marks.Count == 0)
            {
                return;
            }

            Camera view = Screens.Full ? null : Camera.main;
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

                if (!_signs.TryGetValue(pair.Key, out PingSign sign) || !sign.Stands)
                {
                    _signs[pair.Key] = sign = new PingSign();
                }

                int metres = view != null ? Mathf.RoundToInt(Vector3.Distance(view.transform.position, mark.Position)) : 0;
                sign.Show(view, mark.Position, CoopAvatar.BrightFor(pair.Key), string.IsNullOrEmpty(mark.Label) ? $"{metres} m" : $"{mark.Label}\n{metres} m",
                    Mathf.Sin(age * 6f), Mathf.Clamp01((Life - age) / 1.5f));
            }

            foreach (ulong owner in _expired)
            {
                _marks.Remove(owner);
                Shown.Remove(owner);
                if (_signs.Remove(owner, out PingSign sign))
                {
                    sign.Destroy();
                }
            }
        }

    }
}

using System.Collections.Generic;
using Deepfall.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.Net
{
    /// <summary>
    /// The party list (5.6, remade in 0.19.9): everyone in the session above your own health, each in their own colour with
    /// their health, or whether they are down, dead, or somewhere else (in the hub while you are below, or the other way).
    /// </summary>
    public sealed class CoopPartyList : MonoBehaviour
    {
        // Its foot stands clear of the stamina bar.
        private const float Left = 48f, Foot = 912f, Wide = 236f, Inset = 14f, NamesEvery = 0.3f;

        private sealed class Row
        {
            public RectTransform Rect;
            public Image Mark;
            public Text Name;
            public Text Status;
            public UiBar Bar;
            public BlessingMarks Blessings;
            public ulong Whose = ulong.MaxValue;
        }

        private readonly List<CoopAvatar> _party = new List<CoopAvatar>();
        private readonly List<Row> _rows = new List<Row>();
        private Canvas _canvas;
        private RectTransform _back;
        private float _named;
        private int _read = -1;

        /// <summary>What to show beside a player instead of their health, or null to show their health.</summary>
        public static string StatusOf(bool here, int place, byte state)
        {
            if (!here)
            {
                return place == CoopPlace.Hub ? "in the hub" : "below";
            }

            return state == CoopAvatar.StateDown ? "DOWN"
                : state == CoopAvatar.StateDead ? "dead"
                : null;
        }

        private void Awake()
        {
            var on = new GameObject("Party");
            on.transform.SetParent(transform, false);
            _canvas = UiKit.Layer(on, UiKit.InPlay);
            _back = UiKit.Rect("Back", on.transform);
            _back.anchorMin = _back.anchorMax = _back.pivot = Vector2.zero;
            _back.sizeDelta = new Vector2(620f, 60f);
            UiKit.Shade(_back, Left + Wide + 60f);
            _canvas.enabled = false;
        }

        private void Update()
        {
            bool shown = CoopSession.Active && CoopAvatar.All.Count > 0 && !Screens.Full;
            if (_canvas.enabled != shown)
            {
                _canvas.enabled = shown;
                _named = 0f;
            }

            if (!shown)
            {
                return;
            }

            _party.Clear();
            foreach (CoopAvatar avatar in CoopAvatar.All)
            {
                if (avatar != null && avatar.IsSpawned)
                {
                    _party.Add(avatar);
                }
            }

            _party.Sort((a, b) => a.OwnerClientId.CompareTo(b.OwnerClientId));
            float name = Reading.Of(20) + 6f, step = name + 26f;
            if (_party.Count != _rows.Count || _read != Reading.Version)
            {
                Lay(name, step);
            }

            // Names come over the net, and reading one makes a new string.
            bool names = Time.unscaledTime >= _named;
            if (names)
            {
                _named = Time.unscaledTime + NamesEvery;
            }

            for (int i = 0; i < _party.Count; i++)
            {
                Fill(_rows[i], _party[i], names);
            }
        }

        private void Lay(float name, float step)
        {
            _read = Reading.Version;
            _named = 0f;
            foreach (Row row in _rows)
            {
                Destroy(row.Rect.gameObject);
            }

            _rows.Clear();
            float high = _party.Count * step;
            _back.anchoredPosition = new Vector2(0f, UiKit.PageHigh - Foot - 12f);
            _back.sizeDelta = new Vector2(620f, high + 18f);
            for (int i = 0; i < _party.Count; i++)
            {
                RectTransform rect = UiKit.Rect("Friend", _back);
                UiKit.At(rect, Left, 10f + i * step, Wide, step);
                var row = new Row { Rect = rect, Mark = UiKit.Fill(rect, "Mark", Color.white) };
                UiKit.At(row.Mark.rectTransform, 0f, 3f, 4f, step - 12f);
                row.Name = UiKit.Shaded(UiKit.Words(rect, "Name", 20, TextAnchor.MiddleLeft, UiKit.Bright));
                UiKit.Shrinks(row.Name, 14);
                UiKit.At(row.Name.rectTransform, Inset, 0f, Wide - Inset, name);
                row.Status = UiKit.Shaded(UiKit.Words(rect, "Status", 18, TextAnchor.MiddleLeft, UiKit.Soft));
                UiKit.At(row.Status.rectTransform, Inset, name - 4f, Wide - Inset, 24f);
                row.Bar = new UiBar(rect, "Health", Wide - Inset, 14, UiKit.Health);
                UiKit.At(row.Bar.Rect, Inset, name + 1f, Wide - Inset, 14f);
                row.Blessings = new BlessingMarks(rect, Wide + 18f, name + 8f, false);
                _rows.Add(row);
            }
        }

        private static void Fill(Row row, CoopAvatar friend, bool names)
        {
            bool here = friend.IsOwner || friend.IsHere;
            if (row.Whose != friend.OwnerClientId)
            {
                row.Whose = friend.OwnerClientId;
                row.Bar.Fresh();
                names = true;
            }

            if (names)
            {
                Color colour = CoopAvatar.BrightFor(friend.OwnerClientId);
                row.Mark.color = colour;
                row.Name.color = Color.Lerp(colour, Color.white, 0.4f);
                string name = string.IsNullOrEmpty(friend.PlayerName) ? "Player" : friend.PlayerName;
                row.Name.text = friend.IsOwner ? $"{name} (you)" : name;
            }

            string status = StatusOf(here, friend.Place, friend.State);
            row.Status.enabled = status != null;
            if (status != null)
            {
                row.Status.text = status;
                row.Status.color = here && friend.State == CoopAvatar.StateDown ? UiParts.Short : UiKit.Soft;
            }

            if (row.Bar.Rect.gameObject.activeSelf != (status == null))
            {
                row.Bar.Rect.gameObject.SetActive(status == null);
            }

            if (status == null)
            {
                row.Bar.Follow(friend.HealthShare, Time.unscaledDeltaTime);
            }

            row.Blessings.Show(friend.Blessings);
        }
    }
}

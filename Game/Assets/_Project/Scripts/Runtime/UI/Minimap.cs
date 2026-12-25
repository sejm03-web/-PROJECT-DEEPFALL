using System.Collections.Generic;
using System.IO;
using Deepfall.Audio;
using Deepfall.Dungeon;
using Deepfall.Net;
using Deepfall.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>
    /// The map (0.8.11): a small one in the corner that turns with you, and the whole floor on its page of the character screen
    /// (M, since 0.19.1). Only rooms somebody in
    /// the group has been in are drawn: each game says which rooms its own player has found, and the host tells everyone.
    /// Friends and pings are marked; enemies never are.
    /// </summary>
    public sealed class Minimap : MonoBehaviour
    {
        /// <summary>The corner map's width for each size in the settings; the first is off.</summary>
        public static readonly float[] Sizes = { 0f, 180f, 230f, 300f };

        private const float CornerCell = 46f;
        private const float LookEvery = 0.2f;
        private const float TellEvery = 3f;

        private static readonly Color Stone = new Color(0.33f, 0.31f, 0.31f, 0.95f);
        private static readonly Color StoneHere = new Color(0.47f, 0.43f, 0.38f, 0.98f);
        private static readonly Color Edge = new Color(0.70f, 0.67f, 0.63f, 0.9f);
        private static readonly Color Unknown = new Color(0.85f, 0.71f, 0.35f, 0.95f);
        private static readonly Color PadColour = new Color(0.45f, 0.86f, 0.55f);
        private static readonly Color StairsColour = new Color(0.55f, 0.75f, 0.95f);

        private DungeonRunner _runner;
        private Canvas _canvas;
        private Drawing _corner;
        private Drawing _whole;
        private RectTransform _page;
        private Text _floorName;
        private Text _floorFacts;
        private Sprite _dot;
        private Sprite _arrow;
        private float _nextLook;
        private FloorMap _toldOf;
        private int _told;
        private float _nextTell;

        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static Minimap _current;

        /// <summary>True where there is a floor to map: in the dungeon, not up in the hub.</summary>
        public static bool HasFloor => _current != null && _current._runner != null && _current._runner.Map != null;

        /// <summary>Lays the whole floor out on a page of the character screen.</summary>
        public static void ShowOn(RectTransform page)
        {
            if (HasFloor)
            {
                _current.BuildPage(page);
            }
        }

        public static void Attach(DungeonRunner runner)
        {
            if (!runner.TryGetComponent(out Minimap map))
            {
                map = runner.gameObject.AddComponent<Minimap>();
                map._runner = runner;
            }

            map._nextLook = 0f;
        }

        private void Update()
        {
            FloorMap map = _runner != null ? _runner.Map : null;
            if (map == null)
            {
                return;
            }

            if (Time.unscaledTime >= _nextLook)
            {
                _nextLook = Time.unscaledTime + LookEvery;
                PlayerPresence local = Players.Local;
                if (local != null && local.isActiveAndEnabled)
                {
                    map.Visit(_runner.ToMap(local.transform.position));
                }

                Share(map);
            }

            if (_canvas == null)
            {
                Build();
            }

            bool whole = InventoryScreen.MapOpen && _page != null, busy = !Screens.Playing;
            float width = Sizes[Mathf.Clamp(GameSettings.MapSize, 0, Sizes.Length - 1)];
            _canvas.scaleFactor = UiTheme.Unit;
            _canvas.enabled = !busy && width > 0f;
            if (!_canvas.enabled && !whole)
            {
                return;
            }

            Transform eye = Camera.main != null ? Camera.main.transform : null;
            PlayerPresence self = Players.Local;
            bool alive = self != null && !(self.Health != null && self.Health.IsDead);
            Vector3 centre = alive || eye == null ? (self != null ? self.transform.position : Vector3.zero) : eye.position;
            float heading = eye != null ? eye.eulerAngles.y : 0f;
            Vector2 at = _runner.ToMap(centre);
            if (whole)
            {
                _floorName.text = Descent.FloorLabel(_runner.Floor, _runner.MaxFloors);
                _floorFacts.text = $"Danger {_runner.DangerLevel} of {_runner.DangerCeiling} here  ·  Score {_runner.Score:N0}\n{_runner.FortuneLine}";
                Rect extent = map.Extent();
                float cell = Mathf.Min(110f, Mathf.Min((MapWide - 60f) / (extent.width + 1f), (MapHigh - 60f) / (extent.height + 1f)));
                _whole.Show(map, extent.center, at, 0f, heading, cell);
                Mark(_whole);
            }
            else
            {
                _corner.Frame.sizeDelta = new Vector2(width, width);
                _corner.Show(map, at, at, heading, heading, CornerCell * width / Sizes[2]);
                Mark(_corner);
            }
        }

        private void OnEnable()
        {
            _current = this;
            CoopLink.On(CoopMessage.Map, OnFound);
        }

        private void OnDisable()
        {
            CoopLink.Off(CoopMessage.Map, OnFound);
            if (_current == this)
            {
                _current = null;
            }

            if (_page != null)
            {
                Destroy(_page.gameObject);
            }
        }

        /// <summary>Says what is found when that changes, and now and then besides, for a friend who was still arriving.</summary>
        private void Share(FloorMap map)
        {
            if (!CoopSession.Active || (map == _toldOf && map.Version == _told && Time.unscaledTime < _nextTell))
            {
                return;
            }

            _toldOf = map;
            _told = map.Version;
            _nextTell = Time.unscaledTime + TellEvery;
            CoopLink.Send(CoopMessage.Map, Pack(_runner.Seed, map.Found));
        }

        public static byte[] Pack(int seed, ulong found) => CoopCodec.Write(writer =>
        {
            writer.Write(seed);
            writer.Write(found);
        });

        /// <summary>The seed says which floor it is about: somebody may already have gone down, or still be on the way.</summary>
        private void OnFound(ulong sender, byte[] data)
        {
            using BinaryReader reader = CoopCodec.Read(data);
            int seed = reader.ReadInt32();
            ulong found = reader.ReadUInt64();
            if (_runner != null && _runner.Map != null && _runner.Seed == seed)
            {
                _runner.Map.Merge(found);
            }
        }

        private void Mark(Drawing drawing)
        {
            FloorMap map = _runner.Map;
            drawing.BeginMarks();
            if (map.IsFound(map.Layout.Exit))
            {
                drawing.Mark(_runner.ToMap(_runner.ExitPosition), PadColour, null, 13f, 45f);
                if (_runner.HasStairs)
                {
                    drawing.Mark(_runner.ToMap(_runner.StairsPosition), StairsColour, null, 13f, 45f);
                }

                if (_runner.BossAlive)
                {
                    drawing.Mark(map.Layout.Exit.Origin + new Vector2(map.Layout.Exit.Blueprint.Width, map.Layout.Exit.Blueprint.Depth) * 0.5f, UiTheme.Danger, null, 17f, 45f);
                }
            }

            if (Deepfall.Progression.Blessed.With(Deepfall.Progression.Blessing.Dowsing) && Players.Local != null)
            {
                foreach (Vector3 chest in _runner.ChestsNear(Players.Local.transform.position, Deepfall.Progression.BlessingRules.DowsingReach))
                {
                    drawing.Mark(_runner.ToMap(chest), Deepfall.Progression.BlessingRules.Colour(Deepfall.Progression.BlessingKind.Finding), null, 9f, 0f);
                }
            }

            foreach (CoopAvatar friend in CoopAvatar.All)
            {
                if (friend != null && !friend.IsOwner && (friend.IsStanding || friend.IsDowned))
                {
                    drawing.Mark(_runner.ToMap(friend.transform.position), CoopAvatar.ColourFor(friend.OwnerClientId), _dot, friend.IsDowned ? 9f : 13f, 0f);
                }
            }

            foreach (KeyValuePair<ulong, Vector3> ping in CoopPings.Marks)
            {
                float beat = 15f + 4f * Mathf.Sin(Time.unscaledTime * 6f);
                drawing.Mark(_runner.ToMap(ping.Value), CoopAvatar.ColourFor(ping.Key), null, beat, 45f);
            }

            drawing.EndMarks();
        }

        private void Build()
        {
            var canvas = new GameObject("Minimap", typeof(Canvas));
            canvas.transform.SetParent(transform, false);
            _canvas = canvas.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = UiKit.InPlay;
            _dot = Shape("MapDot", (x, y) => 1f - Mathf.Clamp01((new Vector2(x, y).magnitude - 0.84f) / 0.12f));
            _arrow = Shape("MapArrow", (x, y) => y < -0.8f || y > 0.92f ? 0f : Mathf.Clamp01((0.68f * (0.92f - y) / 1.72f - Mathf.Abs(x)) * 14f) * (Mathf.Abs(x) < (-0.35f - y) * 1.1f ? 0f : 1f));

            RectTransform corner = Panel("Corner", canvas.transform, new Vector2(1f, 1f), 0.86f);
            corner.anchoredPosition = new Vector2(-UiTheme.EdgeMargin, -UiTheme.EdgeMargin);
            _corner = new Drawing(corner, _arrow, 4f);
            UiKit.Frame(corner, "Frame");
        }

        private const float MapWide = 1420f;
        private const float MapHigh = 768f;

        /// <summary>The map's page (0.19.1): the floor on the left, and on the right where you are and what the marks mean.</summary>
        private void BuildPage(RectTransform page)
        {
            if (_page != null)
            {
                return;
            }

            if (_canvas == null)
            {
                Build();
            }

            _page = UiKit.Stretch(UiKit.Rect("Floor", page));
            const float left = 60f, top = 136f, wide = 1800f, side = wide - MapWide;
            UiKit.Hide(_page, "Hide", left, top, wide, MapHigh);
            _whole = new Drawing(UiKit.At(UiKit.Rect("Map", _page), left, top, MapWide, MapHigh), _arrow, 14f);
            RectTransform facts = UiKit.At(UiKit.Rect("Facts", _page), left + MapWide, top, side, MapHigh);
            _floorName = UiKit.Header(facts, side * 0.5f, 16f, side - 40f, string.Empty, 26);
            _floorFacts = UiKit.Words(facts, "Danger", 21, TextAnchor.UpperCenter, UiKit.Soft);
            _floorFacts.lineSpacing = 1.25f;
            UiKit.At(_floorFacts.rectTransform, 28f, 82f, side - 56f, 96f);
            // Larger words may take another line.
            float y = 216f + 24f * Reading.TextSize;
            UiKit.Rule(facts, side * 0.5f, y - 24f, side - 80f);
            Key(facts, ref y, "You", _arrow, UiTheme.Parchment, 22f, 0f);
            Key(facts, ref y, "A friend, in their colour", _dot, CoopAvatar.ColourFor(1), 14f, 0f);
            Key(facts, ref y, "A spot somebody marked", null, CoopAvatar.ColourFor(1), 14f, 45f);
            Key(facts, ref y, "Way out", null, PadColour, 14f, 45f);
            Key(facts, ref y, "Stairs down", null, StairsColour, 14f, 45f);
            Key(facts, ref y, "Boss", null, UiTheme.Danger, 17f, 45f);
            Key(facts, ref y, "Not yet explored", null, Unknown, 8f, 0f, 20f);
            UiKit.Rule(facts, side * 0.5f, y + 14f, side - 80f);
            Text note = UiKit.Words(facts, "Note", 19, TextAnchor.UpperCenter, UiKit.Quiet);
            note.text = "Only rooms that you or a friend have been in are drawn. Enemies are never marked.";
            UiKit.At(note.rectTransform, 34f, y + 36f, side - 68f, 80f);
            var close = new KeySign(facts);
            close.Say("M", "Close");
            close.At((side - close.Wide) * 0.5f, 714f);
            UiKit.Upright(UiKit.Thorns(_page, left, top, wide, MapHigh), MapWide, MapHigh);
        }

        /// <summary>A mark of the map with what it stands for beside it.</summary>
        private static void Key(RectTransform facts, ref float y, string means, Sprite sprite, Color colour, float size, float tilt, float high = 0f)
        {
            Image mark = UiKit.Fill(facts, "Mark", colour);
            mark.sprite = sprite;
            RectTransform rect = mark.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(62f, -y - 16f);
            rect.sizeDelta = new Vector2(size, high > 0f ? high : size);
            rect.localRotation = Quaternion.Euler(0f, 0f, tilt);
            Text words = UiKit.Words(facts, "Means", 20, TextAnchor.MiddleLeft, UiKit.Soft);
            words.text = means;
            UiKit.At(words.rectTransform, 92f, y, 276f, 32f);
            y += 38f;
        }

        private static RectTransform Panel(string name, Transform parent, Vector2 anchor, float strength)
        {
            RectTransform panel = Child(name, parent);
            panel.anchorMin = panel.anchorMax = panel.pivot = anchor;
            var back = panel.gameObject.AddComponent<Image>();
            back.color = new Color(0.05f, 0.045f, 0.055f, strength);
            back.raycastTarget = false;
            return panel;
        }

        private static RectTransform Child(string name, Transform parent)
        {
            var child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            return (RectTransform)child.transform;
        }

        /// <summary>A small white picture from how solid it is at each point, from -1 to 1 across and up.</summary>
        private static Sprite Shape(string name, System.Func<float, float, float> solid)
        {
            const int size = 48;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = name, hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                float x = (i % size + 0.5f) / size * 2f - 1f, y = (i / size + 0.5f) / size * 2f - 1f;
                pixels[i] = new Color(1f, 1f, 1f, Mathf.Clamp01(solid(x, y)));
            }

            texture.SetPixels(pixels);
            texture.Apply(true, false);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
        }

        /// <summary>One view of the map inside a frame that hides what falls outside it.</summary>
        private sealed class Drawing
        {
            private readonly RectTransform _content;
            private readonly RectTransform _marks;
            private readonly Image _self;
            private readonly List<Image> _pool = new List<Image>();
            private readonly Dictionary<PlacedRoom, Image> _floors = new Dictionary<PlacedRoom, Image>();
            private FloorMap _map;
            private int _version = -1;
            private float _cell;
            private float _turn;
            private int _used;
            private PlacedRoom _here;

            public Drawing(RectTransform frame, Sprite arrow, float inset)
            {
                Frame = frame;
                RectTransform window = Child("Window", frame);
                window.anchorMin = Vector2.zero;
                window.anchorMax = Vector2.one;
                window.offsetMin = new Vector2(inset, inset);
                window.offsetMax = new Vector2(-inset, -inset);
                window.gameObject.AddComponent<RectMask2D>();
                _content = Child("Rooms", window);
                _marks = Child("Marks", window);
                _self = Picture("You", window, UiTheme.Parchment, Vector2.zero, new Vector2(20f, 20f));
                _self.sprite = arrow;
            }

            public RectTransform Frame { get; }

            public void Show(FloorMap map, Vector2 centre, Vector2 self, float turn, float heading, float cell)
            {
                if (map != _map || map.Version != _version || !Mathf.Approximately(cell, _cell))
                {
                    _map = map;
                    _version = map.Version;
                    _cell = cell;
                    Lay();
                }

                PlacedRoom here = map.RoomAt(self);
                if (here != _here)
                {
                    Tint(_here, Stone);
                    Tint(here, StoneHere);
                    _here = here;
                }

                _turn = turn;
                Quaternion turned = Quaternion.Euler(0f, 0f, turn);
                foreach (RectTransform layer in new[] { _content, _marks })
                {
                    layer.localRotation = turned;
                    layer.anchoredPosition = turned * (-centre * cell);
                }

                _self.rectTransform.anchoredPosition = turned * ((self - centre) * cell);
                _self.rectTransform.localRotation = Quaternion.Euler(0f, 0f, turn - heading);
            }

            private void Tint(PlacedRoom room, Color colour)
            {
                if (room != null && _floors.TryGetValue(room, out Image floor) && floor != null)
                {
                    floor.color = colour;
                }
            }

            /// <summary>Lays out the rooms found so far: edges first, then floors, then the doorways through them.</summary>
            private void Lay()
            {
                for (int i = _content.childCount - 1; i >= 0; i--)
                {
                    Object.Destroy(_content.GetChild(i).gameObject);
                }

                _floors.Clear();
                _here = null;
                float line = Mathf.Max(1.5f, _cell * 0.035f), gap = _cell * 0.05f;
                foreach (bool edge in new[] { true, false })
                {
                    foreach (PlacedRoom room in _map.Layout.Rooms)
                    {
                        if (!_map.IsFound(room))
                        {
                            continue;
                        }

                        var size = new Vector2(room.Blueprint.Width, room.Blueprint.Depth) * _cell - Vector2.one * (gap * 2f + (edge ? 0f : line * 2f));
                        Vector2 middle = (room.Origin + new Vector2(room.Blueprint.Width, room.Blueprint.Depth) * 0.5f) * _cell;
                        Image image = Picture(edge ? "Edge" : "Floor", _content, edge ? Edge : Stone, middle, size);
                        if (!edge)
                        {
                            _floors[room] = image;
                        }
                    }
                }

                foreach (FloorMap.Way way in _map.Ways())
                {
                    Vector2 onward = way.Onward;
                    var across = new Vector2(Mathf.Abs(onward.y), Mathf.Abs(onward.x));
                    var along = new Vector2(Mathf.Abs(onward.x), Mathf.Abs(onward.y));
                    if (way.Known)
                    {
                        Picture("Doorway", _content, Stone, way.At * _cell, across * (_cell * 0.26f) + along * (gap * 2f + line * 2f + 1f));
                    }
                    else
                    {
                        Picture("Way on", _content, Unknown, (way.At + onward * 0.07f) * _cell, across * (_cell * 0.26f) + along * (_cell * 0.12f));
                    }
                }
            }

            public void BeginMarks() => _used = 0;

            public void Mark(Vector2 at, Color colour, Sprite sprite, float size, float tilt)
            {
                if (_used == _pool.Count)
                {
                    _pool.Add(Picture("Mark", _marks, Color.white, Vector2.zero, Vector2.one));
                }

                Image mark = _pool[_used++];
                mark.gameObject.SetActive(size > 0f);
                mark.sprite = sprite;
                mark.color = colour;
                mark.rectTransform.anchoredPosition = at * _cell;
                mark.rectTransform.sizeDelta = new Vector2(size, size);
                mark.rectTransform.localRotation = Quaternion.Euler(0f, 0f, tilt - _turn);
            }

            public void EndMarks()
            {
                for (int i = _used; i < _pool.Count; i++)
                {
                    _pool[i].gameObject.SetActive(false);
                }
            }

            private static Image Picture(string name, Transform parent, Color colour, Vector2 at, Vector2 size)
            {
                RectTransform rect = Child(name, parent);
                rect.anchoredPosition = at;
                rect.sizeDelta = size;
                var image = rect.gameObject.AddComponent<Image>();
                image.color = colour;
                image.raycastTarget = false;
                return image;
            }
        }
    }
}

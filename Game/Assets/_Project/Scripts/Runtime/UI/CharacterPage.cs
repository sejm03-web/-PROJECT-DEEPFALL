using System.Collections.Generic;
using Deepfall.Hub;
using Deepfall.Items;
using Deepfall.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>
    /// The Character tab (0.19.4): how far each sort of weapon is mastered, what the chosen one brings, the blessings you hold
    /// and your records. All of it is counted already; who you are is still chosen at the mirror.
    /// </summary>
    public sealed class CharacterPage
    {
        private const float ListWide = 430f, ChosenWide = 460f, BlessedWide = 400f, RecordsWide = UiKit.BoardWide - ListWide - ChosenWide - BlessedWide;
        private const float Top = 82f, Room = UiKit.BoardHigh - Top - 28f, RowHigh = 109f;

        /// <summary>The plainest of each sort, for its picture.</summary>
        public static readonly string[] Pictured = { "Dagger", "Cutlass", "Club", "WarHammer", "FlintlockPistol", "Musket" };

        private readonly RectTransform _root;
        private readonly RectTransform _board;
        private readonly UiControls _list = new UiControls();
        private readonly UiControls _perks = new UiControls();
        private readonly UiControls _blessings = new UiControls();
        private readonly UiControls _records = new UiControls();
        private RectTransform _laid;
        private MasteryKind _chosen;
        private string _shows;
        private float _next;

        public CharacterPage(RectTransform page)
        {
            _root = UiKit.Stretch(UiKit.Rect("Character", page));
            _board = UiKit.Board(_root, ListWide, ListWide + ChosenWide, ListWide + ChosenWide + BlessedWide);
        }

        /// <summary>Opens on the weapon in hand, or the one best known.</summary>
        public void Show(bool shown, ItemStack held = null)
        {
            _root.gameObject.SetActive(shown);
            if (!shown)
            {
                return;
            }

            MasteryKind? inHand = held?.Definition.weapon != null ? MasteryRules.Of(held.Definition.weapon.visual) : null;
            _chosen = inHand ?? _chosen;
            if (inHand == null)
            {
                for (int i = 0; i < MasteryRules.Kinds; i++)
                {
                    _chosen = Mastered.Points((MasteryKind)i) > Mastered.Points(_chosen) ? (MasteryKind)i : _chosen;
                }
            }

            Lay();
        }

        /// <summary>Each frame while it is shown. The game goes on behind it, so what it says can change.</summary>
        public void Step()
        {
            if (Time.unscaledTime >= _next)
            {
                _next = Time.unscaledTime + 0.5f;
                if (Shows() != _shows)
                {
                    Lay();
                }
            }

            _list.Step();
            _perks.Step();
            _blessings.Step();
            _records.Step();
        }

        private string Shows()
        {
            string all = $"{Reading.Version} {_chosen} {Blessed.Held}";
            for (int i = 0; i < MasteryRules.Kinds; i++)
            {
                all += " " + (int)Mastered.Points((MasteryKind)i);
            }

            return all;
        }

        private void Choose(MasteryKind kind)
        {
            _chosen = kind;
            Lay();
        }

        private void Lay()
        {
            _shows = Shows();
            foreach (UiControls each in new[] { _list, _perks, _blessings, _records })
            {
                each.Clear();
            }

            if (_laid != null)
            {
                _laid.gameObject.SetActive(false);
                Object.Destroy(_laid.gameObject);
            }

            _laid = UiKit.Stretch(UiKit.Rect("Laid", _board));
            LayList(Column(0f, ListWide, "Mastery"));
            LayChosen(Column(ListWide, ChosenWide, MasteryRules.Name(_chosen)));
            LayBlessings(Column(ListWide + ChosenWide, BlessedWide, "Blessings"));
            LayRecords(Column(UiKit.BoardWide - RecordsWide, RecordsWide, "Records"));
        }

        private RectTransform Column(float x, float wide, string title)
        {
            RectTransform column = UiKit.At(UiKit.Rect(title, _laid), x, 0f, wide, UiKit.BoardHigh);
            UiKit.Header(column, wide * 0.5f, 16f, wide - 60f, title);
            return column;
        }

        // ------------------------------------------------------------ Mastery

        private void LayList(RectTransform column)
        {
            for (int i = 0; i < MasteryRules.Kinds; i++)
            {
                Row(_list, column, (MasteryKind)i, 14f, Top + i * RowHigh, ListWide - 28f, RowHigh - 5f, (MasteryKind)i == _chosen, Choose);
            }
        }

        /// <summary>One sort of weapon in a list of them: its picture, how far it is mastered, and lit when chosen.</summary>
        public static void Row(UiControls controls, Transform parent, MasteryKind kind, float x, float y, float wide, float high, bool chosen, System.Action<MasteryKind> choose)
        {
            RectTransform row = UiKit.At(UiKit.Rect(kind.ToString(), parent), x, y, wide, high);
            Image wash = UiKit.Fill(row, "Wash", Color.clear);
            UiKit.Stretch(wash.rectTransform);
            Picture(row, kind, 10f, (high - 86f) * 0.5f, 96f, 86f, chosen);
            Text name = UiKit.Words(row, "Name", 23, TextAnchor.MiddleLeft, chosen ? UiTheme.Gold : UiTheme.Parchment, true);
            name.text = MasteryRules.Name(kind);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.At(name.rectTransform, 124f, 8f, 260f, 32f);
            Ranks(row, 134f, 54f, Mastered.Rank(kind));
            var bar = new UiBar(row, "Bar", wide - 150f, 14, UiTheme.Hex(0xe3b957));
            UiKit.At(bar.Rect, 126f, 72f, wide - 150f, 14f);
            bar.Share(MasteryRules.Share(Mastered.Points(kind)));
            void Light(bool on) => wash.color = chosen ? new Color(UiTheme.Gold.r, UiTheme.Gold.g, UiTheme.Gold.b, 0.1f) : on ? new Color(1f, 0.92f, 0.76f, 0.045f) : Color.clear;
            Light(false);
            controls.Area(row, () => choose(kind), Light);
        }

        /// <summary>A stud for each rank, gold for those reached.</summary>
        public static void Ranks(Transform parent, float x, float y, int rank)
        {
            for (int i = 0; i < MasteryRules.MaxRank; i++)
            {
                Image stud = UiKit.Sign(parent, i < rank ? "StudGold" : "Stud", x + i * 26f, y, 1.05f);
                stud.color = i < rank ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            }
        }

        public static void Picture(Transform parent, MasteryKind kind, float x, float y, float wide, float high, bool gold)
        {
            RectTransform box = UiKit.At(UiKit.Rect("Picture", parent), x, y, wide, high);
            UiKit.Stretch(UiKit.Picture(box, "Slot").rectTransform);
            ItemDefinition item = Screens.Item(Pictured[(int)kind]);
            Sprite picture = item != null ? ItemArt.For(item) : null;
            if (picture != null)
            {
                Image icon = UiKit.Fill(box, "Icon", Color.white);
                // Long things lie on their sides where there is more room across.
                bool turned = wide > high * 1.5f && picture.rect.height > picture.rect.width * 1.3f;
                ItemArt.Fit(icon, picture, new Vector2(wide - 18f, high - 14f), turned, wide <= high * 1.5f);
            }

            UiKit.Frame(box, gold ? "SlotGold" : "SlotFrame");
        }

        private void LayChosen(RectTransform column)
        {
            const float side = 30f, wide = ChosenWide - side * 2f;
            int rank = Mastered.Rank(_chosen);
            float points = Mastered.Points(_chosen);
            Picture(column, _chosen, side, Top + 4f, wide, 140f, false);
            Text at = UiKit.Words(column, "Rank", 22, TextAnchor.MiddleLeft, UiKit.Bright);
            at.text = $"Rank {rank} of {MasteryRules.MaxRank}";
            UiKit.At(at.rectTransform, side + 4f, 238f, 200f, 32f);
            Ranks(column, ChosenWide - side - 4f * 26f - 14f, 254f, rank);
            var bar = new UiBar(column, "Bar", wide, 26, UiTheme.Hex(0xb98a34));
            UiKit.At(bar.Rect, side, 280f, wide, 26f);
            bar.Share(MasteryRules.Share(points));
            bar.Words.text = rank >= MasteryRules.MaxRank ? "Mastered" : $"{(int)points:N0} of {MasteryRules.For(rank + 1):N0} to rank {rank + 1}";

            const float top = 330f;
            RectTransform body = _perks.Scroll(column, side, top, wide, UiKit.BoardHigh - top - 28f);
            float y = Perks(body, _chosen, 0f, wide, 20);
            UiKit.Rule(body, wide * 0.5f, y + 8f, wide - 40f);
            y += 22f;
            string note = "Fight with a weapon to learn it. Harder foes and higher danger teach more. What you learn is kept even if you die.";
            if (rank >= MasteryRules.MaxRank)
            {
                note += " Show or hide its finish at the mirror in the hub.";
            }

            y += Lines(body, 4f, y, wide - 12f, note, 19, UiKit.Quiet);
            _perks.Reach(y);
        }

        /// <summary>What each rank of a weapon brings, those reached in gold. Returns how far down they come.</summary>
        public static float Perks(Transform body, MasteryKind kind, float y, float wide, int size)
        {
            int rank = Mastered.Rank(kind);
            for (int each = 2; each <= MasteryRules.MaxRank; each++)
            {
                bool has = rank >= each;
                Image stud = UiKit.Sign(body, has ? "StudGold" : "Stud", 14f, y + Reading.Of(size) * 0.62f, 1.05f);
                stud.color = has ? Color.white : new Color(1f, 1f, 1f, 0.35f);
                string perk = MasteryRules.Perk(kind, each);
                int name = perk.IndexOf(':') + 1;
                string first = has ? "#d9b45a" : "#b3a99e", rest = has ? "#f6efe2" : "#9a9188";
                y += Lines(body, 36f, y, wide - 44f, $"<color={first}>{perk.Substring(0, name)}</color><color={rest}>{perk.Substring(name)}</color>", size, UiKit.Soft) + 10f;
            }

            return y;
        }

        /// <summary>Words on as many lines as they need. Returns how much height that is.</summary>
        private static float Lines(Transform parent, float x, float y, float wide, string words, int size, Color colour, bool title = false)
        {
            Text text = UiKit.Words(parent, "Words", size, TextAnchor.UpperLeft, colour, title);
            text.text = words;
            UiKit.At(text.rectTransform, x, y, wide, 30f);
            float high = text.preferredHeight;
            UiKit.At(text.rectTransform, x, y, wide, high);
            return high;
        }

        // ------------------------------------------------------------ Blessings and records

        private void LayBlessings(RectTransform column)
        {
            const float side = 28f, wide = BlessedWide - side * 2f;
            RectTransform body = _blessings.Scroll(column, side, Top + 4f, wide, Room - 4f);
            float y = 0f;
            foreach (Blessing blessing in BlessingRules.Each(Blessed.Held))
            {
                BlessingRules.Entry entry = BlessingRules.Of(blessing);
                Color colour = Color.Lerp(BlessingRules.Colour(entry.Kind), Color.white, 0.2f);
                UiKit.Sign(body, "Stud", 12f, y + Reading.Of(22) * 0.62f, 1.2f).color = colour;
                y += Lines(body, 34f, y, wide - 40f, entry.Name, 22, colour, true) + 2f;
                y += Lines(body, 34f, y, wide - 40f, entry.Text, 20, UiKit.Soft) + 18f;
            }

            if (Blessed.Held == 0)
            {
                y += Lines(body, 4f, y, wide - 8f, "None now.", 21, UiTheme.Parchment) + 10f;
            }

            y += Lines(body, 4f, y, wide - 8f, "Altars in the dungeon offer one of three. A blessing lasts until you leave the dungeon or die.", 19, UiKit.Quiet);
            _blessings.Reach(y);
        }

        private void LayRecords(RectTransform column)
        {
            const float side = 28f, wide = RecordsWide - side * 2f - 8f;
            RectTransform body = _records.Scroll(column, side, Top, wide, Room);
            float y = 0f, high = Reading.Of(21) + 23f;
            foreach ((string label, string value) in HubRecords.Lines(Screens.Save))
            {
                Text name = UiKit.Words(body, "Record", 21, TextAnchor.MiddleLeft, UiKit.Soft), count = UiKit.Words(body, "Count", 21, TextAnchor.MiddleRight, UiKit.Bright);
                name.horizontalOverflow = count.horizontalOverflow = HorizontalWrapMode.Overflow;
                name.text = label;
                count.text = value;
                UiKit.At(name.rectTransform, 6f, y, wide - 12f, high);
                if (name.preferredWidth + count.preferredWidth + 24f > wide - 12f)
                {
                    // A great sum stands under its name rather than over it.
                    y += high - 12f;
                }

                UiKit.At(count.rectTransform, 6f, y, wide - 12f, high);
                y += high;
                UiKit.At(UiKit.Fill(body, "Line", new Color(1f, 0.95f, 0.85f, 0.07f)).rectTransform, 6f, y - 1f, wide - 12f, 1f);
            }

            _records.Reach(y);
        }
    }
}

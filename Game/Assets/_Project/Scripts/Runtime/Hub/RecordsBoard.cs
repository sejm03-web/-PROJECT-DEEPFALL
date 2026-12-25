using System;
using System.Collections.Generic;
using System.Linq;
using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.Progression;
using Deepfall.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.Hub
{
    /// <summary>
    /// The board of records in the hub (0.5.4): expeditions, escapes, bosses beaten, coin and loot brought home and more, from
    /// your save. As the mirror (0.18.3) it shows who you play, how far your weapons are mastered and the capes you have earned.
    /// </summary>
    public sealed class RecordsBoard : HubMenu
    {
        [Tooltip("Only the mirror has one.")]
        [SerializeField, Deepfall.Core.Optional] private CapeStand stand;
        [Tooltip("The mirror (0.18.3): who you are, your cape and your weapons' finish. Otherwise, the records.")]
        [SerializeField] private bool looks;

        private enum Page
        {
            Character,
            Mastery,
            Capes,
        }

        private const float Side = 52f, Top = 122f, PictureWide = 480f, PictureHigh = 712f;

        private Page _page;
        private FigurePreview _figure;
        private MasteryKind _kind;

        public bool IsMirror => looks;

        public bool HasStand => stand != null;

        protected override string Title => looks ? "Mirror" : "Records";
        protected override Vector2 Board => looks ? new Vector2(1560f, 960f) : new Vector2(1180f, 124f + 104f + Rows * RecordHigh);
        protected override string Shows => looks ? $"{Hub.Character} {Hub.Data.capeWorn} {Hub.Data.capes.Count}" : string.Join(",", HubRecords.Lines(Hub.Records).Select(line => line.value));

        public void Configure(HubController hub, CapeStand stand, bool mirror)
        {
            Hub = hub;
            this.stand = stand;
            looks = mirror;
        }

        private void Start()
        {
            if (looks)
            {
                stand.Show(Hub.WornCape);
            }
        }

        public override string GetPrompt(PlayerInteractor interactor) => looks ? "Mirror: your character, cape and weapons" : "Records";

        /// <summary>Turns to your capes.</summary>
        public void ShowCapes() => Turn(Page.Capes);

        /// <summary>Turns to who you play (0.12.3).</summary>
        public void ShowCharacters() => Turn(Page.Character);

        /// <summary>Turns to weapon mastery (0.17.9).</summary>
        public void ShowMastery() => Turn(Page.Mastery);

        private void Turn(Page page)
        {
            _page = page;
            Stage(true);
            Refill(true);
        }

        /// <summary>Lights whoever the page shows, and only them.</summary>
        private void Stage(bool shown)
        {
            if (!looks)
            {
                return;
            }

            stand.Preview(shown && _page == Page.Capes);
            stand.Show(Hub.WornCape);
            if (_figure != null)
            {
                _figure.Trying = 0;
                if (shown)
                {
                    // The inventory takes its own shape again as it opens.
                    _figure.Frame((PictureWide - 6f) / (PictureHigh - 6f));
                }

                _figure.Show(shown && _page == Page.Character);
            }
        }

        protected override void Opened(PlayerInteractor interactor)
        {
            InventoryScreen screen = interactor.GetComponentInChildren<InventoryScreen>(true);
            _figure = screen != null ? screen.Preview : null;
            Stage(true);
        }

        protected override void Closed() => Stage(false);

        protected override void EachFrame()
        {
            // The figure beside the mirror wears what you wear.
            if (looks && !IsOpen)
            {
                stand.Show(Hub.WornCape);
            }
        }

        protected override void Fill(MenuPage page, RectTransform body)
        {
            if (!looks)
            {
                FillRecords(body, page.Wide);
                return;
            }

            float wide = page.Wide - Side * 2f - PictureWide - 40f;
            page.Controls.Choice(body, Side, Top, wide, new[] { "Character", "Mastery", "Capes" }, () => (int)_page, i =>
            {
                if (i != (int)_page)
                {
                    Turn((Page)i);
                }
            });
            const float under = Top + UiControls.High + 20f;
            float room = page.High - 104f - under;
            switch (_page)
            {
                case Page.Character:
                    FillCharacters(page, body, under, wide, room);
                    break;
                case Page.Mastery:
                    FillMastery(page, body, under, page.Wide - Side * 2f, room);
                    break;
                default:
                    FillCapes(page, body, under, wide, room);
                    break;
            }
        }

        /// <summary>What a camera sees, as large as fits in a frame at the right of the board, with a name at its top.</summary>
        private static Text Seen(MenuPage page, RectTransform body, Func<Texture> picture)
        {
            RectTransform box = UiParts.Card(body, page.Wide - Side - PictureWide, Top, PictureWide, PictureHigh);
            var image = UiKit.Rect("Seen", box).gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            page.Controls.Look(() =>
            {
                Texture now = picture();
                image.enabled = now != null;
                if (now != null && image.texture != now)
                {
                    image.texture = now;
                    float scale = Mathf.Min((PictureWide - 6f) / now.width, (PictureHigh - 6f) / now.height);
                    float wide = now.width * scale, high = now.height * scale;
                    UiKit.At(image.rectTransform, (PictureWide - wide) * 0.5f, (PictureHigh - high) * 0.5f, wide, high);
                }
            });
            Text name = UiKit.Shaded(UiKit.Words(box, "Name", 25, TextAnchor.MiddleCenter, UiTheme.Parchment, true));
            UiKit.At(name.rectTransform, 20f, 16f, PictureWide - 40f, 40f);
            UiKit.Frame(box, "Frame");
            return name;
        }

        /// <summary>A row to press, with what it does on a button's face at its right, both lit together.</summary>
        private static RectTransform Pressed(MenuPage page, RectTransform list, float y, float wide, float high, string act, bool can, bool chosen, Action press, Action<bool> over)
        {
            const float button = 132f;
            RectTransform card = UiParts.Card(list, 2f, y, wide - 4f, high);
            Image wash = UiKit.Fill(card, "Wash", Color.clear);
            UiKit.Stretch(wash.rectTransform);
            Image face = null;
            Text label = UiParts.Line(card, wide - button - 26f, 0f, button, high, act, 20, chosen ? UiTheme.Gold : UiKit.Quiet, TextAnchor.MiddleCenter);
            if (can)
            {
                Destroy(label.gameObject);
                RectTransform rect = UiKit.At(UiKit.Button(card, act, act), wide - button - 26f, (high - 42f) * 0.5f, button, 42f);
                face = rect.GetComponentInChildren<Image>();
                label = rect.GetComponentInChildren<Text>();
            }

            void Light(bool on)
            {
                wash.color = chosen ? new Color(UiTheme.Gold.r, UiTheme.Gold.g, UiTheme.Gold.b, 0.07f) : on ? new Color(1f, 0.92f, 0.76f, 0.05f) : Color.clear;
                if (face != null)
                {
                    UiKit.Light(face, label, on);
                }
            }

            Light(false);
            page.Controls.Area(card, press, on =>
            {
                Light(on);
                over(on);
            }, () => can);
            return card;
        }

        // ------------------------------------------------------------ Who you play

        private void FillCharacters(MenuPage page, RectTransform body, float y, float wide, float room)
        {
            Text name = Seen(page, body, () => _figure != null ? _figure.Picture : null);
            int playing = Deepfall.Net.CoopAvatar.OwnFace(Hub.Character) + 1;
            void Name(int who) => name.text = who >= 1 && who <= CharacterRules.All.Count ? CharacterRules.All[who - 1].Name : string.Empty;
            Name(playing);
            if (_figure != null)
            {
                _figure.Trying = 0;
            }

            RectTransform list = page.Controls.Scroll(body, Side, y, wide - 18f, room);
            float down = 0f, across = wide - 18f, words = across - 210f, high = 44f + (Reading.Of(20) + 6f) * 2f + 14f;
            for (int i = 1; i <= CharacterRules.All.Count; i++)
            {
                int who = i;
                Character person = CharacterRules.All[i - 1];
                bool chosen = Hub.Character == i;
                RectTransform card = Pressed(page, list, down, across, high, chosen ? "Chosen" : "Choose", !chosen, chosen, () =>
                {
                    Hub.Play(who);
                    Refill();
                }, on =>
                {
                    if (_figure != null)
                    {
                        _figure.Trying = on ? who : 0;
                    }

                    Name(on ? who : playing);
                });
                UiParts.Line(card, 24f, 8f, words, 36f, person.Name, 24, playing == i ? UiTheme.Gold : UiTheme.Parchment, TextAnchor.MiddleLeft, true);
                UiParts.Line(card, 24f, 44f, words, high - 50f, person.About, 20, UiKit.Soft, TextAnchor.UpperLeft);
                UiParts.Edge(card);
                down += high + 10f;
            }

            down += 6f + UiParts.Lines(list, 6f, down + 6f, across - 12f, "Everyone fights equally well: this changes your looks alone. Friends see your choice. A closed helm hides your face.", 19, UiKit.Quiet);
            page.Controls.Reach(down, Scrolled);
        }

        // ------------------------------------------------------------ Capes

        private void FillCapes(MenuPage page, RectTransform body, float y, float wide, float room)
        {
            Cape worn = Hub.WornCape;
            Text name = Seen(page, body, () => stand.Picture);
            void Say(Cape cape) => name.text = cape != null ? cape.Name : "Point at a cape to see it";
            stand.Show(worn);
            Say(worn);
            RectTransform list = page.Controls.Scroll(body, Side, y, wide - 18f, room);
            float down = 0f, across = wide - 18f, first = Reading.Of(22) + 6f, second = Reading.Of(19) + 5f, high = Mathf.Max(66f, first + second + 14f);
            foreach (Cape cape in CapeRules.All)
            {
                Cape each = cape;
                bool earned = CapeRules.Earned(Hub.Data, cape), wears = cape == worn;
                RectTransform card = Pressed(page, list, down, across, high, !earned ? "Locked" : wears ? "Take off" : "Wear", earned, wears, () =>
                {
                    Hub.WearCape(wears ? null : each);
                    Refill();
                }, on =>
                {
                    stand.Show(on ? each : worn);
                    Say(on ? each : worn);
                });
                RectTransform cloth = UiKit.At(UiKit.Fill(card, "Cloth", Dyed(cape.Cloth, earned)).rectTransform, 18f, 12f, 40f, high - 24f);
                UiKit.At(UiKit.Fill(cloth, "Trim", Dyed(cape.Trim, earned)).rectTransform, 0f, high - 31f, 40f, 7f);
                float left = 80f, words = across - left - 180f, top = (high - first - second) * 0.5f;
                UiParts.Line(card, left, top, words * 0.52f, first, cape.Name, 22, wears ? UiTheme.Gold : earned ? UiTheme.Parchment : UiKit.Quiet, TextAnchor.MiddleLeft, true);
                UiParts.Line(card, left + words * 0.54f, top, words * 0.46f, first, cape.Bonus, 20, earned ? UiKit.Bright : UiKit.Quiet);
                UiParts.Line(card, left, top + first, words, second, FeatText(cape, earned), 19, earned ? UiKit.Soft : UiKit.Quiet);
                UiParts.Edge(card, !earned);
                down += high + 8f;
            }

            page.Controls.Reach(down - 8f, Scrolled);
        }

        private static Color Dyed(Color colour, bool earned) => earned ? colour : Color.Lerp(colour, new Color(0.1f, 0.1f, 0.1f), 0.6f);

        private string FeatText(Cape cape, bool earned)
        {
            if (earned)
            {
                return cape.Feat + ": done";
            }

            (int done, int needed) = CapeRules.Progress(Hub.Data, cape);
            return needed <= 1 ? cape.Feat
                : cape.SellBonus > 0f ? $"{cape.Feat}: {Money.Rich(done)}"
                : $"{cape.Feat}: {done} of {needed}";
        }

        // ------------------------------------------------------------ Mastery

        private void FillMastery(MenuPage page, RectTransform body, float y, float wide, float room)
        {
            const float list = 420f, gap = 44f, step = 111f;
            for (int i = 0; i < MasteryRules.Kinds; i++)
            {
                CharacterPage.Row(page.Controls, body, (MasteryKind)i, Side, y + i * step, list, step - 7f, (MasteryKind)i == _kind, kind =>
                {
                    _kind = kind;
                    Refill(true);
                });
            }

            float left = Side + list + gap, across = wide - list - gap;
            int rank = Mastered.Rank(_kind);
            float points = Mastered.Points(_kind);
            UiParts.Head(body, left, y, across, MasteryRules.Name(_kind), $"Rank {rank} of {MasteryRules.MaxRank}");
            CharacterPage.Picture(body, _kind, left, y + UiParts.HeadHigh, 400f, 150f, false);
            float beside = left + 430f, wideBeside = across - 430f, top = y + UiParts.HeadHigh;
            CharacterPage.Ranks(body, beside + 14f, top + 26f, rank);
            var bar = new UiBar(body, "Bar", wideBeside, 26, UiTheme.Hex(0xb98a34));
            UiKit.At(bar.Rect, beside, top + 56f, wideBeside, 26f);
            bar.Share(MasteryRules.Share(points));
            bar.Words.text = rank >= MasteryRules.MaxRank ? "Mastered" : $"{(int)points:N0} of {MasteryRules.For(rank + 1):N0} to rank {rank + 1}";
            UiParts.Line(body, beside, top + 92f, wideBeside, 58f, "Harder foes and higher danger teach more.", 20, UiKit.Quiet, TextAnchor.UpperLeft);

            top += 178f;
            float foot = y + room;
            if (rank >= MasteryRules.MaxRank)
            {
                foot -= 64f;
                UiParts.Line(body, left, foot + 18f, across - 190f, 42f, "Show the master's finish on your weapon", 21, UiKit.Bright);
                page.Controls.Switch(body, left + across - 160f, foot + 20f, () => Mastered.Shows(_kind), on => Hub.ShowMastery(_kind, on));
            }

            RectTransform perks = page.Controls.Scroll(body, left, top, across - 18f, foot - top);
            float down = CharacterPage.Perks(perks, _kind, 0f, across - 18f, 21) + 10f;
            down += UiParts.Lines(perks, 4f, down, across - 26f, "Fight with a weapon to learn it. What you learn is kept even if you die.", 20, UiKit.Quiet);
            page.Controls.Reach(down, Scrolled);
        }

        // ------------------------------------------------------------ Records

        private float Rows => Mathf.Ceil(HubRecords.Lines(Hub.Records).Count * 0.5f);
        private static float RecordHigh => Reading.Of(22) + 30f;

        private void FillRecords(RectTransform body, float across)
        {
            const float gap = 72f;
            List<(string label, string value)> lines = HubRecords.Lines(Hub.Records);
            int rows = (int)Rows;
            float wide = (across - Side * 2f - gap) * 0.5f, high = RecordHigh;
            for (int i = 0; i < lines.Count; i++)
            {
                float x = Side + i / rows * (wide + gap), y = Top + i % rows * high;
                UiParts.Line(body, x + 6f, y, wide * 0.6f, high, lines[i].label, 22, UiKit.Soft);
                UiParts.Line(body, x + wide * 0.5f, y, wide * 0.5f - 6f, high, lines[i].value, 23, UiKit.Bright, TextAnchor.MiddleRight);
                UiKit.At(UiKit.Fill(body, "Line", new Color(1f, 0.95f, 0.85f, 0.08f)).rectTransform, x, y + high - 1f, wide, 1f);
            }
        }
    }
}

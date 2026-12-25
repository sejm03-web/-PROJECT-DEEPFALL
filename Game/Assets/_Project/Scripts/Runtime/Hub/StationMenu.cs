using System.Linq;
using Deepfall.Audio;
using Deepfall.Items;
using Deepfall.Progression;
using Deepfall.UI;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>
    /// The menu every station shares (0.10.2): the place on the left, and what can be made there on the right (0.19.5), some
    /// of it only once its area is better.
    /// </summary>
    public abstract class StationMenu : HubMenu
    {
        private const float Side = 48f, Top = 124f, PlaceWide = 420f, Gap = 44f, Edge = 18f;

        [Tooltip("What can be made here, some of it only once the area has been upgraded.")]
        [SerializeField] private Recipe[] recipes = new Recipe[0];

        public abstract Station Station { get; }
        public Recipe[] Recipes => recipes;

        /// <summary>What the place is for.</summary>
        protected abstract string Words { get; }

        /// <summary>Reputation, for those who keep one.</summary>
        protected virtual string Aside => string.Empty;

        protected override Vector2 Board => new Vector2(1640f, 900f);

        protected override string Shows => $"{Hub.StationLevel(Station)} {Hub.Purse} {Aside}";

        /// <summary>Anything done here besides making things, laid out from the top of the list. Returns how far down it reaches.</summary>
        protected virtual float FillWork(MenuPage page, RectTransform list, float wide) => 0f;

        protected override void Fill(MenuPage page, RectTransform body)
        {
            Area area = StationRules.AreaOf(Station);
            int level = Hub.StationLevel(Station);
            float foot = page.High - 104f;
            // The words first: the picture has what room they leave.
            RectTransform words = UiKit.Rect("About", body);
            UiParts.Head(words, 0f, 0f, PlaceWide, $"Level {level} of {AreaRules.MaxLevel}");
            float down = UiParts.HeadHigh + 2f;
            down += UiParts.Lines(words, 0f, down, PlaceWide, Words, 21, UiTheme.Parchment) + 12f;
            if (!string.IsNullOrEmpty(Aside))
            {
                down += UiParts.Lines(words, 0f, down, PlaceWide, Aside + ".", 20, UiKit.Soft) + 12f;
            }

            down += UiParts.Lines(words, 0f, down, PlaceWide, "Materials are taken from your stash first, then your backpack and pouch.", 20, UiKit.Quiet) + 12f;
            if (level < AreaRules.MaxLevel)
            {
                down += UiParts.Lines(words, 0f, down, PlaceWide, "Upgrade the area at the sign outside.", 20, UiKit.Quiet) + 12f;
            }

            float picture = Mathf.Clamp(foot - 40f - down - 22f - Top, 150f, 276f);
            UiParts.Photo(body, PlaceArt.Area(area, Mathf.Max(level, AreaRules.StartLevel(area))), Side, Top, PlaceWide, picture, AreaRules.Name(area));
            UiKit.At(words, Side, Top + picture + 22f, PlaceWide, down);
            UiParts.Line(body, Side, foot - 36f, PlaceWide, 32f, $"Purse   {Money.Rich(Hub.Purse)}", 23, UiKit.Soft);

            const float left = Side + PlaceWide + Gap;
            float wide = page.Wide - left - Side - 20f;
            RectTransform list = page.Controls.Scroll(body, left, Top, wide, foot - Top);
            float y = FillWork(page, list, wide);
            if (y > 0f)
            {
                UiParts.Head(list, Edge, y + 10f, wide - Edge * 2f, "Make");
                y += UiParts.HeadHigh + 16f;
            }

            foreach (Recipe recipe in recipes)
            {
                y += Row(page, list, recipe, y, wide) + 12f;
            }

            page.Controls.Reach(y, Scrolled);
        }

        /// <summary>One thing that can be made: what it is, what it takes and how often. Returns its height.</summary>
        private float Row(MenuPage page, RectTransform list, Recipe recipe, float y, float wide)
        {
            const float tile = 78f, left = Edge + tile + 20f, small = 46f, buttons = 320f;
            float name = Reading.Of(23) + 6f, line = Reading.Of(19) + 3f, takes = Mathf.Max(small, line * 2f);
            bool open = Hub.StationLevel(Station) >= recipe.level;
            float high = open ? 12f + name + 6f + takes + 14f : tile + 24f;
            RectTransform card = UiParts.Card(list, 2f, y + 2f, wide - 4f, high);
            UiTile shows = UiParts.Tile(card, Edge, (high - tile) * 0.5f, tile, tile, new ItemStack(recipe.output, 1));
            string made = recipe.outputCount > 1 ? $"{recipe.outputCount} {recipe.output.displayName}" : recipe.output.displayName;
            if (!open)
            {
                shows.Rect.gameObject.AddComponent<CanvasGroup>().alpha = 0.45f;
                UiKit.Sign(card, "Lock", Edge + tile * 0.5f, high * 0.5f, 1.1f);
                UiParts.Line(card, left, high * 0.5f - name, wide - left - Edge, name, made, 23, UiKit.Quiet);
                UiParts.Line(card, left, high * 0.5f + 2f, wide - left - Edge, line + 4f, $"Needs the {AreaRules.Name(StationRules.AreaOf(Station))} at level {recipe.level}", 20, UiKit.Quiet);
                UiParts.Edge(card, true);
                return high + 4f;
            }

            float room = wide - left - buttons - Edge - 10f;
            UiParts.Line(card, left, 12f, room, name, made, 23, Color.Lerp(Rarity.Colour(recipe.output.rarity), Color.white, 0.35f));
            var needs = recipe.ingredients.Select(each => (Item: each.item, Words: $"{each.count} {each.item.displayName}", Has: Hub.CountOwned(each.item).ToString(), Enough: Hub.CountOwned(each.item) >= each.count)).ToList();
            if (recipe.copper > 0)
            {
                needs.Add((UiParts.Coins(Hub, recipe.copper), Money.Words(recipe.copper), Money.Words(Hub.Purse), Hub.Purse >= recipe.copper));
            }

            float step = Mathf.Min(214f, room / needs.Count), at = left, row = 12f + name + 6f;
            foreach ((ItemDefinition item, string words, string has, bool enough) in needs)
            {
                UiParts.Tile(card, at, row + (takes - small) * 0.5f, small, small, item != null ? new ItemStack(item, 1) : null);
                float text = at + small + 10f, each = step - small - 16f, first = row + (takes - line * 2f) * 0.5f;
                UiParts.Line(card, text, first, each, line, words, 19, UiTheme.Parchment);
                UiParts.Line(card, text, first + line, each, line, "You have " + has, 19, enough ? UiKit.Quiet : UiParts.Short);
                at += step;
            }

            int most = recipe.Times(Hub.CountOwned, Hub.Purse);
            float x = wide - 4f - Edge - buttons, middle = (high - 46f) * 0.5f;
            page.Button(card, "Make", x, middle, 104f, 46f, () => Make(recipe, 1), most >= 1);
            page.Button(card, "x5", x + 112f, middle, 74f, 46f, () => Make(recipe, 5), most >= 5);
            page.Button(card, most > 1 ? $"All (x{most})" : "All", x + 194f, middle, 126f, 46f, () => Make(recipe, most), most > 1);
            UiParts.Edge(card);
            return high + 4f;
        }

        private void Make(Recipe recipe, int times)
        {
            GameAudio.Play2D(SoundChoice.Work(Station), 0.9f);
            Hub.TryCraft(recipe, Station, times);
            Refill();
        }
    }
}

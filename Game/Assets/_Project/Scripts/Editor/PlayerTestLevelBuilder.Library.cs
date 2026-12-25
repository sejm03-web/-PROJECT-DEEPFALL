using Deepfall.Hub;
using Deepfall.Items;
using Deepfall.Combat;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>The Library (0.11.8): Ansel among his books, and what his stories ask for and pay.</summary>
    public static partial class PlayerTestLevelBuilder
    {
        private static void CreateStoryItems(ItemSet set)
        {
            CreateGateKey();
            set.Story = new[]
            {
                QuestItem("Expedition Journal", "The surveyor's hand grows worse towards the end. For Ansel.", 1, 2, new Color(0.4f, 0.28f, 0.17f)),
                QuestItem("Halloran's Seal", "Cold, and heavier than it should be. For Ansel.", 1, 1, new Color(0.55f, 0.4f, 0.16f)),
                QuestItem("Waterlogged Hymnal", "It opens at the same page, however you hold it. For Ansel.", 1, 2, new Color(0.45f, 0.2f, 0.18f)),
                QuestItem("Garrison Roll", "Two hundred names, most of them struck out. For Ansel.", 2, 1, new Color(0.7f, 0.62f, 0.46f)),
                QuestItem("Commander's Signet", "Worn smooth on one side by a thumb. For Ansel.", 1, 1, new Color(0.5f, 0.53f, 0.58f)),
            };

            ItemDefinition lantern = Trinket("Surveyor's Lantern", "Carried by the first people to map the dungeon. It leans towards the way out. The exit room is marked on your map as you arrive on a floor.", AccessoryEffect.Pathfinder, ItemRarity.Legendary, 15000, new Color(0.64f, 0.47f, 0.13f));
            ItemDefinition requiem = Traited("Requiem", ConfigureCutlass, 1, 3, ItemRarity.Legendary, 18000, w =>
            {
                w.undeadDamageMultiplier = 2f;
                w.perfectBlockRestores = true;
                w.traitDescription = "Legendary: double damage to the undead, and a perfect block refills your guard. " + w.traitDescription;
            });
            requiem.description = "The choirmaster's sword. It hums, very faintly, a note below hearing.";
            ItemDefinition word = Traited("Garrison's Word", ConfigureMusket, 5, 1, ItemRarity.Legendary, 20000, w =>
            {
                w.firearm.damage *= 1.3f;
                w.firearm.impact *= 1.5f;
                foreach (ReloadStage stage in w.firearm.reloadStages)
                {
                    // No step so short that the hands can't be followed.
                    stage.duration = Mathf.Max(0.9f, stage.duration * 0.8f);
                }

                w.traitDescription = "Legendary: hits harder, staggers more, and loads a fifth faster.";
            });
            word.description = "The last sentry's musket, kept clean for eleven years.";
            LinkAmmunition(word.weapon, set.Powder);
            set.StoryRewards = new[] { lantern, requiem, word };
            foreach (ItemDefinition item in set.StoryRewards)
            {
                UnityEditor.EditorUtility.SetDirty(item);
            }
        }

        private static void BuildLibrary(Transform plaza, HubController controller, Deepfall.Net.HideoutShare hideout, LevelMaterials m)
        {
            Transform area = OpenArea(plaza, "Library", Progression.Area.Library, 1f, controller, hideout, m);
            House(area, 1f, m.Banner, m);
            GameObject desk = Block("Desk", area, new Vector3(12.5f, 0f, -0.9f), new Vector3(13.15f, 0.95f, 0.9f), m.Wood);
            DressBlock(desk, "Furniture/Desk", new Vector3(1.8f, 0.95f, 0.65f), -90f);
            var story = desk.AddComponent<StoryDesk>();
            Assign(story, "hub", controller);
            Prop(area, "Clutter/Book_Open", new Vector3(12.75f, 0.97f, 0.1f), -90f);
            Prop(area, "Clutter/Scroll_Stack", new Vector3(12.82f, 0.97f, -0.6f), 20f);
            Prop(area, "Lamps/Candlestick", new Vector3(12.85f, 0.97f, 0.65f), 0f, lit: true);

            Transform books = Group("Books", area);
            Bookcase(books, new Vector3(BayFar - 0.3f, 0f, -2.55f), -90f, 2.1f, 1, m);
            Bookcase(books, new Vector3(BayFar - 0.3f, 0f, 2.55f), -90f, 2.1f, 2, m);
            Bookcase(books, new Vector3(11.6f, 0f, 3.7f), 180f, 2.6f, 3, m);
            Bookcase(books, new Vector3(11.6f, 0f, -3.7f), 0f, 2.6f, 4, m);
            Prop(area, "Clutter/Book_Big_DeepRed", new Vector3(10.3f, 0f, 2.7f), 35f);
            Prop(area, "Clutter/Book_Big_Brown", new Vector3(10.35f, 0.14f, 2.72f), 80f);
            Prop(area, "Furniture/Chair", new Vector3(10.2f, 0f, -2.4f), 60f, solid: true);
            CreatePointLight("LibraryLight", area, new Vector3(12f, 2.6f, 0f), 7f, 2.6f);
            Npc(area, "Ansel the Scholar", "The Library: stories of what lies below", story, new Vector3(13.55f, 0f, 0f), -90f, m.Rag, m.Cloth, m);
            SettleArea(area.parent, 1f);
        }

        /// <summary>Shelves full of books of every height, built here so they are there with or without the art pack.</summary>
        private static void Bookcase(Transform parent, Vector3 at, float yaw, float width, int seed, LevelMaterials m)
        {
            Transform shelf = Group("Bookcase", parent);
            shelf.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            Block("Back", shelf, new Vector3(-width / 2f, 0f, -0.2f), new Vector3(width / 2f, 2.7f, -0.12f), m.OldWood);
            foreach (float x in new[] { -width / 2f, width / 2f })
            {
                Block("Side", shelf, new Vector3(x - 0.05f, 0f, -0.2f), new Vector3(x + 0.05f, 2.75f, 0.2f), m.Wood);
            }

            Material[] covers = { m.Leather, m.Rag, m.Banner, m.TrainerBlue, m.Cloth, m.Root };
            var random = new System.Random(seed);
            for (int row = 0; row < 6; row++)
            {
                float y = row * 0.52f + 0.06f;
                NoCollider(Block("Board", shelf, new Vector3(-width / 2f, y - 0.05f, -0.18f), new Vector3(width / 2f, y, 0.2f), m.Wood));
                if (row == 5)
                {
                    break;
                }

                float x = -width / 2f + 0.08f;
                while (x < width / 2f - 0.2f)
                {
                    // In runs of one colour, which keeps the shapes few.
                    float run = 0.12f + (float)random.NextDouble() * 0.3f, high = 0.26f + (float)random.NextDouble() * 0.16f;
                    run = Mathf.Min(run, width / 2f - 0.08f - x);
                    if (random.NextDouble() < 0.86)
                    {
                        NoCollider(Block("Books", shelf, new Vector3(x, y, -0.11f), new Vector3(x + run - 0.02f, y + high, 0.1f + (float)random.NextDouble() * 0.05f), covers[random.Next(covers.Length)]));
                    }

                    x += run;
                }
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Small faceted models built in code, for the pictures of items no art pack has a model for (0.6.16). Each is made
    /// facing the camera: x to the right, y up, the viewer on the -z side. Sizes are only relative.
    /// </summary>
    public sealed class ItemShapes
    {
        private static readonly Color Iron = new Color(0.46f, 0.47f, 0.5f);
        private static readonly Color DarkIron = new Color(0.27f, 0.27f, 0.3f);
        private static readonly Color Wood = new Color(0.36f, 0.22f, 0.12f);
        private static readonly Color DarkWood = new Color(0.24f, 0.15f, 0.09f);
        private static readonly Color Leather = new Color(0.38f, 0.23f, 0.13f);
        private static readonly Color Linen = new Color(0.72f, 0.66f, 0.54f);
        private static readonly Color Gold = new Color(0.64f, 0.47f, 0.13f);
        private static readonly Color Brass = new Color(0.5f, 0.34f, 0.14f);
        private static readonly Color Silver = new Color(0.5f, 0.53f, 0.58f);
        private static readonly Color Copper = new Color(0.48f, 0.24f, 0.13f);
        private static readonly Color BoneWhite = new Color(0.78f, 0.72f, 0.58f);

        private readonly Transform _root;
        private readonly Shader _shader = Shader.Find("Universal Render Pipeline/Lit");
        private readonly Dictionary<Color, Material> _materials = new Dictionary<Color, Material>();
        private readonly List<Vector3> _points = new List<Vector3>();

        private ItemShapes(Transform root) => _root = root;

        /// <summary>Builds the shape for an item (by asset name), or null if there is none.</summary>
        public static GameObject Build(string item)
        {
            var root = new GameObject(item);
            if (new ItemShapes(root.transform).Make(item))
            {
                return root;
            }

            Object.DestroyImmediate(root);
            return null;
        }

        private bool Make(string item)
        {
            switch (item)
            {
                case "Club": Club(Wood, false); return true;
                case "WeightedClub": Club(DarkWood, true); return true;
                case "Dagger": Dagger(Iron, false); return true;
                case "SerratedDagger": Dagger(new Color(0.38f, 0.37f, 0.38f), true); return true;
                case "WarHammer": Hammer(DarkIron, Wood, Iron); return true;
                case "HallowedWarHammer": Hammer(Silver, DarkWood, Gold); return true;
                case "ThrowingKnife":
                    Blade(Iron, 0.05f, (0f, 0.09f, 0.09f), (0.5f, 0.17f, 0.17f), (1.05f, 0f, 0f));
                    Turned(DarkIron, 6, Vector3.zero, (0.06f, -0.6f), (0.07f, -0.55f), (0.055f, 0f), (0.1f, 0.02f), (0.1f, 0.08f), (0f, 0.09f));
                    Ring(DarkIron, new Vector3(0f, -0.7f, 0f), 0.09f, 0.028f, Quaternion.identity);
                    return true;
                case "ThrowingAxe": Axe(); return true;
                case "BattleAxe": Axe(); return true;
                case "Javelin": Spear(0.035f, 0.1f, 0.42f, 3.6f, false); return true;
                case "HuntingSpear": Spear(0.05f, 0.17f, 0.62f, 4.2f, true); return true;
                case "Rock": Rock(new Color(0.4f, 0.38f, 0.36f), Vector3.zero, new Vector3(1f, 0.78f, 0.9f), 11); return true;
                case "Whetstone":
                    Brick(new Color(0.42f, 0.44f, 0.45f), Vector3.zero, new Vector3(1.5f, 0.32f, 0.55f), 0.9f, Quaternion.Euler(-32f, 28f, 12f));
                    Brick(Leather, new Vector3(-0.32f, -0.12f, 0f), new Vector3(0.36f, 0.4f, 0.63f), 1f, Quaternion.Euler(-32f, 28f, 12f));
                    return true;
                case "IronIngot":
                    Brick(Iron, new Vector3(0f, 0f, 0f), new Vector3(1.5f, 0.42f, 0.75f), 0.76f, Quaternion.Euler(-30f, 32f, 0f));
                    return true;
                case "ScrapMetal": Scrap(); return true;
                case "CopperCoins": Coins(Copper, 5); return true;
                case "SilverCoins": Coins(Silver, 5); return true;
                case "GoldCoins": Coins(Gold, 7); return true;
                case "GoldRing": JewelRing(Gold, new Color(0.62f, 0.07f, 0.07f)); return true;
                case "Cat's-eyeStone": Pendant(DarkIron, new Color(0.72f, 0.62f, 0.12f), true); return true;
                case "Prospector'sLodestone": Lodestone(); return true;
                case "Wolf's-toothCharm": Tooth(true); return true;
                case "HoundFang": Tooth(false); return true;
                case "Abbot'sHandbell": Bell(); return true;
                case "Grave-saltPouch": Pouch(new Color(0.5f, 0.45f, 0.37f), Vector3.zero, 1f); return true;
                case "Firebomb": Firebomb(); return true;
                case "SmokeBomb": SmokeBomb(); return true;
                case "PowderGrenade": Grenade(); return true;
                case "HolyWater": HolyWater(); return true;
                case "Bandage": Bandage(); return true;
                case "Cloth": Folded(new Color(0.55f, 0.5f, 0.42f), new Color(0.46f, 0.41f, 0.34f), 3); return true;
                case "TannedHide": Hide(); return true;
                case "ArmourPatches": Patches(); return true;
                case "CleaningKit": CleaningKit(); return true;
                case "PowderandShot": PowderAndShot(); return true;
                case "Bitterroot": Bitterroot(); return true;
                case "StrongPotion": StrongPotion(); return true;
                case "GraveDust": GraveDust(); return true;
                case "Saltpetre": Saltpetre(); return true;
                case "Blackwood": Blackwood(); return true;
                default: return false;
            }
        }

        // ------------------------------------------------------------ Items

        private void Club(Color wood, bool banded)
        {
            Turned(Leather, 7, Vector3.zero, (0f, -1.42f), (0.12f, -1.4f), (0.12f, -1.3f), (0.085f, -1.26f), (0.09f, -0.6f), (0f, -0.59f));
            Turned(wood, 7, Vector3.zero, (0f, -0.61f), (0.085f, -0.6f), (0.11f, -0.1f), (0.2f, 0.5f), (0.25f, 1.05f), (0.21f, 1.36f), (0.1f, 1.46f), (0f, 1.47f));
            if (!banded)
            {
                return;
            }

            Turned(DarkIron, 7, Vector3.zero, (0.19f, 0.42f), (0.235f, 0.43f), (0.25f, 0.55f), (0.2f, 0.56f));
            Turned(DarkIron, 7, Vector3.zero, (0.23f, 0.98f), (0.29f, 0.99f), (0.28f, 1.14f), (0.22f, 1.15f));
            for (int i = 0; i < 5; i++)
            {
                float a = (i * 60f - 120f) * Mathf.Deg2Rad;
                Turned(Iron, 5, new Vector3(Mathf.Cos(a) * 0.23f, 0.78f, Mathf.Sin(a) * 0.23f), Quaternion.FromToRotation(Vector3.up, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a))),
                    (0.06f, 0f), (0f, 0.15f));
            }
        }

        private void Dagger(Color steel, bool serrated)
        {
            if (serrated)
            {
                Blade(steel, 0.05f, (0f, 0.13f, 0.13f), (0.2f, 0.14f, 0.17f), (0.22f, 0.14f, 0.1f), (0.4f, 0.14f, 0.17f), (0.42f, 0.14f, 0.1f), (0.6f, 0.135f, 0.16f), (0.62f, 0.13f, 0.09f),
                    (0.8f, 0.12f, 0.14f), (0.82f, 0.12f, 0.08f), (1.35f, 0f, 0f));
            }
            else
            {
                Blade(steel, 0.05f, (0f, 0.12f, 0.12f), (0.75f, 0.1f, 0.1f), (1.3f, 0f, 0f));
            }

            Brick(serrated ? DarkIron : Brass, new Vector3(0f, -0.02f, 0f), new Vector3(0.56f, 0.09f, 0.14f), 0.9f, Quaternion.identity);
            Turned(Leather, 7, Vector3.zero, (0f, -0.62f), (0.075f, -0.6f), (0.09f, -0.35f), (0.075f, -0.05f), (0f, -0.04f));
            Turned(serrated ? DarkIron : Brass, 7, Vector3.zero, (0f, -0.78f), (0.08f, -0.76f), (0.11f, -0.68f), (0.07f, -0.6f), (0f, -0.59f));
        }

        private void Hammer(Color head, Color haft, Color trim)
        {
            Turned(haft, 7, Vector3.zero, (0f, -1.1f), (0.075f, -1.09f), (0.075f, 1.12f), (0f, 1.13f));
            Turned(Leather, 7, Vector3.zero, (0.09f, -0.95f), (0.095f, -0.94f), (0.095f, -0.35f), (0.09f, -0.34f));
            Turned(trim, 7, Vector3.zero, (0f, -1.22f), (0.1f, -1.2f), (0.11f, -1.08f), (0.07f, -1.02f));
            var across = Quaternion.Euler(0f, 0f, -90f);
            Brick(head, new Vector3(0f, 1.3f, 0f), new Vector3(0.34f, 0.44f, 0.34f), 1f, across);
            Brick(head, new Vector3(0.32f, 1.3f, 0f), new Vector3(0.36f, 0.24f, 0.36f), 1.25f, across);
            Brick(head, new Vector3(-0.32f, 1.3f, 0f), new Vector3(0.36f, 0.24f, 0.36f), 1.25f, Quaternion.Euler(0f, 0f, 90f));
            Brick(trim, new Vector3(0f, 1.3f, 0f), new Vector3(0.39f, 0.09f, 0.39f), 1f, across);
            Turned(trim, 6, new Vector3(0f, 1.46f, 0f), (0.1f, 0f), (0.08f, 0.1f), (0f, 0.24f));
        }

        private void Axe()
        {
            Turned(Wood, 7, Vector3.zero, (0f, -1.05f), (0.09f, -1.03f), (0.065f, -0.8f), (0.06f, 0.75f), (0f, 0.77f));
            Turned(Leather, 7, Vector3.zero, (0.075f, -0.85f), (0.082f, -0.84f), (0.078f, -0.4f), (0.07f, -0.39f));
            // The blade grows away from the haft, so it is made upright and turned on its side.
            Blade(Iron, 0.07f, new Vector3(0.02f, 0.5f, 0f), Quaternion.Euler(0f, 0f, -90f), (0f, 0.13f, 0.13f), (0.2f, 0.16f, 0.17f), (0.42f, 0.38f, 0.32f), (0.52f, 0.32f, 0.26f), (0.56f, 0.14f, 0.12f));
            Brick(DarkIron, new Vector3(-0.08f, 0.5f, 0f), new Vector3(0.26f, 0.26f, 0.2f), 0.9f, Quaternion.identity);
        }

        private void Spear(float haft, float wide, float tip, float length, bool crossbar)
        {
            float half = length * 0.5f;
            Turned(Wood, 6, Vector3.zero, (0f, -half), (haft, -half + 0.02f), (haft, half - tip), (0f, half - tip + 0.02f));
            Turned(DarkIron, 6, Vector3.zero, (haft, half - tip - 0.22f), (haft * 1.35f, half - tip - 0.2f), (haft * 1.5f, half - tip), (0f, half - tip + 0.04f));
            Turned(DarkIron, 6, Vector3.zero, (0f, -half - 0.12f), (haft * 1.2f, -half), (haft * 1.2f, -half + 0.12f), (haft, -half + 0.13f));
            Blade(Iron, 0.04f, new Vector3(0f, half - tip, 0f), Quaternion.identity, (0f, haft, haft), (tip * 0.3f, wide, wide), (tip, 0f, 0f));
            if (crossbar)
            {
                Brick(DarkIron, new Vector3(0f, half - tip - 0.1f, 0f), new Vector3(0.44f, 0.06f, 0.08f), 0.9f, Quaternion.identity);
                Turned(Leather, 6, Vector3.zero, (haft * 1.25f, -0.35f), (haft * 1.3f, -0.34f), (haft * 1.3f, 0.35f), (haft * 1.2f, 0.36f));
            }
        }

        private void Scrap()
        {
            Brick(DarkIron, new Vector3(-0.1f, -0.2f, 0.1f), new Vector3(1.1f, 0.08f, 0.7f), 0.85f, Quaternion.Euler(-38f, 20f, 8f));
            Brick(new Color(0.4f, 0.24f, 0.15f), new Vector3(0.22f, 0f, -0.1f), new Vector3(0.7f, 0.07f, 0.4f), 0.9f, Quaternion.Euler(-50f, -25f, -18f));
            for (int i = 0; i < 3; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, 0f, 35f + i * 48f);
                var at = new Vector3(-0.25f + i * 0.22f, 0.12f - i * 0.05f, -0.35f);
                Turned(Iron, 5, at, turn, (0f, -0.45f), (0.035f, -0.34f), (0.04f, 0.3f), (0.1f, 0.31f), (0.1f, 0.37f), (0f, 0.39f));
            }
        }

        private void Coins(Color metal, int count)
        {
            // A small heap, seen from above at a slant, with one coin leaning against it.
            var places = new[]
            {
                new Vector3(-0.36f, 0f, 0f), new Vector3(0.34f, 0f, 0.06f), new Vector3(0f, 0f, -0.4f), new Vector3(-0.08f, 0.13f, -0.1f), new Vector3(0.12f, 0.26f, -0.06f),
                new Vector3(0.44f, 0.13f, -0.14f), new Vector3(-0.02f, 0.39f, -0.1f),
            };
            Quaternion view = Quaternion.Euler(-42f, 0f, 0f);
            for (int i = 0; i < count; i++)
            {
                Quaternion turn = view * Quaternion.Euler(i * 5f - 8f, i * 37f, 6f - i * 4f);
                Vector3 at = view * places[i];
                Turned(metal, 12, at, turn, (0f, -0.055f), (0.36f, -0.055f), (0.38f, -0.03f), (0.38f, 0.03f), (0.36f, 0.055f), (0.29f, 0.055f), (0.28f, 0.035f), (0f, 0.035f));
                Turned(metal, 4, at, turn, (0.15f, 0.035f), (0.1f, 0.075f), (0f, 0.08f));
            }
        }

        private void JewelRing(Color metal, Color stone)
        {
            Quaternion turn = Quaternion.Euler(12f, 38f, -14f);
            Ring(metal, Vector3.zero, 0.55f, 0.1f, turn, 16);
            Vector3 top = turn * new Vector3(0f, 0.68f, 0f);
            Turned(metal, 8, top, turn, (0.1f, -0.1f), (0.24f, 0f), (0.24f, 0.08f), (0.18f, 0.09f));
            Turned(stone, 8, top, turn, (0.2f, 0.04f), (0.2f, 0.1f), (0.12f, 0.22f), (0f, 0.23f));
        }

        private void Pendant(Color metal, Color stone, bool slit)
        {
            Cord(new Vector3(0f, 0.95f, 0.05f), 0.42f, 0.55f, Leather);
            Ring(metal, new Vector3(0f, 0.42f, 0f), 0.09f, 0.035f, Quaternion.Euler(0f, 60f, 0f));
            Ring(metal, new Vector3(0f, -0.12f, 0f), 0.42f, 0.075f, Quaternion.identity, 12);
            Turned(stone, 10, new Vector3(0f, -0.12f, 0f), Quaternion.Euler(-90f, 0f, 0f), (0.4f, -0.02f), (0.38f, 0.08f), (0.22f, 0.2f), (0f, 0.24f));
            if (slit)
            {
                Blade(new Color(0.05f, 0.04f, 0.03f), 0.05f, new Vector3(0f, -0.12f, -0.22f), Quaternion.identity, (-0.28f, 0f, 0f), (0f, 0.055f, 0.055f), (0.28f, 0f, 0f));
            }
        }

        private void Lodestone()
        {
            Rock(new Color(0.2f, 0.21f, 0.27f), Vector3.zero, new Vector3(0.62f, 0.72f, 0.62f), 5);
            for (int i = 0; i < 3; i++)
            {
                Ring(Brass, Vector3.zero, 0.74f, 0.045f, Quaternion.Euler(0f, i * 60f + 20f, 0f), 14);
            }

            Ring(Brass, Vector3.zero, 0.74f, 0.05f, Quaternion.Euler(78f, 0f, 0f), 14);
            Turned(Brass, 8, new Vector3(0f, 0.72f, 0f), (0.14f, 0f), (0.12f, 0.1f), (0f, 0.13f));
            Ring(Brass, new Vector3(0f, 0.95f, 0f), 0.12f, 0.035f, Quaternion.identity);
        }

        private void Tooth(bool strung)
        {
            if (strung)
            {
                Cord(new Vector3(0f, 0.72f, 0.05f), 0.5f, 0.6f, Leather);
                Turned(Brass, 8, new Vector3(0f, 0.12f, 0f), (0.17f, -0.02f), (0.21f, 0f), (0.2f, 0.16f), (0.08f, 0.22f), (0f, 0.23f));
            }
            else
            {
                Turned(new Color(0.5f, 0.36f, 0.22f), 7, new Vector3(0f, 0.1f, 0f), (0.18f, 0f), (0.22f, 0.12f), (0.16f, 0.3f), (0f, 0.34f));
            }

            Vector3 at = new Vector3(0f, 0.12f, 0f);
            float width = 0.18f;
            for (int i = 0; i < 6; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, 0f, 180f + i * 8f - 10f);
                float next = Mathf.Max(0f, width - 0.018f - i * 0.006f);
                Turned(BoneWhite, 7, at, turn, (width, -0.02f), (i == 5 ? 0f : next, 0.2f));
                at += turn * new Vector3(0f, 0.18f, 0f);
                width = next;
            }
        }

        private void Bell()
        {
            Quaternion tilt = Quaternion.Euler(-8f, 0f, -16f);
            Turned(Brass, 12, Vector3.zero, tilt, (0.4f, -0.72f), (0.58f, -0.78f), (0.6f, -0.68f), (0.46f, -0.5f), (0.36f, -0.1f), (0.26f, 0.08f), (0f, 0.14f));
            Turned(Gold, 12, Vector3.zero, tilt, (0.46f, -0.47f), (0.49f, -0.46f), (0.47f, -0.38f), (0.42f, -0.37f));
            Turned(DarkIron, 7, tilt * new Vector3(0f, -0.8f, 0f), tilt, (0f, -0.12f), (0.12f, -0.04f), (0.1f, 0.08f), (0f, 0.1f));
            Turned(DarkWood, 8, Vector3.zero, tilt, (0.08f, 0.1f), (0.1f, 0.2f), (0.075f, 0.36f), (0.12f, 0.62f), (0.1f, 0.78f), (0f, 0.82f));
        }

        private void Pouch(Color cloth, Vector3 at, float size)
        {
            Turned(cloth, 9, at, (0f, -0.6f * size), (0.36f * size, -0.56f * size), (0.55f * size, -0.28f * size), (0.5f * size, 0.02f * size), (0.24f * size, 0.3f * size), (0.17f * size, 0.38f * size));
            Turned(cloth, 9, at, (0.16f * size, 0.38f * size), (0.24f * size, 0.52f * size), (0.33f * size, 0.62f * size), (0.1f * size, 0.5f * size));
            Ring(Leather, at + new Vector3(0f, 0.38f * size, 0f), 0.19f * size, 0.045f * size, Quaternion.Euler(80f, 0f, 0f), 10);
            Turned(Leather, 5, at + new Vector3(0.12f, 0.36f, -0.2f) * size, Quaternion.Euler(0f, 0f, 160f), (0.03f * size, 0f), (0.03f * size, 0.34f * size), (0.05f * size, 0.42f * size), (0f, 0.43f * size));
        }

        private void Firebomb()
        {
            Quaternion tilt = Quaternion.Euler(-6f, 0f, -10f);
            Turned(new Color(0.42f, 0.22f, 0.12f), 9, Vector3.zero, tilt, (0f, -0.62f), (0.32f, -0.6f), (0.55f, -0.3f), (0.55f, 0.02f), (0.32f, 0.3f), (0.17f, 0.4f), (0.16f, 0.58f), (0.21f, 0.62f), (0.2f, 0.68f), (0f, 0.69f));
            Ring(new Color(0.55f, 0.44f, 0.28f), tilt * new Vector3(0f, 0.46f, 0f), 0.18f, 0.045f, tilt * Quaternion.Euler(84f, 0f, 0f), 10);
            Turned(Linen, 6, tilt * new Vector3(0f, 0.62f, 0f), tilt * Quaternion.Euler(0f, 0f, -14f), (0.11f, 0f), (0.13f, 0.16f), (0.08f, 0.3f), (0f, 0.31f));
            Vector3 flame = tilt * new Vector3(0.07f, 0.86f, 0f);
            Turned(new Color(1f, 0.42f, 0.08f), 6, flame, Quaternion.Euler(0f, 0f, 8f), true, (0f, -0.1f), (0.17f, 0.08f), (0.11f, 0.3f), (0f, 0.58f));
            Turned(new Color(1f, 0.82f, 0.3f), 6, flame + new Vector3(0f, -0.02f, -0.12f), Quaternion.Euler(0f, 0f, 4f), true, (0f, -0.04f), (0.09f, 0.08f), (0f, 0.32f));
        }

        private void SmokeBomb()
        {
            // A clay pot bound in rag, its neck stopped with cloth.
            Quaternion tilt = Quaternion.Euler(-6f, 0f, -10f);
            Turned(new Color(0.36f, 0.34f, 0.31f), 9, Vector3.zero, tilt, (0f, -0.6f), (0.34f, -0.57f), (0.6f, -0.22f), (0.58f, 0.08f), (0.34f, 0.36f), (0.22f, 0.42f), (0f, 0.43f));
            Turned(new Color(0.24f, 0.22f, 0.2f), 9, Vector3.zero, tilt, (0.6f, -0.24f), (0.65f, -0.2f), (0.64f, 0f), (0.58f, 0.04f));
            Turned(Linen, 7, Vector3.zero, tilt, (0.2f, 0.4f), (0.24f, 0.5f), (0.3f, 0.66f), (0.12f, 0.6f), (0f, 0.62f));
            Ring(Leather, tilt * new Vector3(0f, 0.44f, 0f), 0.22f, 0.05f, tilt * Quaternion.Euler(84f, 0f, 0f), 10);
        }

        private void Grenade()
        {
            Quaternion tilt = Quaternion.Euler(-6f, 0f, -10f);
            Turned(DarkIron, 11, Vector3.zero, tilt, (0f, -0.6f), (0.33f, -0.52f), (0.55f, -0.28f), (0.62f, 0f), (0.55f, 0.28f), (0.33f, 0.5f), (0.18f, 0.55f), (0f, 0.56f));
            Turned(Iron, 11, Vector3.zero, tilt, (0.6f, -0.07f), (0.66f, -0.06f), (0.66f, 0.06f), (0.6f, 0.07f));
            Turned(Brass, 8, Vector3.zero, tilt, (0.2f, 0.5f), (0.2f, 0.66f), (0.13f, 0.7f), (0f, 0.7f));
            Turned(Linen, 5, tilt * new Vector3(0f, 0.68f, 0f), tilt * Quaternion.Euler(0f, 0f, -24f), (0.05f, 0f), (0.045f, 0.3f), (0f, 0.31f));
            Turned(new Color(1f, 0.6f, 0.2f), 6, tilt * new Vector3(0.12f, 0.99f, 0f), tilt, true, (0f, -0.08f), (0.09f, 0f), (0.05f, 0.1f), (0f, 0.2f));
        }

        private void HolyWater()
        {
            Quaternion tilt = Quaternion.Euler(-6f, 0f, -10f);
            Turned(new Color(0.45f, 0.62f, 0.78f), 9, Vector3.zero, tilt, true, (0f, -0.72f), (0.36f, -0.7f), (0.42f, -0.6f), (0.42f, 0.02f), (0.3f, 0.22f), (0.14f, 0.34f), (0.13f, 0.56f), (0.18f, 0.6f), (0.17f, 0.66f), (0f, 0.67f));
            Turned(new Color(0.5f, 0.36f, 0.22f), 7, Vector3.zero, tilt, (0.12f, 0.64f), (0.14f, 0.84f), (0f, 0.86f));
            Turned(Gold, 9, Vector3.zero, tilt, (0.41f, -0.62f), (0.46f, -0.6f), (0.46f, -0.52f), (0.41f, -0.5f));
            Brick(Gold, tilt * new Vector3(0f, -0.2f, -0.43f), new Vector3(0.09f, 0.46f, 0.06f), 1f, tilt);
            Brick(Gold, tilt * new Vector3(0f, -0.12f, -0.43f), new Vector3(0.3f, 0.09f, 0.06f), 1f, tilt);
        }

        private void Bandage()
        {
            // A roll seen from its end, with its tail trailing off to the right.
            Quaternion lie = Quaternion.Euler(-62f, -28f, 0f);
            Turned(Linen, 12, Vector3.zero, lie, (0.5f, -0.42f), (0.52f, -0.4f), (0.52f, 0.4f), (0.5f, 0.42f), (0.43f, 0.42f), (0.42f, 0.36f), (0.36f, 0.36f), (0.35f, 0.42f), (0.28f, 0.42f), (0.27f, 0.36f),
                (0.21f, 0.36f), (0.2f, 0.42f), (0.11f, 0.42f), (0.1f, 0.2f), (0f, 0.2f));
            Color tail = new Color(0.64f, 0.58f, 0.46f);
            Brick(tail, new Vector3(0.5f, -0.5f, 0.05f), new Vector3(0.9f, 0.05f, 0.8f), 1f, Quaternion.Euler(-28f, -28f, -6f));
        }

        private void Folded(Color cloth, Color shade, int layers)
        {
            Quaternion view = Quaternion.Euler(-32f, 30f, 0f);
            for (int i = 0; i < layers; i++)
            {
                Brick(i % 2 == 0 ? cloth : shade, view * new Vector3(0.02f * i, i * 0.17f - 0.15f, 0f), new Vector3(1.3f - i * 0.05f, 0.15f, 0.95f - i * 0.04f), 0.95f, view * Quaternion.Euler(0f, i * 4f - 4f, 0f));
            }

            Brick(shade, view * new Vector3(0.05f, layers * 0.17f - 0.2f, -0.12f), new Vector3(0.5f, 0.05f, 0.75f), 0.9f, view * Quaternion.Euler(0f, 14f, 3f));
        }

        private void Hide()
        {
            Quaternion view = Quaternion.Euler(-40f, 24f, -10f);
            Turned(Leather, 10, Vector3.zero, view * Quaternion.Euler(0f, 0f, 90f), (0f, -0.75f), (0.27f, -0.74f), (0.3f, -0.7f), (0.3f, 0.7f), (0.27f, 0.74f), (0.2f, 0.74f), (0.19f, 0.68f), (0.12f, 0.68f), (0.11f, 0.74f), (0f, 0.74f));
            foreach (float x in new[] { -0.34f, 0.34f })
            {
                Ring(new Color(0.62f, 0.5f, 0.32f), view * new Vector3(x, 0f, 0f), 0.3f, 0.04f, view * Quaternion.Euler(0f, 90f, 0f), 12);
            }

            Brick(new Color(0.46f, 0.3f, 0.18f), view * new Vector3(0f, -0.28f, -0.2f), new Vector3(1.3f, 0.05f, 0.5f), 0.94f, view);
        }

        private void Patches()
        {
            Brick(Leather, new Vector3(-0.2f, 0.1f, 0.2f), new Vector3(0.95f, 0.08f, 0.85f), 0.95f, Quaternion.Euler(-60f, 18f, 12f));
            Brick(new Color(0.5f, 0.33f, 0.2f), new Vector3(0.18f, -0.18f, -0.05f), new Vector3(0.85f, 0.08f, 0.75f), 0.95f, Quaternion.Euler(-60f, -14f, -14f));
            for (int i = 0; i < 4; i++)
            {
                var at = new Vector3(0.18f + (i % 2 == 0 ? -0.24f : 0.24f), -0.18f + (i < 2 ? 0.2f : -0.2f), -0.28f);
                Turned(Brass, 7, at, Quaternion.Euler(-70f, 0f, 0f), (0.065f, 0f), (0.045f, 0.05f), (0f, 0.06f));
            }

            Quaternion awl = Quaternion.Euler(0f, 0f, -42f);
            var hand = new Vector3(-0.35f, -0.35f, -0.5f);
            Turned(Wood, 7, hand, awl, (0f, -0.34f), (0.1f, -0.3f), (0.12f, -0.12f), (0.06f, 0.08f), (0f, 0.09f));
            Turned(Iron, 5, hand, awl, (0.03f, 0.07f), (0.025f, 0.4f), (0f, 0.72f));
        }

        private void CleaningKit()
        {
            // An open leather roll with a rod, a brush and a bottle of oil strapped on it: twice as wide as tall.
            Brick(Leather, new Vector3(0f, 0f, 0.15f), new Vector3(2.3f, 0.95f, 0.08f), 0.97f, Quaternion.identity);
            Turned(Leather, 8, new Vector3(1.2f, 0f, 0.05f), (0f, -0.5f), (0.15f, -0.49f), (0.15f, 0.49f), (0f, 0.5f));
            Quaternion lie = Quaternion.Euler(0f, 0f, -90f);
            Turned(Iron, 6, new Vector3(-0.15f, 0.27f, 0f), lie, (0f, -0.85f), (0.035f, -0.84f), (0.035f, 0.85f), (0.06f, 0.87f), (0.06f, 1f), (0f, 1.01f));
            Turned(Wood, 7, new Vector3(-0.55f, 0f, 0f), lie, (0f, -0.42f), (0.065f, -0.4f), (0.05f, 0.35f), (0f, 0.36f));
            Turned(new Color(0.62f, 0.55f, 0.4f), 8, new Vector3(-0.2f, 0f, 0f), lie, (0.04f, 0f), (0.11f, 0.03f), (0.11f, 0.42f), (0f, 0.44f));
            Turned(new Color(0.35f, 0.38f, 0.16f), 8, new Vector3(0.68f, -0.16f, -0.06f), (0f, -0.24f), (0.17f, -0.23f), (0.18f, 0.05f), (0.07f, 0.16f), (0.065f, 0.28f), (0f, 0.29f));
            Turned(new Color(0.55f, 0.4f, 0.24f), 7, new Vector3(0.68f, 0.14f, -0.06f), (0.05f, -0.04f), (0.055f, 0.08f), (0f, 0.09f));
            Brick(Linen, new Vector3(-0.42f, -0.3f, -0.02f), new Vector3(0.9f, 0.2f, 0.12f), 0.92f, Quaternion.Euler(0f, 0f, 3f));
            Brick(DarkWood, new Vector3(0.24f, 0f, -0.08f), new Vector3(0.09f, 0.97f, 0.16f), 1f, Quaternion.identity);
        }

        /// <summary>A round flask of deep red in an iron cage, its cork sealed with wax (0.10.2).</summary>
        private void StrongPotion()
        {
            Quaternion tilt = Quaternion.Euler(-6f, 0f, -10f);
            Turned(new Color(0.62f, 0.04f, 0.1f), 10, Vector3.zero, tilt, true, (0f, -0.7f), (0.3f, -0.67f), (0.54f, -0.42f), (0.58f, -0.16f), (0.44f, 0.12f), (0.2f, 0.28f), (0.16f, 0.52f), (0.21f, 0.56f), (0.2f, 0.62f), (0f, 0.63f));
            Turned(new Color(0.5f, 0.36f, 0.22f), 7, Vector3.zero, tilt, (0.14f, 0.6f), (0.16f, 0.78f), (0f, 0.8f));
            Turned(new Color(0.3f, 0.05f, 0.07f), 8, Vector3.zero, tilt, (0.19f, 0.7f), (0.19f, 0.8f), (0.1f, 0.87f), (0f, 0.88f));
            Ring(DarkIron, tilt * new Vector3(0f, -0.18f, 0f), 0.59f, 0.055f, tilt * Quaternion.Euler(90f, 0f, 0f), 14);
            Ring(DarkIron, tilt * new Vector3(0f, 0.3f, 0f), 0.21f, 0.05f, tilt * Quaternion.Euler(90f, 0f, 0f), 10);
            foreach (float turn in new[] { -50f, 0f, 50f })
            {
                Quaternion round = tilt * Quaternion.Euler(0f, turn, 0f);
                Brick(DarkIron, round * new Vector3(0f, 0.06f, -0.47f), new Vector3(0.06f, 0.6f, 0.07f), 1f, round * Quaternion.Euler(36f, 0f, 0f));
            }
        }

        /// <summary>A forked, knotted root with a few pale leaves (0.10.1).</summary>
        private void Bitterroot()
        {
            var bark = new Color(0.45f, 0.27f, 0.2f);
            var leaf = new Color(0.3f, 0.42f, 0.2f);
            Turned(bark, 7, Vector3.zero, Quaternion.Euler(0f, 0f, 14f), (0f, -0.78f), (0.07f, -0.6f), (0.16f, -0.25f), (0.27f, 0.12f), (0.22f, 0.3f), (0.1f, 0.38f), (0f, 0.4f));
            Turned(bark, 6, new Vector3(0.1f, -0.05f, -0.02f), Quaternion.Euler(0f, 0f, 48f), (0f, -0.66f), (0.05f, -0.5f), (0.12f, -0.16f), (0.14f, 0.05f), (0f, 0.1f));
            Turned(bark, 6, new Vector3(-0.08f, 0f, -0.04f), Quaternion.Euler(0f, 0f, -36f), (0f, -0.6f), (0.05f, -0.42f), (0.11f, -0.1f), (0f, 0.06f));
            foreach (float turn in new[] { -34f, -4f, 30f })
            {
                Blade(leaf, 0.04f, new Vector3(-0.08f, 0.3f, 0f), Quaternion.Euler(0f, 0f, turn), (0f, -0.03f, 0.03f), (0.2f, -0.12f, 0.12f), (0.38f, -0.08f, 0.08f), (0.52f, 0f, 0f));
            }
        }

        /// <summary>Grey dust heaped in a small dish, with a splinter of bone.</summary>
        private void GraveDust()
        {
            Quaternion tilt = Quaternion.Euler(-24f, 0f, 0f);
            Turned(DarkIron, 11, Vector3.zero, tilt, (0f, -0.34f), (0.3f, -0.34f), (0.62f, -0.06f), (0.66f, 0.02f), (0.58f, 0.02f), (0f, -0.02f));
            Turned(new Color(0.5f, 0.52f, 0.5f), 10, Vector3.zero, tilt, (0.57f, -0.01f), (0.4f, 0.12f), (0.18f, 0.3f), (0f, 0.36f));
            Turned(BoneWhite, 6, tilt * new Vector3(0.2f, 0.2f, -0.2f), Quaternion.Euler(0f, 0f, -52f), (0f, -0.28f), (0.07f, -0.24f), (0.045f, 0f), (0.08f, 0.2f), (0f, 0.26f));
        }

        /// <summary>A cluster of pale crystals on dark stone.</summary>
        private void Saltpetre()
        {
            var crystal = new Color(0.78f, 0.8f, 0.74f);
            Rock(new Color(0.3f, 0.28f, 0.26f), new Vector3(0f, -0.42f, 0f), new Vector3(0.62f, 0.26f, 0.5f), 23);
            foreach ((float x, float lean, float tall, float wide) in new[] { (0f, 4f, 0.95f, 0.17f), (-0.24f, 26f, 0.7f, 0.14f), (0.26f, -24f, 0.76f, 0.14f), (0.44f, -46f, 0.46f, 0.1f), (-0.42f, 48f, 0.42f, 0.1f) })
            {
                Turned(crystal, 6, new Vector3(x, -0.34f, -0.08f), Quaternion.Euler(0f, 0f, lean), (0f, 0f), (wide, 0.02f), (wide * 0.9f, tall * 0.74f), (0f, tall));
            }
        }

        /// <summary>Four dark, sawn beams tied together.</summary>
        private void Blackwood()
        {
            Quaternion view = Quaternion.Euler(-32f, 30f, 0f);
            var dark = new Color(0.17f, 0.12f, 0.12f);
            var cut = new Color(0.25f, 0.18f, 0.16f);
            for (int i = 0; i < 4; i++)
            {
                float up = i < 2 ? -0.15f : 0.15f;
                float back = i % 2 == 0 ? -0.18f : 0.18f;
                Brick(i == 0 || i == 3 ? dark : cut, view * new Vector3(0.05f * (i - 1.5f), up, back), new Vector3(1.6f - 0.06f * i, 0.28f, 0.34f), 0.98f, view);
            }

            // Cord round the bundle, standing only just proud of it.
            foreach (float x in new[] { -0.42f, 0.42f })
            {
                Brick(new Color(0.55f, 0.45f, 0.3f), view * new Vector3(x, 0f, 0f), new Vector3(0.09f, 0.62f, 0.74f), 1f, view);
            }
        }

        private void PowderAndShot()
        {
            // The powder flask poured from when loading, with three lead balls.
            Quaternion tilt = Quaternion.Euler(0f, 0f, 14f);
            var at = new Vector3(-0.1f, 0.1f, 0.1f);
            Turned(new Color(0.42f, 0.26f, 0.14f), 9, at, tilt, (0f, -0.62f), (0.28f, -0.58f), (0.44f, -0.3f), (0.38f, 0.02f), (0.18f, 0.32f), (0.12f, 0.4f));
            Turned(Brass, 8, at, tilt, (0.13f, 0.36f), (0.16f, 0.4f), (0.13f, 0.48f), (0.06f, 0.54f), (0.05f, 0.78f), (0f, 0.79f));
            Ring(Brass, at + tilt * new Vector3(0f, -0.12f, 0f), 0.42f, 0.03f, tilt * Quaternion.Euler(86f, 0f, 0f), 12);
            foreach (Vector3 ball in new[] { new Vector3(0.24f, -0.5f, -0.4f), new Vector3(0.54f, -0.46f, -0.3f), new Vector3(0.42f, -0.26f, -0.34f) })
            {
                Turned(new Color(0.36f, 0.37f, 0.41f), 9, ball, (0f, -0.16f), (0.1f, -0.13f), (0.16f, -0.03f), (0.16f, 0.04f), (0.1f, 0.13f), (0f, 0.16f));
            }
        }

        // ------------------------------------------------------------ Building blocks

        /// <summary>A shape turned on a lathe: (radius, height) from the bottom up.</summary>
        private void Turned(Color colour, int sides, Vector3 at, params (float r, float y)[] profile) => Turned(colour, sides, at, Quaternion.identity, false, profile);

        private void Turned(Color colour, int sides, Vector3 at, Quaternion turn, params (float r, float y)[] profile) => Turned(colour, sides, at, turn, false, profile);

        private void Turned(Color colour, int sides, Vector3 at, Quaternion turn, bool glows, params (float r, float y)[] profile)
        {
            for (int i = 0; i + 1 < profile.Length; i++)
            {
                (float r, float y) a = profile[i], b = profile[i + 1];
                for (int s = 0; s < sides; s++)
                {
                    float from = (s + 0.5f) * Mathf.PI * 2f / sides, to = (s + 1.5f) * Mathf.PI * 2f / sides, mid = (from + to) * 0.5f;
                    var out1 = new Vector3(Mathf.Cos(from), 0f, Mathf.Sin(from));
                    var out2 = new Vector3(Mathf.Cos(to), 0f, Mathf.Sin(to));
                    Vector3 outward = new Vector3(Mathf.Cos(mid), 0f, Mathf.Sin(mid)) * (b.y - a.y) + Vector3.up * (a.r - b.r);
                    Quad(out1 * a.r + Vector3.up * a.y, out2 * a.r + Vector3.up * a.y, out2 * b.r + Vector3.up * b.y, out1 * b.r + Vector3.up * b.y, outward);
                }
            }

            Finish(colour, at, turn, glows);
        }

        /// <summary>A block, its top narrower or wider than its foot by <paramref name="taper"/>.</summary>
        private void Brick(Color colour, Vector3 at, Vector3 size, float taper, Quaternion turn)
        {
            Vector3 h = size * 0.5f;
            Vector3 P(int x, int y, int z) => new Vector3(x * h.x * (y > 0 ? taper : 1f), y * h.y, z * h.z * (y > 0 ? taper : 1f));
            Quad(P(-1, -1, -1), P(1, -1, -1), P(1, 1, -1), P(-1, 1, -1), Vector3.back);
            Quad(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), Vector3.forward);
            Quad(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), Vector3.left);
            Quad(P(1, -1, -1), P(1, -1, 1), P(1, 1, 1), P(1, 1, -1), Vector3.right);
            Quad(P(-1, 1, -1), P(1, 1, -1), P(1, 1, 1), P(-1, 1, 1), Vector3.up);
            Quad(P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1), Vector3.down);
            Finish(colour, at, turn);
        }

        private void Blade(Color colour, float thick, params (float y, float left, float right)[] stations) => Blade(colour, thick, Vector3.zero, Quaternion.identity, stations);

        /// <summary>A blade with a ridge down its middle: how far it reaches left and right at each height.</summary>
        private void Blade(Color colour, float thick, Vector3 at, Quaternion turn, params (float y, float left, float right)[] stations)
        {
            for (int i = 0; i + 1 < stations.Length; i++)
            {
                (float y, float left, float right) a = stations[i], b = stations[i + 1];
                foreach (int face in new[] { -1, 1 })
                {
                    float za = a.left + a.right > 0f ? thick * face : 0f, zb = b.left + b.right > 0f ? thick * face : 0f;
                    var ridgeA = new Vector3(0f, a.y, za);
                    var ridgeB = new Vector3(0f, b.y, zb);
                    Quad(new Vector3(-a.left, a.y, 0f), ridgeA, ridgeB, new Vector3(-b.left, b.y, 0f), new Vector3(-0.3f, 0f, face));
                    Quad(new Vector3(a.right, a.y, 0f), ridgeA, ridgeB, new Vector3(b.right, b.y, 0f), new Vector3(0.3f, 0f, face));
                }
            }

            Finish(colour, at, turn);
        }

        /// <summary>A ring facing the viewer.</summary>
        private void Ring(Color colour, Vector3 at, float radius, float thick, Quaternion turn, int segments = 10)
        {
            const int Around = 6;
            for (int s = 0; s < segments; s++)
            {
                for (int k = 0; k < Around; k++)
                {
                    Vector3 P(int segment, int step)
                    {
                        float a = segment * Mathf.PI * 2f / segments, b = step * Mathf.PI * 2f / Around;
                        var spoke = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                        return spoke * (radius + Mathf.Cos(b) * thick) + Vector3.forward * (Mathf.Sin(b) * thick);
                    }

                    float am = (s + 0.5f) * Mathf.PI * 2f / segments, bm = (k + 0.5f) * Mathf.PI * 2f / Around;
                    Vector3 outward = new Vector3(Mathf.Cos(am), Mathf.Sin(am), 0f) * Mathf.Cos(bm) + Vector3.forward * Mathf.Sin(bm);
                    Quad(P(s, k), P(s + 1, k), P(s + 1, k + 1), P(s, k + 1), outward);
                }
            }

            Finish(colour, at, turn);
        }

        /// <summary>A loop of cord, taller than wide.</summary>
        private void Cord(Vector3 at, float wide, float tall, Color colour)
        {
            Ring(colour, Vector3.zero, 1f, 0.07f, Quaternion.identity, 16);
            Transform loop = _root.GetChild(_root.childCount - 1);
            loop.localPosition = at;
            loop.localScale = new Vector3(wide, tall, 0.5f);
        }

        private void Rock(Color colour, Vector3 at, Vector3 size, int seed)
        {
            const int Sides = 8;
            const int Rows = 5;
            var random = new System.Random(seed);
            var grid = new Vector3[Rows + 1, Sides];
            for (int row = 0; row <= Rows; row++)
            {
                float up = Mathf.PI * (row / (float)Rows - 0.5f);
                for (int s = 0; s < Sides; s++)
                {
                    float a = s * Mathf.PI * 2f / Sides;
                    float rough = row == 0 || row == Rows ? 0.94f : 0.84f + 0.2f * (float)random.NextDouble();
                    grid[row, s] = Vector3.Scale(new Vector3(Mathf.Cos(a) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Sin(a) * Mathf.Cos(up)) * rough, size);
                }
            }

            for (int row = 0; row < Rows; row++)
            {
                for (int s = 0; s < Sides; s++)
                {
                    int n = (s + 1) % Sides;
                    Vector3 middle = (grid[row, s] + grid[row, n] + grid[row + 1, n] + grid[row + 1, s]) * 0.25f;
                    Quad(grid[row, s], grid[row, n], grid[row + 1, n], grid[row + 1, s], middle);
                }
            }

            Finish(colour, at, Quaternion.Euler(-14f, 20f, 8f));
        }

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
        {
            Triangle(a, b, c, outward);
            Triangle(a, c, d, outward);
        }

        /// <summary>One flat face, turned so it is seen from outside.</summary>
        private void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a);
            if (normal.sqrMagnitude < 1e-12f)
            {
                return;
            }

            bool turned = Vector3.Dot(normal, outward) < 0f;
            _points.Add(a);
            _points.Add(turned ? c : b);
            _points.Add(turned ? b : c);
        }

        private void Finish(Color colour, Vector3 at, Quaternion turn, bool glows = false)
        {
            var mesh = new Mesh { name = "Shape", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(_points);
            var order = new int[_points.Count];
            for (int i = 0; i < order.Length; i++)
            {
                order[i] = i;
            }

            mesh.SetTriangles(order, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _points.Clear();
            var part = new GameObject("Part", typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(_root, false);
            part.transform.SetLocalPositionAndRotation(at, turn);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            if (!_materials.TryGetValue(colour, out Material material))
            {
                material = new Material(glows ? Shader.Find("Universal Render Pipeline/Unlit") : _shader) { hideFlags = HideFlags.DontSave };
                material.SetColor("_BaseColor", colour);
                material.SetFloat("_Smoothness", 0.32f);
                _materials[colour] = material;
            }

            part.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}

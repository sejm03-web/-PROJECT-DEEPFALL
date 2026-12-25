using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// The paint for the faceted people and monsters (0.20.1). Every facet of theirs has a tone of its own, from the darkest hollow
    /// to the brightest ridge, so each colour here is a narrow band running from dark to light, and a facet is one place on it.
    /// The colours are kept in ArtSource/Tones.txt, just as they were in the pictures the owner approved.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class PaintedTones
    {
        public const string Source = "ArtSource/Tones.txt";
        private const string Folder = "Assets/_Project/Materials/Painted";
        /// <summary>The grade whose colours are just as they were painted: what everybody but the players' armour is in.</summary>
        public const int AsPainted = 1;

        private static string At(int grade, string kind) => $"{Folder}/Painted_Tones{(grade == AsPainted ? "" : "_" + grade)}{kind}";
        private const string Edition = "2";
        private const int Wide = 64, BandHeight = 16;

        /// <summary>How far a brush goes along a facet before its marks come round again, in metres.</summary>
        private const float Brush = 0.45f;

        public sealed class Tint
        {
            public int Band;
            public Color Dark, Middle, Light;
            /// <summary>How wide the light line along a ridge is, in metres, and whether this is skin, whose lines are fainter.</summary>
            public float Edge;
            public bool Skin;
        }

        private static Dictionary<string, Tint> _tints;
        private static DateTime _read;

        public static Dictionary<string, Tint> Tints
        {
            get
            {
                DateTime written = File.GetLastWriteTimeUtc(Source);
                if (_tints == null || written != _read)
                {
                    _read = written;
                    _tints = new Dictionary<string, Tint>();
                    foreach (string[] w in File.ReadLines(Source).Where(l => l.Length > 0 && l[0] != '#').Select(l => l.Split(' ')))
                    {
                        _tints[w[0]] = new Tint
                        {
                            Band = _tints.Count, Dark = Linear(w[1]), Middle = Linear(w[2]), Light = Linear(w[3]),
                            Edge = float.Parse(w[4], CultureInfo.InvariantCulture), Skin = w[5] == "1",
                        };
                    }
                }

                return _tints;
            }
        }

        /// <summary>Changes whenever the colours do, so that what is painted with them can be made again.</summary>
        public static string Mark => Edition + "/" + File.GetLastWriteTimeUtc(Source).Ticks;

        private static int Tall => Mathf.NextPowerOfTwo(Tints.Count * BandHeight);

        /// <summary>A place on the sheet: a colour, its tone from 0 to 1, and how far along the body it lies.</summary>
        public static Vector2 At(Tint tint, float tone, Vector3 place) =>
            new Vector2((place.x + place.y * 0.6f + place.z * 0.8f) / Brush, (tint.Band * BandHeight + 1.5f + Mathf.Clamp01(tone) * (BandHeight - 3)) / Tall);

        private static Color Linear(string hex)
        {
            int code = int.Parse(hex, NumberStyles.HexNumber);
            return new Color((code >> 16 & 255) / 255f, (code >> 8 & 255) / 255f, (code & 255) / 255f).linear;
        }

        /// <summary>How far up the sheet one colour is from another, for giving a shared body somebody else's skin.</summary>
        public static float Up(string from, string to) => (Tints[to].Band - Tints[from].Band) * BandHeight / (float)Tall;

        public static Material Material() => Material(AsPainted);

        /// <summary>
        /// The sheet as armour of each grade wears it (0.20.4): rusty and dusty when plain, as it was painted when Fine, then cleaner,
        /// and polished when Exquisite.
        /// </summary>
        public static Material[] Grades() => Enumerable.Range(0, 4).Select(Material).ToArray();

        private static Material Material(int grade)
        {
            string colour = At(grade, ".png"), metal = At(grade, "_Metal.png"), path = At(grade, ".mat");
            var importer = AssetImporter.GetAtPath(colour) as TextureImporter;
            if (importer == null || importer.userData != Mark || !File.Exists(metal))
            {
                Paint(grade, colour, metal);
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(colour));
            material.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(metal));
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 1f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void Paint(int grade, string colourPath, string metalPath)
        {
            int tall = Tall;
            var colours = new Color[Wide * tall];
            var metals = new Color[4 * tall];
            foreach (KeyValuePair<string, Tint> named in Tints)
            {
                Tint t = named.Value;
                (Color dark, Color middle, Color light, float metal, float smooth, Color stain) = Kept(named.Key, t, grade);
                for (int row = 0; row < BandHeight; row++)
                {
                    float tone = Mathf.Clamp01((row - 1f) / (BandHeight - 3));
                    Color plain = tone < 0.5f ? Color.Lerp(dark, middle, tone * 2f) : Color.Lerp(middle, light, tone * 2f - 1f);
                    int y = t.Band * BandHeight + row;
                    for (int x = 0; x < Wide; x++)
                    {
                        // The mark of the brush: so faint that a facet still reads as one tone.
                        float a = x * Mathf.PI * 2f / Wide, seed = t.Band * 1.7f;
                        float brushed = Mathf.Sin(a * 3f + seed) * 0.4f + Mathf.Sin(a * 7f + seed * 2.3f) * 0.35f + Mathf.Sin(a * 13f + seed * 3.1f) * 0.25f;
                        Color c = Color.Lerp(plain, stain * (0.4f + tone), stain.a * Mathf.SmoothStep(0f, 1f, brushed * 1.6f - 0.1f)) * (1f + brushed * 0.045f);
                        c.a = 1f;
                        colours[y * Wide + x] = c.gamma;
                    }

                    for (int x = 0; x < 4; x++)
                    {
                        metals[y * 4 + x] = new Color(metal, metal, metal, smooth);
                    }
                }
            }

            Save(colourPath, colours, Wide, tall, true);
            Save(metalPath, metals, 4, tall, false);
        }

        /// <summary>How a colour looks on something of this grade. The last is what stains it, and how strongly. Skin, hair and gems are always as painted.</summary>
        private static (Color dark, Color middle, Color light, float metal, float smooth, Color stain) Kept(string name, Tint t, int grade)
        {
            bool Is(params string[] kinds) => kinds.Any(k => name.Contains(k));
            Color Of(int code) => Linear(code.ToString("x6"));
            (float metal, float smooth) = Sheen(name);
            (Color dark, Color middle, Color light, Color stain) = (t.Dark, t.Middle, t.Light, Color.clear);
            if (grade == AsPainted || Is("Gem", "Glass", "Eye", "Dye"))
            {
                return (dark, middle, light, metal, smooth, stain);
            }

            if (Is("Steel", "Iron", "Mail"))
            {
                switch (grade)
                {
                    case 0:
                        (dark, middle, light) = (Color.Lerp(dark, Of(0x2a130a), 0.7f), Color.Lerp(middle, Of(0x5e3c28), 0.42f), Color.Lerp(light, Of(0x94755c), 0.5f));
                        stain = Of(0x7a3c1c);
                        (stain.a, smooth) = (0.55f, smooth - 0.18f);
                        break;
                    case 2:
                        (dark, middle, light, smooth) = (Color.Lerp(dark, Of(0x14171c), 0.4f), middle * 1.38f, Color.Lerp(light * 1.1f, Color.white, 0.15f), smooth + 0.08f);
                        break;
                    default:
                        (dark, middle, light) = (Color.Lerp(dark, Of(0x0b1022), 0.85f), Color.Lerp(middle, Of(0x7f99c4), 0.6f) * 1.2f, Color.Lerp(light, Of(0xf4f8ff), 0.85f));
                        (metal, smooth) = (metal + 0.12f, smooth + 0.14f);
                        break;
                }
            }
            else if (Is("Brass", "Gold", "Silver"))
            {
                switch (grade)
                {
                    case 0:
                        (dark, middle, light) = (Color.Lerp(dark, Of(0x14160f), 0.5f), Color.Lerp(middle, Of(0x4c4a34), 0.35f), Color.Lerp(light, Of(0x8c7f5c), 0.35f));
                        smooth -= 0.14f;
                        break;
                    case 2:
                        (middle, light, smooth) = (middle * 1.1f, light * 1.08f, smooth + 0.08f);
                        break;
                    default:
                        (middle, light, metal, smooth) = (middle * 1.25f, Color.Lerp(light, Color.white, 0.18f), metal + 0.12f, smooth + 0.18f);
                        break;
                }
            }
            else if (Is("Leather", "Hide", "Wood"))
            {
                switch (grade)
                {
                    case 0:
                        (middle, light, smooth) = (Color.Lerp(middle, Of(0x51463a), 0.6f), Color.Lerp(light, Of(0x8b7b66), 0.6f), smooth - 0.08f);
                        break;
                    case 2:
                        (middle, light, smooth) = (Color.Lerp(middle, Of(0x6a3a1e), 0.35f) * 1.18f, light * 1.12f, smooth + 0.06f);
                        break;
                    default:
                        (dark, middle, light, smooth) = (Color.Lerp(dark, Of(0x1a0806), 0.6f), Color.Lerp(middle, Of(0x6e2415), 0.65f) * 1.1f, Color.Lerp(light, Of(0xc07a45), 0.55f), smooth + 0.16f);
                        break;
                }
            }
            else if (Is("Cloth", "Wool", "Linen", "Cord", "Fur"))
            {
                Color Deeper(Color c, float by) => Color.LerpUnclamped(new Color(c.grayscale, c.grayscale, c.grayscale), c, by);
                switch (grade)
                {
                    case 0:
                        (middle, light) = (Color.Lerp(Deeper(middle, 0.65f), Of(0x40382e), 0.35f), Color.Lerp(Deeper(light, 0.65f), Of(0x7a6c5a), 0.4f));
                        break;
                    case 2:
                        (middle, light) = (Deeper(middle, 1.15f) * 1.2f, Deeper(light, 1.12f) * 1.12f);
                        break;
                    default:
                        (dark, middle, light, smooth) = (dark * 0.75f, Deeper(middle, 1.4f) * 1.35f, Deeper(light, 1.3f) * 1.25f, smooth + 0.04f);
                        break;
                }
            }

            return (dark, middle, light, metal, smooth, stain);
        }

        /// <summary>A soft sheen on metal, glass and wet things. All else is matt paint.</summary>
        private static (float metal, float smooth) Sheen(string name)
        {
            bool Is(params string[] kinds) => kinds.Any(k => name.Contains(k));
            return Is("Steel", "Silver") ? (0.35f, 0.5f) : Is("Iron", "Mail", "Gold", "Brass") ? (0.3f, 0.42f) : Is("Gem", "Glass", "Eye", "Iris", "Tongue", "Gum", "Maw", "Boil") ? (0f, 0.6f) : (0f, 0.24f);
        }

        private static void Save(string path, Color[] pixels, int wide, int tall, bool colour)
        {
            Directory.CreateDirectory(Folder);
            var sheet = new Texture2D(wide, tall, TextureFormat.RGBA32, false, !colour);
            sheet.SetPixels(pixels);
            File.WriteAllBytes(path, sheet.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(sheet);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.sRGBTexture = colour;
            importer.alphaIsTransparency = false;
            importer.wrapModeU = TextureWrapMode.Repeat;
            importer.wrapModeV = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            // Smaller copies would run one colour into the next, and a facet is one plain tone, so there is nothing to shimmer.
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.userData = Mark;
            importer.SaveAndReimport();
        }
    }
}

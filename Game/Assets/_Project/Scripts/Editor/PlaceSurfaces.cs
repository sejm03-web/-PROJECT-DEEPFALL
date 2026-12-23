using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>What the pieces of a place are made of. Each is a band across the sheet; the last is cut into plain colours.</summary>
    public enum PlaceSurface
    {
        Stone, DarkStone, Trim, Flag, Timber, DarkTimber, Iron, Brass, Banner, Linen, Leather, Bone, Mortar, Moss, Clay,

        // Plain colours, sharing the last band.
        Soot, Wax, Paper, Ink, RedGlass, GreenGlass, BlueGlass, Water, Gold, Bread, Wine, Ash, Rust, Blood, Pale, Teal,
    }

    /// <summary>
    /// The painted sheet for walls, floors and furniture (0.12.8), larger in scale than the one for things held in the hand.
    /// Each place has the same sheet in its own colours, so any piece can stand in any place.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class PlaceSurfaces
    {
        public static readonly string[] Places = { "Dungeon", "Cathedral", "Fortress", "Hub" };
        private const string Folder = "Assets/_Project/Materials/Painted";
        private const string Edition = "1d";
        private const int Wide = 2048, BandHeight = 128, Bands = 16, Tall = Bands * BandHeight, Cells = 16;
        private const int FaceFrom = 5, FaceTo = 101, EdgeFrom = 107, EdgeTo = 123;

        /// <summary>Sheet pixels to a metre.</summary>
        private const float Density = 230f;
        public const float BandAcross = (FaceTo - FaceFrom) / Density;

        public static string Sheet => Edition;

        public static Vector2 At(PlaceSurface surface, float along, float across) => new Vector2(U(surface, along), (Band(surface) * BandHeight + Mathf.Lerp(FaceFrom, FaceTo, across)) / Tall);

        /// <summary>A worn edge: 0 at its brightest.</summary>
        public static Vector2 Edge(PlaceSurface surface, float along, float inward) => new Vector2(U(surface, along), (Band(surface) * BandHeight + Mathf.Lerp(EdgeFrom, EdgeTo, inward)) / Tall);

        private static int Band(PlaceSurface surface) => Mathf.Min((int)surface, Bands - 1);

        private static float U(PlaceSurface surface, float along) => surface < PlaceSurface.Soot ? along * Density / Wide : ((int)surface - (int)PlaceSurface.Soot + 0.5f) / Cells;

        public static Material[] Materials()
        {
            var made = new Material[Places.Length];
            for (int place = 0; place < made.Length; place++)
            {
                string colour = $"{Folder}/Place_{Places[place]}.jpg", metal = $"{Folder}/Place_Metal.png", path = $"{Folder}/Place_{Places[place]}.mat";
                var importer = AssetImporter.GetAtPath(colour) as TextureImporter;
                if (importer == null || importer.userData != Edition || !File.Exists(metal))
                {
                    Paint(place, colour, metal);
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
                material.enableInstancing = true;
                EditorUtility.SetDirty(material);
                made[place] = material;
            }

            return made;
        }

        private static void Paint(int place, string colourPath, string metalPath)
        {
            var colours = new Color32[Wide * Tall];
            var metals = new Color32[Wide * Tall];
            Parallel.For(0, Tall, y =>
            {
                int band = y / BandHeight, row = y % BandHeight;
                for (int x = 0; x < Wide; x++)
                {
                    var surface = (PlaceSurface)(band < Bands - 1 ? band : band + x * Cells / Wide);
                    (Color c, float metal, float smooth) = Pixel(place, surface, x, row);
                    colours[y * Wide + x] = c;
                    byte m = (byte)(Mathf.Clamp01(metal) * 255f);
                    metals[y * Wide + x] = new Color32(m, m, m, (byte)(Mathf.Clamp01(smooth) * 255f));
                }
            });
            Save(colours, colourPath, true);
            Save(metals, metalPath, false);
        }

        private static void Save(Color32[] pixels, string path, bool colour)
        {
            var sheet = new Texture2D(Wide, Tall, TextureFormat.RGBA32, false);
            sheet.SetPixels32(pixels);
            sheet.Apply();
            File.WriteAllBytes(path, colour ? sheet.EncodeToJPG(93) : sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.sRGBTexture = colour;
            importer.wrapModeU = TextureWrapMode.Repeat;
            importer.wrapModeV = TextureWrapMode.Clamp;
            importer.maxTextureSize = 2048;
            importer.anisoLevel = 4;
            importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.userData = Edition;
            importer.SaveAndReimport();
        }

        /// <summary>Dark, middle and light of each surface, by place: dungeon, cathedral, fortress, hub.</summary>
        private static int[] Tones(int place, PlaceSurface s)
        {
            switch (s)
            {
                case PlaceSurface.Stone: return new[] { new[] { 0x3A342E, 0x5E554B, 0x857A6B }, new[] { 0x2C3A3B, 0x4B6060, 0x74898A }, new[] { 0x343B42, 0x56616B, 0x808C95 }, new[] { 0x37363A, 0x5B5960, 0x85828A } }[place];
                case PlaceSurface.DarkStone: return new[] { new[] { 0x26221F, 0x3D3731, 0x595148 }, new[] { 0x1C2728, 0x324344, 0x4E6162 }, new[] { 0x23282D, 0x3A424A, 0x57616A }, new[] { 0x242327, 0x3B3A3F, 0x57555B } }[place];
                case PlaceSurface.Trim: return new[] { new[] { 0x4A4238, 0x776B5B, 0xA39580 }, new[] { 0x3F5050, 0x6C8180, 0x9BADA9 }, new[] { 0x434B52, 0x6D7881, 0x9BA6AD }, new[] { 0x49464A, 0x76727A, 0xA39FA6 } }[place];
                case PlaceSurface.Flag: return new[] { new[] { 0x322D29, 0x524A42, 0x756B5F }, new[] { 0x263435, 0x425556, 0x687C7C }, new[] { 0x302F2C, 0x514E48, 0x767167 }, new[] { 0x323135, 0x525055, 0x78757B } }[place];
                case PlaceSurface.Timber: return place == 2 ? new[] { 0x35302B, 0x5A5047, 0x847767 } : new[] { 0x382618, 0x62442B, 0x8E6845 };
                case PlaceSurface.DarkTimber: return place == 2 ? new[] { 0x25221F, 0x403A34, 0x5E564D } : new[] { 0x231811, 0x3E2B1D, 0x5D432E };
                case PlaceSurface.Iron: return new[] { 0x1C1E21, 0x34373B, 0x5A5F65 };
                case PlaceSurface.Brass: return new[] { 0x4A3413, 0x8A652A, 0xC79D4F };
                case PlaceSurface.Banner: return new[] { new[] { 0x3C0D0D, 0x6E1A18, 0x962B25 }, new[] { 0x17474B, 0x2C7C80, 0x4FA9A8 }, new[] { 0x2E1414, 0x52231F, 0x74382F }, new[] { 0x3C0D0D, 0x6E1A18, 0x962B25 } }[place];
                case PlaceSurface.Linen: return new[] { 0x5A5143, 0x877C68, 0xB2A68E };
                case PlaceSurface.Leather: return new[] { 0x2E1D12, 0x543722, 0x7C5638 };
                case PlaceSurface.Bone: return new[] { 0x7A6B50, 0xAD9C7C, 0xD6C8A8 };
                case PlaceSurface.Mortar: return new[] { new[] { 0x1B1714, 0x2A2520, 0x3A342D }, new[] { 0x111A1B, 0x1E2A2B, 0x2E3C3C }, new[] { 0x211C17, 0x342C24, 0x4A4035 }, new[] { 0x19181B, 0x28272A, 0x39373B } }[place];
                case PlaceSurface.Moss: return new[] { 0x191F15, 0x2A3222, 0x424B34 };
                case PlaceSurface.Clay: return new[] { 0x4F2C1C, 0x844C31, 0xAD7150 };
                default: return null;
            }
        }

        private static (Color, float, float) Pixel(int place, PlaceSurface s, int x, int row)
        {
            int seed = (int)s * 37;
            switch (s)
            {
                case PlaceSurface.Soot: return (Rgb(0x14110F), 0f, 0.1f);
                case PlaceSurface.Wax: return (Rgb(0xC9B88F), 0f, 0.45f);
                case PlaceSurface.Paper: return (Rgb(0xB9A67E), 0f, 0.15f);
                case PlaceSurface.Ink: return (Rgb(0x191B22), 0f, 0.5f);
                case PlaceSurface.RedGlass: return (Rgb(0x8E1A17), 0f, 0.85f);
                case PlaceSurface.GreenGlass: return (Rgb(0x2C6B3A), 0f, 0.85f);
                case PlaceSurface.BlueGlass: return (Rgb(0x27527F), 0f, 0.85f);
                case PlaceSurface.Water: return (Rgb(0x1D4144), 0f, 0.92f);
                case PlaceSurface.Gold: return (Rgb(0xC79A3C), 0.9f, 0.62f);
                case PlaceSurface.Bread: return (Rgb(0x9A6A38), 0f, 0.15f);
                case PlaceSurface.Wine: return (Rgb(0x3E1015), 0f, 0.7f);
                case PlaceSurface.Ash: return (Rgb(0x55514C), 0f, 0.05f);
                case PlaceSurface.Rust: return (Rgb(0x5C3420), 0.2f, 0.2f);
                case PlaceSurface.Blood: return (Rgb(0x3A0E0C), 0f, 0.35f);
                case PlaceSurface.Pale: return (Rgb(0x9AA3A4), 0f, 0.25f);
                case PlaceSurface.Teal: return (Rgb(0x2E8C8A), 0f, 0.5f);
            }

            int[] tone = Tones(place, s);
            float large = Fbm(x, row, 256f, 70f, seed, 2), fine = Fbm(x, row, 24f, 16f, seed + 5, 3), t = large * 0.62f + fine * 0.38f;
            float metal = 0f, smooth = 0.12f;
            Color c;
            switch (s)
            {
                case PlaceSurface.Timber: case PlaceSurface.DarkTimber:
                {
                    float grain = Fbm(x, row, 170f, 3.4f, seed + 9, 3), dark = Fbm(x, row, 340f, 7f, seed + 11, 2);
                    c = Three(tone, grain * 0.75f + large * 0.25f);
                    c *= Mathf.Lerp(1f, 0.55f, Smooth(0.62f, 0.72f, dark));
                    smooth = 0.2f;
                    break;
                }
                case PlaceSurface.Iron:
                    c = Color.Lerp(Three(tone, t), Rgb(0x5A3521), Smooth(0.56f, 0.74f, Fbm(x, row, 60f, 40f, seed + 21, 3)) * 0.75f);
                    metal = 0.6f;
                    smooth = 0.36f + fine * 0.15f;
                    break;
                case PlaceSurface.Brass:
                    c = Color.Lerp(Three(tone, t), Rgb(0x2F3A2C), Smooth(0.6f, 0.75f, Fbm(x, row, 50f, 30f, seed + 21, 3)) * 0.6f);
                    metal = 0.8f;
                    smooth = 0.5f;
                    break;
                case PlaceSurface.Banner: case PlaceSurface.Linen:
                {
                    float weave = ((x / 2 + row / 2) % 2 == 0 ? 0.06f : -0.06f) * (0.5f + fine);
                    c = Three(tone, 0.24f + 0.5f * Fbm(x, row, 17f, 23f, seed + 3, 4) + weave) * Mathf.Lerp(0.88f, 1.03f, large);
                    smooth = 0.04f;
                    break;
                }
                case PlaceSurface.Bone: case PlaceSurface.Clay: case PlaceSurface.Leather:
                    c = Three(tone, t) * Mathf.Lerp(1f, 0.7f, Smooth(0.6f, 0.78f, Fbm(x, row, 44f, 26f, seed + 13, 3)));
                    smooth = 0.25f;
                    break;
                case PlaceSurface.Moss:
                    c = Three(tone, Fbm(x, row, 14f, 10f, seed + 3, 3));
                    smooth = 0.05f;
                    break;
                default:
                {
                    // Stone: broad tones from one block to the next, brushed mottling, cracks, and the damp or dirt of its place.
                    c = Three(tone, Mathf.Clamp01((t - 0.5f) * 1.5f + 0.5f));
                    float crack = Mathf.Abs(Fbm(x, row, 120f, 54f, seed + 31, 3) - 0.5f);
                    c *= Mathf.Lerp(0.55f, 1f, Smooth(0f, 0.012f, crack));
                    float pit = Noise(x, row, 7f, 7f, seed + 41);
                    c *= pit > 0.86f ? 0.8f : 1f;
                    float stain = Smooth(0.58f, 0.8f, Fbm(x, row, 190f, 80f, seed + 51, 3));
                    Color filth = place == 1 ? Rgb(0x274038) : place == 2 ? Rgb(0x3A2E22) : Rgb(0x2B231C);
                    c = Color.Lerp(c, filth, stain * 0.55f);
                    smooth = place == 1 ? 0.3f + stain * 0.3f : 0.1f + stain * 0.12f;
                    break;
                }
            }

            if (row >= EdgeFrom - 3)
            {
                // Worn and chipped along its edges: brightest at the very edge.
                float inward = Mathf.InverseLerp(EdgeFrom, EdgeTo, row);
                float worn = Mathf.Clamp01(1.05f - inward * 0.8f) * Mathf.Lerp(0.35f, 1f, Fbm(x, row, 34f, 12f, seed + 61, 3));
                bool shines = s == PlaceSurface.Iron || s == PlaceSurface.Brass;
                Color light = Rgb(tone[2]);
                c = Color.Lerp(c, light * (shines ? 1.5f : 1.18f), worn * (s == PlaceSurface.Banner || s == PlaceSurface.Linen ? 0.35f : 0.85f));
                smooth += shines ? 0.2f * worn : 0f;
            }

            c.a = 1f;
            return (c, metal, smooth);
        }

        private static Color Rgb(int hex) => new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f);

        private static Color Three(int[] tone, float t)
        {
            t = Mathf.Clamp01(t);
            return t < 0.5f ? Color.Lerp(Rgb(tone[0]), Rgb(tone[1]), t * 2f) : Color.Lerp(Rgb(tone[1]), Rgb(tone[2]), t * 2f - 1f);
        }

        private static float Smooth(float from, float to, float value)
        {
            float t = Mathf.Clamp01((value - from) / (to - from));
            return t * t * (3f - 2f * t);
        }

        private static float Fbm(float x, float y, float wide, float high, int seed, int octaves)
        {
            float sum = 0f, weight = 0.5f, total = 0f;
            for (int o = 0; o < octaves; o++)
            {
                sum += Noise(x, y, wide, high, seed + o * 17) * weight;
                total += weight;
                weight *= 0.5f;
                wide *= 0.5f;
                high *= 0.5f;
            }

            return Mathf.Clamp01((sum / total - 0.5f) * 1.35f + 0.5f);
        }

        /// <summary>Smooth noise that meets itself at the sheet's sides.</summary>
        private static float Noise(float x, float y, float wide, float high, int seed)
        {
            int across = Mathf.Max(1, Mathf.RoundToInt(Wide / wide));
            float u = x * across / Wide, v = y / high;
            int i = Mathf.FloorToInt(u), j = Mathf.FloorToInt(v);
            float a = u - i, b = v - j;
            a = a * a * (3f - 2f * a);
            b = b * b * (3f - 2f * b);
            float H(int p, int q) => Hash(p % across, q, seed);
            return Mathf.Lerp(Mathf.Lerp(H(i, j), H(i + 1, j), a), Mathf.Lerp(H(i, j + 1), H(i + 1, j + 1), a), b);
        }

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0xFFFFFF;
            }
        }
    }
}

using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    public enum Surface
    {
        Steel, Honed, DarkIron, Brass, Silver, Gold, Walnut, DarkWood, Leather, Cord, Linen, Skin, Cloth, Bone, Stone, Soot,

        // Small plain colours (0.12.2), which share the last band with soot.
        RedGem, BlueGem, GreenGem, AmberGem, Clay, AshClay, BlueGlass, GreenGlass, Cork, Copper, Ember, Eye, Iris, Leaf, Crystal, Paper,

        // People and their clothes (0.12.3), on the upper half of the sheet.
        Hair, Mail, Wool, RedWool,

        // The five people's own colouring.
        SkinPale, SkinDark, SkinOlive, Lips, LipsPale, LipsDark, HairGrey, HairRed, HairBlack, HairDark,

        // The dead (0.12.5).
        DeadSkin, Rot,

        // A head with a picture of its own (0.14.7): not on the sheet.
        Face,
    }

    /// <summary>
    /// One sheet of painted surfaces, made in code (0.12.1): a band across the sheet for each, repeating along its length,
    /// with a strip below it for that surface's worn edges. There is a sheet for each grade, from rusty to polished.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class PaintedSurfaces
    {
        public const int Grades = 4;
        private const int Size = 2048;
        private const int Bands = 16;
        private const int BandHeight = Size / Bands;
        private const int Tall = Size * 2;
        private const int FaceFrom = 6, FaceTo = 94, EdgeFrom = 102, EdgeTo = 124;
        private const string Folder = "Assets/_Project/Materials/Painted";
        private const string Edition = "24";

        /// <summary>Changes whenever the sheet does, so that what is laid out on it can be made again.</summary>
        public static string Sheet => Edition;

        private const int Cells = 16;

        /// <summary>Sheet pixels to a metre of surface.</summary>
        private const float Density = 1400f;

        /// <summary>How much of a surface fits across its band, in metres.</summary>
        public const float BandAcross = (FaceTo - FaceFrom) / Density;

        /// <summary>A place on a surface: metres along it, and 0 to 1 across its band.</summary>
        public static Vector2 At(Surface surface, float along, float across) =>
            new Vector2(Across(surface, along), (Band(surface) * BandHeight + Mathf.Lerp(FaceFrom, FaceTo, across)) / Tall);

        /// <summary>A place on a surface's worn edge: 0 at the very edge, 1 where it has blended into the face.</summary>
        public static Vector2 Edge(Surface surface, float along, float inward) =>
            new Vector2(Across(surface, along), (Band(surface) * BandHeight + Mathf.Lerp(EdgeFrom, EdgeTo, inward)) / Tall);

        public static int Band(Surface surface) => surface >= Surface.Hair ? Bands + (surface - Surface.Hair) : Mathf.Min((int)surface, Bands - 1);

        public static bool IsSkin(Surface surface) => surface == Surface.Skin || surface >= Surface.SkinPale && surface <= Surface.LipsDark || surface >= Surface.DeadSkin;

        public static bool IsHair(Surface surface) => surface == Surface.Hair || surface >= Surface.HairGrey && surface <= Surface.HairDark;

        /// <summary>How far up the sheet another person's skin is from the first's: what is shared is shifted by this.</summary>
        public static float ToSkin(Surface surface) => (Band(surface) - Band(Surface.Skin)) * (float)BandHeight / Tall;

        /// <summary>The surface painted at a place on the sheet.</summary>
        private static Surface Painted(int band, int x) =>
            band >= Bands ? (Surface)Mathf.Min((int)Surface.Hair + band - Bands, (int)Surface.Rot) : (Surface)(band < Bands - 1 ? band : band + x * Cells / Size);

        /// <summary>Metres along a surface, or the middle of its cell for a plain colour.</summary>
        private static float Across(Surface surface, float along) =>
            surface < Surface.Soot || surface >= Surface.Hair ? along * Density / Size : ((int)surface - (int)Surface.Soot + 0.5f) / Cells;

        /// <summary>How wide the worn line is along a surface's edges, in metres. 0 for none.</summary>
        public static float EdgeWidth(Surface surface)
        {
            switch (surface)
            {
                case Surface.Steel: case Surface.DarkIron: case Surface.Brass: case Surface.Silver: case Surface.Gold: case Surface.Copper: return 0.0016f;
                case Surface.Walnut: case Surface.DarkWood: case Surface.Stone: return 0.0018f;
                case Surface.Leather: case Surface.Bone: case Surface.Clay: case Surface.AshClay: return 0.0012f;
                case Surface.RedGem: case Surface.BlueGem: case Surface.GreenGem: case Surface.AmberGem: case Surface.BlueGlass: case Surface.GreenGlass: case Surface.Crystal: return 0.0007f;
                default: return 0f;
            }
        }

        /// <summary>The sheet's materials, plain to Exquisite, made again if the painting has changed.</summary>
        public static Material[] Materials()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Materials", "Painted");
            }

            var made = new Material[Grades];
            for (int grade = 0; grade < Grades; grade++)
            {
                made[grade] = Sheeted(grade);
            }

            return made;
        }

        /// <summary>The master's finish (0.17.9): watered steel, gilt edges, ebony and oxblood. For weapons alone.</summary>
        public static Material Mastered() => Sheeted(Grades);

        private static Material Sheeted(int grade)
        {
            {
                string colour = $"{Folder}/Painted_{grade}.jpg", metal = $"{Folder}/Painted_{grade}_Metal.png", path = $"{Folder}/Painted_{grade}.mat";
                var importer = AssetImporter.GetAtPath(colour) as TextureImporter;
                if (importer == null || importer.userData != Edition || !File.Exists(metal))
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
        }

        /// <summary>The plain sheet, able to glow.</summary>
        public static Material Warning()
        {
            const string path = Folder + "/Painted_Warning.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Materials()[0]);
                AssetDatabase.CreateAsset(material, path);
            }

            material.CopyPropertiesFromMaterial(Materials()[0]);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            material.SetColor("_EmissionColor", Color.black);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void Paint(int grade, string colourPath, string metalPath)
        {
            var colours = new Color32[Size * Tall];
            var metals = new Color32[Size / 2 * Tall / 2];
            float wear = new[] { 1f, 0.55f, 0.25f, 0f, 0f }[grade];
            Parallel.For(0, Tall, y =>
            {
                int band = y / BandHeight, row = y % BandHeight;
                for (int x = 0; x < Size; x++)
                {
                    (Color colour, float metal, float smooth) = Pixel(Painted(band, x), x, row, wear, grade == Grades);
                    colours[y * Size + x] = colour;
                    if ((x & 1) == 0 && (y & 1) == 0)
                    {
                        metals[y / 2 * (Size / 2) + x / 2] = new Color(metal, metal, metal, smooth);
                    }
                }
            });

            var sheet = new Texture2D(Size, Tall, TextureFormat.RGB24, false);
            sheet.SetPixels32(colours);
            File.WriteAllBytes(colourPath, sheet.EncodeToJPG(93));
            Object.DestroyImmediate(sheet);
            sheet = new Texture2D(Size / 2, Tall / 2, TextureFormat.RGBA32, false);
            sheet.SetPixels32(metals);
            File.WriteAllBytes(metalPath, sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
            Import(colourPath, true);
            Import(metalPath, false);
        }

        private static void Import(string path, bool colour)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.sRGBTexture = colour;
            importer.wrapModeU = TextureWrapMode.Repeat;
            importer.wrapModeV = TextureWrapMode.Clamp;
            importer.anisoLevel = 8;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = Tall;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.userData = Edition;
            importer.SaveAndReimport();
        }

        // ------------------------------------------------------------------ Painting

        private static Color Rgb(int hex) => new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f);

        private static (Color colour, float metal, float smooth) Pixel(Surface surface, int x, int row, float wear, bool master = false)
        {
            Color colour = default;
            bool edge = row >= (FaceTo + EdgeFrom) / 2;
            float across = Mathf.Clamp01(edge ? (row - EdgeFrom) / (float)(EdgeTo - EdgeFrom) : (row - FaceFrom) / (float)(FaceTo - FaceFrom));
            float y = edge ? FaceFrom + 30 + across * 4f : row;
            int seed = (int)surface * 131;
            float broad = Fbm(x, y, 170f, 60f, seed, 3);
            float fine = Fbm(x, y, 22f, 16f, seed + 7, 3);
            float speck = Noise(x, y, 3f, 3f, seed + 13);
            float metal = 0f, smooth = 0.15f;
            switch (surface)
            {
                case Surface.Steel:
                    Metal(0x3d4047, 0x6a6e76, 0x8d929a, 0.62f, 0.5f, 1f);
                    break;
                case Surface.Honed:
                    Metal(0x7d828a, 0xa4a9b0, 0xc8ccd0, 0.6f, 0.58f, 0.45f);
                    break;
                case Surface.DarkIron:
                    Metal(0x1f2024, 0x34363b, 0x4c4f55, 0.55f, 0.38f, 1f);
                    // Cared for, it is blued and polished.
                    colour = Color.Lerp(colour, Rgb(0x4a5468), (1f - wear) * 0.4f);
                    smooth += (1f - wear) * 0.14f;
                    break;
                case Surface.Brass:
                    Metal(0x3a2e1c, 0x6f5835, 0x977d4e, 0.55f, 0.5f, 0f);
                    colour = Color.Lerp(colour, Rgb(0x2b3329), wear * 0.85f * Smooth(0.4f, 0.62f, Fbm(x, y, 60f, 34f, seed + 31, 4)));
                    break;
                case Surface.Silver:
                    Metal(0x4a4c52, 0x858990, 0xb4b8be, 0.65f, 0.58f, 0f);
                    colour = Color.Lerp(colour, Rgb(0x25252a), wear * 0.6f * Smooth(0.5f, 0.75f, broad));
                    break;
                case Surface.Gold:
                    Metal(0x6b4a14, 0xa87a26, 0xd9ab4a, 0.68f, 0.6f, 0f);
                    break;
                case Surface.Walnut:
                    Wood(0x24130b, 0x4a2a18, 0x6d4227);
                    break;
                case Surface.DarkWood:
                    Wood(0x15100c, 0x2e211a, 0x463429);
                    break;
                case Surface.Leather:
                {
                    float cracks = Mathf.Abs(Fbm(x, y, 34f, 26f, seed + 3, 3) - 0.5f) * 2f;
                    colour = Three(0x1d120c, 0x3f281a, 0x5e3f2a, 0.25f + 0.5f * broad + 0.25f * fine);
                    colour = Color.Lerp(Rgb(0x140c08), colour, Smooth(0f, 0.09f + wear * 0.05f, cracks));
                    colour = Color.Lerp(colour, Rgb(0x7a5a40), wear * 0.35f * Smooth(0.62f, 0.8f, fine));
                    smooth = 0.34f - wear * 0.12f;
                    break;
                }

                case Surface.Cord:
                {
                    // Twisted strands, lying at a slant.
                    float twist = Mathf.Repeat((x + y * 1.4f) / 16f, 1f);
                    float round = Mathf.Sin(twist * Mathf.PI);
                    colour = Three(0x15100d, 0x4a3a2a, 0x75603f, round * 0.8f + 0.2f * speck);
                    colour = Color.Lerp(colour, Rgb(0x2a1d14), wear * 0.55f * Smooth(0.45f, 0.7f, broad));
                    smooth = 0.12f;
                    break;
                }

                case Surface.Linen:
                {
                    float weave = Mathf.Sin(x * Mathf.PI * 2f / 8f) * 0.5f + Mathf.Sin(y * Mathf.PI * 2f / 7f) * 0.5f;
                    colour = Three(0x46423b, 0x736e63, 0x969084, 0.32f + 0.4f * broad + 0.1f * weave + 0.2f * speck);
                    colour = Color.Lerp(colour, Rgb(0x3c2b1d), 0.26f * Smooth(0.45f, 0.85f, Fbm(x, y, 70f, 60f, seed + 5, 4)));
                    smooth = 0.06f;
                    break;
                }

                case Surface.Skin: Flesh(0x98755f, 0x7a5945, 0x33231c, 0x84493b); break;
                case Surface.SkinPale: Flesh(0xa8816c, 0x886250, 0x3a2822, 0x91503f); break;
                case Surface.SkinDark: Flesh(0x573a2a, 0x40291d, 0x170e0a, 0x552c20); break;
                case Surface.SkinOlive: Flesh(0x8d6b52, 0x6e4f3b, 0x2e1f17, 0x7a4836); break;
                case Surface.DeadSkin: Flesh(0x666a58, 0x4a4e40, 0x1c1c16, 0x4d3f38); break;
                case Surface.Rot: Flesh(0x47201a, 0x311410, 0x120706, 0x5a2a20); break;
                case Surface.Lips: Flesh(0x6a4d43, 0x523931, 0x261815, 0x5c3a34); break;
                case Surface.LipsPale: Flesh(0x775449, 0x5e4038, 0x2c1b18, 0x68413a); break;
                case Surface.LipsDark: Flesh(0x432b24, 0x321f1a, 0x140c0a, 0x40261f); break;
                case Surface.Cloth:
                {
                    float weave = Mathf.Sin((x + y) * Mathf.PI * 2f / 8f);
                    colour = Three(0x17130f, 0x332a22, 0x4b3f33, 0.35f + 0.4f * broad + 0.08f * weave + 0.15f * speck);
                    smooth = 0.06f;
                    break;
                }

                case Surface.Bone:
                    colour = Three(0x4e4230, 0x9a8a6a, 0xc7b994, 0.2f + 0.6f * broad + 0.2f * fine);
                    smooth = 0.25f;
                    break;
                case Surface.Stone:
                    colour = Three(0x26272a, 0x47494b, 0x66686a, 0.15f + 0.5f * broad + 0.35f * fine);
                    break;
                case Surface.RedGem: Plain(0x4a0810, 0x7a0f1a, 0.85f); break;
                case Surface.BlueGem: Plain(0x123058, 0x2a64a0, 0.85f); break;
                case Surface.GreenGem: Plain(0x0b3a24, 0x1c6b42, 0.85f); break;
                case Surface.AmberGem: Plain(0x6b3308, 0xb8641a, 0.85f); break;
                case Surface.Clay: Plain(0x4a2a1c, 0x74452e, 0.14f); break;
                case Surface.AshClay: Plain(0x35322e, 0x54504a, 0.12f); break;
                case Surface.BlueGlass: Plain(0x27506e, 0x5088a8, 0.86f); break;
                case Surface.GreenGlass: Plain(0x16271c, 0x31503a, 0.84f); break;
                case Surface.Cork: Plain(0x4c3622, 0x7a5a3a, 0.08f); break;
                case Surface.Eye: Plain(0x7d7567, 0xa89f8f, 0.45f); break;
                case Surface.Leaf: Plain(0x1a2816, 0x3f5a2c, 0.2f); break;
                case Surface.Crystal: Plain(0x5f6a66, 0xb4bfb4, 0.8f); break;
                case Surface.Paper: Plain(0x5a4c36, 0x9a8a68, 0.08f); break;
                case Surface.Iris: Plain(0x0c0d0f, 0x1f2529, 0.85f); break;
                case Surface.Hair: Strands(0x0d0907, 0x2b1d14, 0x4c3626); break;
                case Surface.HairGrey: Strands(0x26272a, 0x505254, 0x7f8183); break;
                case Surface.HairRed: Strands(0x1f0c06, 0x4e2212, 0x7d3f20); break;
                case Surface.HairBlack: Strands(0x060606, 0x121112, 0x252324); break;
                case Surface.HairDark: Strands(0x0a0605, 0x20140e, 0x3b271b); break;

                case Surface.Mail:
                {
                    // Rows of rings, each hanging from two above.
                    const float Ring = 16f;
                    int line = Mathf.FloorToInt(y / (Ring * 0.6875f));
                    float cx = Mathf.Repeat(x + (line & 1) * Ring * 0.5f, Ring) - Ring * 0.5f, cy = Mathf.Repeat(y, Ring * 0.6875f) - Ring * 0.34f;
                    float ring = 1f - Smooth(0.6f, 2.4f, Mathf.Abs(Mathf.Sqrt(cx * cx + cy * cy * 1.5f) - 5.6f));
                    Metal(0x24262a, 0x55585e, 0x8a8e95, 0.6f, 0.5f, 0.8f);
                    colour = Color.Lerp(Rgb(0x0b0b0c), colour * (0.8f + 0.5f * Mathf.Clamp01(cy / 6f + 0.5f)), ring);
                    metal *= ring;
                    smooth = Mathf.Lerp(0.05f, smooth, ring);
                    break;
                }

                case Surface.Wool: Woven(0x101a1b, 0x22373a, 0x3b5554); break;
                case Surface.RedWool: Woven(0x1d0a0a, 0x47181a, 0x6e2c2a); break;
                case Surface.Ember: Plain(0x8a2c08, 0xd8601a, 0.4f); break;
                case Surface.Copper:
                    Metal(0x4a2214, 0x8a4a2c, 0xb8704a, 0.6f, 0.52f, 0f);
                    colour = Color.Lerp(colour, Rgb(0x2f4a40), wear * 0.5f * Smooth(0.5f, 0.75f, fine));
                    break;
                default:
                    colour = Three(0x050505, 0x0d0c0c, 0x181615, fine);
                    break;
            }

            if (edge)
            {
                WornEdge();
            }

            if (master)
            {
                Finish();
            }

            colour.a = 1f;
            return (colour, metal, smooth);

            // Layers of steel folded together and etched, with gold wherever there is brass or a worn edge.
            void Finish()
            {
                float bare = edge ? 1f - Smooth(0.3f, 0.75f, across) : 0f;
                switch (surface)
                {
                    case Surface.Steel: case Surface.Honed: case Surface.DarkIron: case Surface.Silver:
                    {
                        float flow = y * 0.085f + Fbm(x, y, 150f, 44f, seed + 71, 3) * 7f + Fbm(x, y, 46f, 18f, seed + 73, 3) * 2.2f;
                        float layer = Smooth(0.2f, 0.8f, Mathf.Abs(flow - Mathf.Floor(flow) - 0.5f) * 2f);
                        bool blade = surface == Surface.Honed || surface == Surface.Silver;
                        colour = Color.Lerp(Rgb(blade ? 0x2c333d : 0x14181f), Rgb(blade ? 0xb4bfca : 0x66727f), layer * 0.85f + 0.15f * fine);
                        metal = 0.72f;
                        smooth = 0.5f + 0.16f * layer;
                        break;
                    }

                    case Surface.Brass:
                        Metal(0x6b4a14, 0xa87a26, 0xd9ab4a, 0.7f, 0.64f, 0f);
                        return;
                    case Surface.Walnut: case Surface.DarkWood:
                        colour = Color.Lerp(colour * 0.5f, Rgb(0x32100d), 0.3f);
                        smooth = 0.6f;
                        break;
                    case Surface.Leather: case Surface.Cord:
                        colour = Color.Lerp(colour, Rgb(0x541713), 0.55f);
                        break;
                    default:
                        return;
                }

                if (edge && surface != Surface.Honed && surface != Surface.Leather)
                {
                    colour = Color.Lerp(colour, Rgb(0xcf9f45), bare * 0.85f);
                    metal = Mathf.Lerp(metal, 0.75f, bare);
                }
            }

            // Clean at the foot of the band, grimy at its head: the mesh says how dirty each place is.
            void Flesh(int clean, int worn, int dirt, int flush)
            {
                float grime = Mathf.Clamp01(across * 1.15f - 0.1f + (fine - 0.5f) * 0.45f + (broad - 0.5f) * 0.3f);
                colour = Three(clean, worn, dirt, grime);
                colour = Color.Lerp(colour, Rgb(flush), 0.22f * Smooth(0.5f, 0.75f, broad) * (1f - grime));
                colour *= 0.94f + 0.12f * speck;
                smooth = 0.3f - grime * 0.18f;
            }

            void Strands(int dark, int middle, int light)
            {
                float strands = Noise(x, y, 260f, 2.6f, seed + 4) * 0.6f + Noise(x, y, 120f, 5f, seed + 6) * 0.4f;
                colour = Three(dark, middle, light, 0.1f + strands * 0.7f + broad * 0.2f);
                smooth = 0.28f;
            }

            void Woven(int dark, int middle, int light)
            {
                float weave = Mathf.Sin((x + y) * Mathf.PI * 2f / 8f);
                colour = Three(dark, middle, light, 0.3f + 0.4f * broad + 0.08f * weave + 0.17f * speck);
                // Faded and muddied when neglected.
                colour = Color.Lerp(colour, Rgb(0x2c251d), wear * 0.55f * Smooth(0.5f, 0.76f, Fbm(x, y, 120f, 50f, seed + 5, 4)));
                smooth = 0.06f;
            }

            void Plain(int dark, int light, float gloss)
            {
                colour = Color.Lerp(Rgb(dark), Rgb(light), 0.2f + 0.55f * across + 0.25f * fine);
                colour = Color.Lerp(colour, Rgb(dark) * 0.6f, wear * 0.35f * Smooth(0.55f, 0.8f, fine));
                smooth = gloss * (1f - wear * 0.3f);
            }

            void Metal(int dark, int middle, int light, float shine, float gloss, float rusts)
            {
                float brushed = Noise(x, y, 90f, 1.7f, seed + 17);
                float tone = 0.18f + 0.42f * broad + 0.2f * fine + 0.2f * brushed + (1f - wear) * 0.12f;
                Color made = Three(dark, middle, light, tone);
                float pits = Smooth(0.66f, 0.8f, Noise(x, y, 7f, 6f, seed + 23) * 0.6f + fine * 0.4f) * wear;
                made = Color.Lerp(made, Rgb(dark) * 0.6f, pits * 0.8f);
                float scratch = Scratches(x, y, seed) * (0.25f + wear * 0.6f);
                made = Color.Lerp(made, Rgb(light) * 1.12f, scratch * 0.55f);
                float rust = rusts * Smooth(0.66f - wear * 0.2f, 0.84f - wear * 0.16f, Fbm(x, y, 85f, 40f, seed + 41, 4)) * Mathf.Clamp01(wear * 1.5f);
                made = Color.Lerp(made, Three(0x24120b, 0x4c2614, 0x7a4220, fine * 0.7f + speck * 0.35f), rust * 0.88f);
                colour = made;
                metal = Mathf.Lerp(shine, 0.05f, Mathf.Max(rust, pits * 0.6f));
                smooth = Mathf.Lerp(gloss - wear * 0.16f + brushed * 0.05f, 0.08f, rust);
            }

            void Wood(int dark, int middle, int light)
            {
                float bend = Fbm(x, y, 260f, 40f, seed + 2, 2) * 26f;
                float grain = Noise(x, y + bend, 420f, 5f, seed + 4) * 0.55f + Noise(x, y + bend, 200f, 2.2f, seed + 6) * 0.45f;
                colour = Three(dark, middle, light, 0.12f + grain * 0.62f + broad * 0.22f);
                // The years' rings, each its own weight (0.14.9).
                float rings = (y + bend + Fbm(x, y, 190f, 30f, seed + 12, 2) * 14f) / 8.5f, year = rings - Mathf.Floor(rings);
                float heavy = 0.3f + 0.7f * Hash(Mathf.FloorToInt(rings), 21, seed + 14);
                colour = Color.Lerp(colour, Rgb(dark) * 0.75f, Smooth(0.4f, 0.92f, year) * (1f - Smooth(0.94f, 1f, year)) * 0.55f * heavy);
                colour = Color.Lerp(colour, Rgb(light) * 1.08f, (1f - Smooth(0.03f, 0.3f, year)) * 0.3f * heavy);
                float pores = Smooth(0.7f, 0.82f, Noise(x, y + bend, 46f, 1.5f, seed + 8));
                colour = Color.Lerp(colour, Rgb(dark) * 0.7f, pores * 0.6f);
                colour = Color.Lerp(colour, Rgb(dark), wear * 0.5f * Smooth(0.48f, 0.74f, Fbm(x, y, 130f, 48f, seed + 9, 3)));
                float dents = Scratches(x, y, seed + 50) * wear;
                colour = Color.Lerp(colour, Rgb(light) * 1.15f, dents * 0.4f);
                // Neglected wood goes grey and dull; cared-for wood is oiled.
                colour = Color.Lerp(colour, new Color(colour.grayscale, colour.grayscale, colour.grayscale) * 0.85f, wear * 0.45f);
                smooth = 0.5f - wear * 0.34f;
            }

            void WornEdge()
            {
                float ragged = across + (Noise(x, 0f, 26f, 1f, seed + 61) - 0.5f) * 0.75f + (Noise(x, 0f, 7f, 1f, seed + 67) - 0.5f) * 0.4f;
                float bare = 1f - Smooth(0.35f, 0.8f, ragged);
                Color rub;
                switch (surface)
                {
                    case Surface.Steel: rub = Rgb(0xb4b9bf); break;
                    case Surface.DarkIron: rub = Rgb(0x84888f); break;
                    case Surface.Brass: rub = Rgb(0xc4a872); break;
                    case Surface.Silver: rub = Rgb(0xe2e5ea); break;
                    case Surface.Gold: rub = Rgb(0xf6d27c); break;
                    case Surface.Walnut: rub = Rgb(0x9a6a43); break;
                    case Surface.DarkWood: rub = Rgb(0x6e5644); break;
                    case Surface.Leather: rub = Rgb(0x85634a); break;
                    case Surface.Bone: rub = Rgb(0xe0d4b2); break;
                    case Surface.Copper: rub = Rgb(0xe0a27c); break;
                    case Surface.Stone: rub = Rgb(0x8a8c8e); break;
                    default: rub = colour * 1.7f; break;
                }

                colour = Color.Lerp(colour, rub, bare * 0.85f);
                metal = metal > 0f ? Mathf.Lerp(metal, 0.7f, bare) : 0f;
                smooth = Mathf.Lerp(smooth, metal > 0f ? 0.6f : 0.3f, bare);
            }
        }

        private static Color Three(int dark, int middle, int light, float t)
        {
            t = Mathf.Clamp01(t);
            return t < 0.5f ? Color.Lerp(Rgb(dark), Rgb(middle), t * 2f) : Color.Lerp(Rgb(middle), Rgb(light), t * 2f - 1f);
        }

        private static float Smooth(float from, float to, float value)
        {
            float t = Mathf.Clamp01((value - from) / (to - from));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Thin straight scores, mostly along the surface.</summary>
        private static float Scratches(float x, float y, int seed)
        {
            float most = 0f;
            for (int layer = 0; layer < 2; layer++)
            {
                const float Cell = 128f;
                int cell = Mathf.FloorToInt(x / Cell);
                for (int c = cell - 1; c <= cell; c++)
                {
                    int wrapped = ((c % 16) + 16) % 16;
                    float ax = c * Cell + Hash(wrapped, layer, seed) * Cell, ay = Hash(wrapped, layer + 9, seed) * 96f;
                    float length = 30f + Hash(wrapped, layer + 19, seed) * 95f, slope = (Hash(wrapped, layer + 29, seed) - 0.5f) * 0.7f;
                    float along = (x - ax) / length;
                    if (along >= 0f && along <= 1f)
                    {
                        most = Mathf.Max(most, (1f - Smooth(0.3f, 1.3f, Mathf.Abs(y - ay - (x - ax) * slope))) * Mathf.Sin(along * Mathf.PI));
                    }
                }
            }

            return most;
        }

        private static float Fbm(float x, float y, float wide, float high, int seed, int octaves)
        {
            float sum = 0f, weight = 0.5f, total = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Noise(x, y, wide, high, seed + i * 57) * weight;
                total += weight;
                weight *= 0.5f;
                wide *= 0.5f;
                high *= 0.5f;
            }

            return sum / total;
        }

        /// <summary>Smooth noise, 0 to 1, that repeats along the sheet.</summary>
        private static float Noise(float x, float y, float wide, float high, int seed)
        {
            int around = Mathf.Max(1, Mathf.RoundToInt(Size / wide));
            float fx = x / Size * around, fy = y / high;
            int ix = Mathf.FloorToInt(fx), iy = Mathf.FloorToInt(fy);
            float tx = fx - ix, ty = fy - iy;
            tx = tx * tx * (3f - 2f * tx);
            ty = ty * ty * (3f - 2f * ty);
            int x0 = ((ix % around) + around) % around, x1 = (x0 + 1) % around;
            return Mathf.Lerp(Mathf.Lerp(Hash(x0, iy, seed), Hash(x1, iy, seed), tx), Mathf.Lerp(Hash(x0, iy + 1, seed), Hash(x1, iy + 1, seed), tx), ty);
        }

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                h = (h ^ (h >> 15)) * 2246822519u;
                return ((h ^ (h >> 16)) & 0xffffff) / 16777215f;
            }
        }
    }
}

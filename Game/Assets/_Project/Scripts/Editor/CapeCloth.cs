using System.IO;
using System.Threading.Tasks;
using Deepfall.Player;
using Deepfall.Progression;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Paints the capes (0.14.9): one sheet for all nine, each with its own weave, border, emblem, hem and lining, worn and
    /// stained like everything else. Laid out by <see cref="CapeLook"/>.
    /// </summary>
    public static class CapeCloth
    {
        private const string Edition = "1";
        private const string Folder = "Assets/_Project/Materials/Painted";
        private const int Size = 2048;
        private const float Wide = 0.74f, Long = 1.04f;

        public static Material Material()
        {
            const string path = Folder + "/Capes.png", at = Folder + "/Capes.mat";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null || importer.userData != Edition)
            {
                Directory.CreateDirectory(Folder);
                File.WriteAllBytes(path, Paint());
                AssetDatabase.ImportAsset(path);
                importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.maxTextureSize = Size;
                importer.alphaIsTransparency = false;
                importer.mipMapsPreserveCoverage = true;
                importer.alphaTestReferenceValue = 0.5f;
                importer.anisoLevel = 4;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.userData = Edition;
                importer.SaveAndReimport();
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(at);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, at);
            }

            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", 0.5f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            material.SetFloat("_Smoothness", 0.14f);
            material.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static byte[] Paint()
        {
            var dots = new Color32[Size * Size];
            int capes = CapeRules.All.Count;
            void Fill(Rect part, System.Func<float, float, Color> made)
            {
                // A little past its edges, so that nothing bleeds in from next door at a distance.
                int x0 = Mathf.Max(0, (int)part.x - 5), x1 = Mathf.Min(Size, (int)part.xMax + 5), y0 = Mathf.Max(0, (int)part.y - 5), y1 = Mathf.Min(Size, (int)part.yMax + 5);
                Parallel.For(y0, y1, y =>
                {
                    for (int x = x0; x < x1; x++)
                    {
                        Color c = made(Mathf.Clamp01((x + 0.5f - part.x) / part.width), Mathf.Clamp01((y + 0.5f - part.y) / part.height));
                        dots[y * Size + x] = new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), c.a);
                    }
                });
            }

            for (int n = 0; n < capes; n++)
            {
                int cape = n;
                Color cloth = CapeRules.All[n].Cloth, trim = CapeRules.All[n].Trim;
                Fill(CapeLook.Face(n), (u, v) => Face(cape, (u - 0.5f) * Wide, (1f - v) * Long, cloth, trim));
                Fill(CapeLook.Mantle(n), (u, v) => Mantle(cape, u, v, cloth, trim));
                Fill(CapeLook.Lining(n), (u, v) => Lining(cape, u, v, cloth, trim));
            }

            foreach (bool iron in new[] { false, true })
            {
                Fill(CapeLook.Metal(iron), (u, v) =>
                {
                    float r = new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f, a = Mathf.Atan2(v - 0.5f, u - 0.5f);
                    Color made = Color.Lerp(iron ? Rgb(0x2c2e33) : Rgb(0x4a3315), iron ? Rgb(0x80858d) : Rgb(0xb48a45), 0.25f + 0.6f * Fbm(u * 9f, v * 9f, 5));
                    // A rope edge and a worn boss.
                    made *= Mathf.Lerp(1f, 0.55f + 0.6f * Mathf.Abs(Mathf.Sin(a * 9f + r * 6f)), Step(0.66f, 0.72f, r));
                    made = Color.Lerp(made, iron ? Rgb(0xb4b9bf) : Rgb(0xe0bd78), (1f - Step(0f, 0.4f, r)) * 0.6f);
                    made.a = 1f;
                    return made;
                });
            }

            var sheet = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            sheet.SetPixels32(dots);
            byte[] png = sheet.EncodeToPNG();
            Object.DestroyImmediate(sheet);
            return png;
        }

        // ------------------------------------------------------------------ The cloth

        /// <summary>x from the middle and y down from the neck, in metres.</summary>
        private static Color Face(int cape, float x, float y, Color cloth, Color trim)
        {
            float edge = Wide * 0.5f - Mathf.Abs(x), hem = Hem(cape, x), left = hem - y;
            Color made = Woven(cape, x, y, cloth);

            // What is woven or sewn all over it.
            switch (cape)
            {
                case 2: // Wayfarer: a dark check, as shepherds wear.
                {
                    float a = Band(Mathf.Repeat(x, 0.11f) - 0.055f, 0.012f), b = Band(Mathf.Repeat(y, 0.11f) - 0.055f, 0.012f);
                    made = Color.Lerp(made, cloth * 0.42f, Mathf.Max(a, b) * 0.4f + a * b * 0.35f);
                    break;
                }
                case 3: // Survivor: patch upon patch.
                    for (int i = 0; i < 9; i++)
                    {
                        float px = (Hash(i, 3) - 0.5f) * 0.62f, py = 0.2f + Hash(i, 5) * 0.72f, turn = (Hash(i, 7) - 0.5f) * 0.7f;
                        Vector2 q = Spin(new Vector2(x - px, y - py), turn);
                        float inside = Mathf.Min(0.045f + Hash(i, 9) * 0.04f - Mathf.Abs(q.x), 0.045f + Hash(i, 11) * 0.05f - Mathf.Abs(q.y));
                        if (inside > -0.012f)
                        {
                            Color patch = Color.Lerp(i % 3 == 0 ? Rgb(0x4d3a2a) : i % 3 == 1 ? Rgb(0x5a5a50) : Rgb(0x6a4a38), cloth, 0.25f) * (0.75f + 0.5f * Fbm(x * 40f, y * 40f, i));
                            made = Color.Lerp(made, patch, Step(0f, 0.002f, inside));
                            made *= Mathf.Lerp(1f, 0.6f, Band(inside, 0.003f));
                            float along = Mathf.Abs(q.x) > Mathf.Abs(q.y) ? q.y : q.x;
                            made = Color.Lerp(made, trim, Band(inside, 0.009f) * Step(0.1f, 0.4f, Mathf.Sin(along * 480f)) * 0.9f);
                        }
                    }

                    break;
                case 4: // Deepwalker: darker and darker, with cold lights far down.
                    made = Color.Lerp(made, Rgb(0x04060f), Step(0.3f, 1.05f, y) * 0.8f);
                    for (int i = 0; i < 46; i++)
                    {
                        var at = new Vector2((Hash(i, 21) - 0.5f) * 0.7f, 0.5f + Hash(i, 23) * 0.5f);
                        made = Color.Lerp(made, trim * 1.1f, (1f - Step(0.0012f, 0.0045f, (new Vector2(x, y) - at).magnitude)) * 0.75f);
                    }

                    break;
                case 5: // Gilded: brocade, a flower in every lozenge.
                {
                    float a = Mathf.Repeat((x + y * 0.62f) / 0.12f, 1f) - 0.5f, b = Mathf.Repeat((x - y * 0.62f) / 0.12f, 1f) - 0.5f;
                    float line = Mathf.Max(Band(Mathf.Abs(a) - 0.5f, 0.07f), Band(Mathf.Abs(b) - 0.5f, 0.07f));
                    float r = Mathf.Sqrt(a * a + b * b), petals = 0.2f + 0.1f * Mathf.Cos(Mathf.Atan2(b, a) * 4f);
                    made = Color.Lerp(made, cloth * 0.45f, line * 0.75f);
                    made = Color.Lerp(made, trim * 0.95f, (1f - Step(petals - 0.03f, petals, r)) * 0.55f);
                    break;
                }
                case 6: // Guildsman: hide, cut in panels and laced.
                {
                    float seam = Mathf.Abs(Mathf.Abs(x) - 0.17f);
                    made = Color.Lerp(made, cloth * 0.35f, Band(seam, 0.006f));
                    made = Color.Lerp(made, trim * 0.9f, Band(seam - 0.004f, 0.009f) * Step(0.35f, 0.6f, Mathf.Sin(y * 190f)) * 0.85f);
                    break;
                }
            }

            // Its border: down the sides and along the hem.
            float rim = Mathf.Min(edge, left), run = edge < left ? y : x;
            float width = cape switch { 0 => 0.062f, 1 => 0.045f, 2 => 0.05f, 3 => 0f, 4 => 0.05f, 5 => 0.075f, 6 => 0.05f, 7 => 0.05f, _ => 0.066f };
            if (width > 0f && rim < width)
            {
                float t = rim / width;
                Color ground = cape switch { 0 => Rgb(0x1c0b0d), 5 => Rgb(0x4a1216), 7 => trim * 0.85f, 1 => Rgb(0x15171b), _ => cloth * 0.45f };
                ground *= 0.8f + 0.4f * Fbm(x * 60f, y * 60f, 77);
                made = Color.Lerp(made, ground, 0.92f);
                float drawn = Border(cape, run / width, t);
                Color thread = (cape == 7 ? cloth : trim) * Thread(x, y);
                made = Color.Lerp(made, thread, drawn * Kept(x, y, 0.5f));
                made *= Mathf.Lerp(1f, 0.55f, Band(t - 0.985f, 0.05f));
            }

            // The emblem, embroidered between the shoulders.
            var e = new Vector2(x, 0.47f - y) / 0.135f;
            if (Mathf.Abs(e.x) < 1.5f && Mathf.Abs(e.y) < 1.6f)
            {
                float d = Emblem(cape, e);
                made = Color.Lerp(made, cloth * 0.25f, (1f - Step(0.03f, 0.085f, d)) * 0.85f);
                Color thread = (cape == 7 ? trim : trim * 1.05f) * Thread(x, y);
                made = Color.Lerp(made, thread, (1f - Step(-0.012f, 0.012f, d)) * Kept(x, y, 0.44f));
            }

            // Worn: mud splashed up from the road, rain, old blood, and light rubbed onto the folds.
            float mud = Step(0.32f, 0.02f, left + (Fbm(x * 9f, y * 7f, 31) - 0.5f) * 0.34f) * (cape == 5 || cape == 8 ? 0.45f : 0.78f);
            made = Color.Lerp(made, Rgb(0x2a2118) * (0.6f + 0.7f * Fbm(x * 45f, y * 45f, 33)), mud);
            float stain = Step(0.6f, 0.74f, Fbm(x * 5f + cape * 7f, y * 5f, 35));
            made *= Mathf.Lerp(1f, 0.7f, stain);
            float blood = Step(0.7f, 0.76f, Fbm(x * 8f + cape * 13f, y * 6f, 37)) * (cape == 5 ? 0f : 0.55f);
            made = Color.Lerp(made, Rgb(0x2b0b0a), blood);
            made *= Mathf.Lerp(0.72f, 1f, Step(0f, 0.12f, y));

            // Threads along a raw edge, and holes.
            float bare = left + (Fbm(x * 150f, y * 12f, 39) - 0.5f) * 0.024f;
            float torn = cape == 0 || cape == 3 ? 0.735f : 0.79f;
            float hole = Fbm(x * 11f + cape * 3f, y * 11f, 41);
            bool gone = bare < 0f || hole > torn && y > 0.62f && rim > 0.03f;
            made *= gone ? 0.5f : Mathf.Lerp(0.55f, 1f, Mathf.Min(Step(0f, 0.012f, bare), y > 0.62f ? 1f - Step(torn - 0.03f, torn, hole) * 0.6f : 1f));
            made.a = gone ? 0f : 1f;
            return made;
        }

        /// <summary>Where the cloth ends, in metres down from the neck.</summary>
        private static float Hem(int cape, float x)
        {
            float rag = Fbm(x * 14f, cape * 5f, 51);
            switch (cape)
            {
                case 0: // In long points, rotted unevenly.
                    return 1.035f - 0.13f * Mathf.Abs(Mathf.Repeat(x / 0.123f, 1f) - 0.5f) * 2f * (0.4f + rag * 1.2f);
                case 1: // Straight, with a notch or two.
                    return 1.03f - Step(0.62f, 0.66f, rag) * 0.05f;
                case 3: // Whatever is left.
                    return 1.03f - Mathf.Pow(rag, 1.6f) * 0.24f;
                case 4: // Like a wave.
                    return 1.03f - 0.035f * (1f + Mathf.Sin(x * 42f)) - rag * 0.03f;
                case 5: // Scalloped.
                    return 0.995f + 0.04f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Repeat(x / 0.0925f, 1f) * 2f - 1f, 2f)));
                case 6: // Cut in a fringe.
                    return Mathf.Repeat(x / 0.0154f, 1f) < 0.16f ? 0.965f : 1.03f - rag * 0.03f;
                case 8: // Four broad tails.
                    return 1.035f - 0.07f * Mathf.Pow(Mathf.Abs(Mathf.Repeat(x / 0.185f, 1f) - 0.5f) * 2f, 3f);
                default:
                    return 1.03f - Step(0.55f, 0.75f, rag) * 0.045f;
            }
        }

        private static Color Woven(int cape, float x, float y, Color cloth)
        {
            float large = Fbm(x * 4f, y * 3f, cape + 61), fine = Fbm(x * 30f, y * 22f, cape + 63);
            float weave = cape == 6 ? Fbm(x * 120f, y * 120f, 65) : 0.5f + 0.25f * Mathf.Sin(x * 1500f) + 0.25f * Mathf.Sin(y * 1500f + (Mathf.Repeat(x * 240f, 2f) < 1f ? 0f : 3.1f));
            float tone = 0.5f + large * 0.52f + (fine - 0.5f) * 0.42f + (weave - 0.5f) * 0.24f;
            // Creases, where it is always folded.
            float crease = Mathf.Abs(Fbm(x * 9f, y * 1.6f, cape + 67) - 0.5f) * 2f;
            tone *= Mathf.Lerp(0.74f, 1.05f, Step(0f, 0.16f, crease));
            Color made = cloth * tone;
            // Faded where the light has been.
            float grey = made.grayscale;
            return Color.Lerp(made, new Color(grey, grey, grey) * 1.15f, 0.22f + 0.2f * Step(0.5f, 0.8f, large));
        }

        /// <summary>The pattern in a border: s along it and t in from its edge, both in border widths.</summary>
        private static float Border(int cape, float s, float t)
        {
            float lines = Mathf.Max(Band(t - 0.12f, 0.06f), Band(t - 0.88f, 0.06f));
            float m = t - 0.5f, p;
            switch (cape)
            {
                case 0: // Thorns on a stem.
                    p = Mathf.Repeat(s, 1f) - 0.5f;
                    return Mathf.Max(lines, Mathf.Max(Band(m - 0.12f * Mathf.Sin(s * Mathf.PI * 2f), 0.07f), Band(Mathf.Abs(m) - 0.3f + Mathf.Abs(p) * 0.9f, 0.06f) * (Mathf.Abs(p) < 0.24f ? 1f : 0f)));
                case 1: // Rivets.
                    p = Mathf.Repeat(s, 0.8f) - 0.4f;
                    return Mathf.Max(lines, 1f - Step(0.13f, 0.18f, Mathf.Sqrt(p * p + m * m)));
                case 2: // Leaves, one side then the other.
                {
                    float k = Mathf.Repeat(s, 1.2f) / 0.6f, half = Mathf.Repeat(k, 1f) - 0.5f, side = k < 1f ? 1f : -1f, leaf = m * side - 0.18f;
                    return Mathf.Max(Band(m, 0.05f), 1f - Step(0.13f, 0.17f, Mathf.Sqrt(half * half * 0.36f + leaf * leaf * 1.1f)));
                }
                case 4: // Waves breaking.
                    p = Mathf.Repeat(s / 1.1f, 1f);
                    return Mathf.Max(lines, Mathf.Max(Band(m - 0.22f * Mathf.Sin(p * Mathf.PI * 2f), 0.08f), Band(m + 0.1f - 0.22f * Mathf.Sin(p * Mathf.PI * 2f), 0.045f)));
                case 5: // Coins between twisted cords.
                    p = Mathf.Repeat(s, 0.7f) - 0.35f;
                    return Mathf.Max(lines, Mathf.Max(Band(Mathf.Sqrt(p * p + m * m) - 0.21f, 0.06f), 1f - Step(0.06f, 0.1f, Mathf.Abs(p) + Mathf.Abs(m))));
                case 6: // Tooled knotwork.
                    return Mathf.Max(lines, Mathf.Max(Band(m - 0.24f * Mathf.Sin(s * 5f), 0.07f), Band(m + 0.24f * Mathf.Sin(s * 5f), 0.07f)));
                case 7: // Two plain lines, and small hearts' points between.
                    p = Mathf.Abs(Mathf.Repeat(s, 0.9f) - 0.45f);
                    return Mathf.Max(lines, 1f - Step(0.12f, 0.17f, p + Mathf.Abs(m)));
                default: // A chain of rings, each through the next.
                    p = Mathf.Repeat(s, 0.5f) - 0.25f;
                    return Mathf.Max(lines, Mathf.Max(Band(Mathf.Sqrt((p - 0.25f) * (p - 0.25f) + m * m) - 0.24f, 0.05f), Mathf.Max(Band(Mathf.Sqrt((p + 0.25f) * (p + 0.25f) + m * m) - 0.24f, 0.05f), Band(Mathf.Sqrt(p * p + m * m) - 0.24f, 0.05f))));
            }
        }

        /// <summary>How far outside the emblem a place is; below 0 is inside. It fits roughly from -1 to 1.</summary>
        private static float Emblem(int cape, Vector2 p)
        {
            var q = new Vector2(Mathf.Abs(p.x), p.y);
            switch (cape)
            {
                case 0: // The Abbot's bell, in a ring of rays.
                {
                    float half = p.y > 0.3f ? 0.24f - (p.y - 0.3f) * 0.75f : 0.24f + Mathf.Pow(Mathf.Clamp01((0.3f - p.y) / 0.75f), 2.2f) * 0.28f;
                    float bell = Mathf.Max(q.x - half, Mathf.Max(p.y - 0.5f, -0.45f - p.y));
                    bell = Mathf.Max(bell, 0.035f - Mathf.Abs(p.y + 0.28f));
                    float d = Mathf.Min(bell, Mathf.Min((p - new Vector2(0f, -0.55f)).magnitude - 0.09f, Mathf.Abs((p - new Vector2(0f, 0.58f)).magnitude - 0.08f) - 0.03f));
                    float a = Mathf.Atan2(p.x, p.y), ray = Mathf.Repeat(a / (Mathf.PI / 8f) + 0.5f, 1f) - 0.5f, r = p.magnitude;
                    return Mathf.Min(d, Mathf.Max(Mathf.Abs(ray) * 0.4f * r - 0.05f * (1.25f - r) / 0.4f, Mathf.Max(0.86f - r, r - 1.24f)));
                }
                case 1: // A tower shield, and a grave blade behind it.
                {
                    float shield = Mathf.Max(q.x - 0.52f + Mathf.Max(0f, -p.y) * Mathf.Max(0f, -p.y) * 0.75f, Mathf.Max(p.y - 0.6f + q.x * 0.16f, -0.82f - p.y));
                    float field = shield + 0.13f;
                    float d = Mathf.Max(shield, -field);
                    d = Mathf.Min(d, Mathf.Max(Mathf.Min(q.x - 0.06f, Mathf.Max(q.x - 0.26f, Mathf.Abs(p.y - 0.22f) - 0.055f)), field + 0.05f));
                    d = Mathf.Min(d, Mathf.Max(q.x - 0.055f, Mathf.Max(0.64f - p.y, p.y - 1f)));
                    return Mathf.Min(d, Mathf.Max(q.x - 0.24f, Mathf.Abs(p.y - 0.74f) - 0.045f));
                }
                case 2: // A traveller's star.
                {
                    float d = 9f;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector2 r = Spin(p, i * Mathf.PI / 4f);
                        float tall = i % 2 == 0 ? 1f : 0.58f;
                        // Half of each point is left open, as on a compass.
                        d = Mathf.Min(d, r.y < 0f || r.x < 0.012f ? 9f : (r.x * tall + r.y * 0.17f - 0.17f * tall) / tall);
                        d = Mathf.Min(d, r.y < 0f ? 9f : Mathf.Abs(Mathf.Abs(r.x) * tall + r.y * 0.17f - 0.17f * tall) / tall - 0.016f + (r.y > tall ? 1f : 0f));
                    }

                    return Mathf.Min(d, Mathf.Abs(p.magnitude - 0.72f) - 0.03f);
                }
                case 3: // Ten strokes, one for every time.
                {
                    float d = 9f;
                    for (int g = 0; g < 2; g++)
                    {
                        var at = new Vector2(p.x, p.y - (g == 0 ? 0.42f : -0.42f));
                        for (int i = 0; i < 4; i++)
                        {
                            d = Mathf.Min(d, Line(at, new Vector2(-0.45f + i * 0.3f + 0.03f, 0.31f), new Vector2(-0.45f + i * 0.3f - 0.02f, -0.3f)) - 0.05f);
                        }

                        d = Mathf.Min(d, Line(at, new Vector2(-0.68f, -0.2f), new Vector2(0.68f, 0.2f)) - 0.05f);
                    }

                    return d + (Fbm(p.x * 9f, p.y * 9f, 71) - 0.5f) * 0.05f;
                }
                case 4: // A stair going down into an eye of light.
                {
                    float d = Mathf.Abs(p.magnitude - 0.95f) - 0.045f;
                    for (int i = 0; i < 5; i++)
                    {
                        float half = 0.68f - i * 0.12f;
                        d = Mathf.Min(d, Mathf.Max(q.x - half, Mathf.Abs(p.y - 0.42f + i * 0.2f) - 0.045f));
                    }

                    return Mathf.Min(d, Mathf.Abs(p.x) + Mathf.Abs(p.y + 0.64f) - 0.14f);
                }
                case 5: // A crown above a coin.
                {
                    float coin = Mathf.Abs((p - new Vector2(0f, -0.34f)).magnitude - 0.44f) - 0.055f;
                    coin = Mathf.Min(coin, Mathf.Abs(p.x) * 1.3f + Mathf.Abs(p.y + 0.34f) - 0.24f);
                    float peak = 0.42f + 0.42f * Mathf.Abs(Mathf.Repeat(p.x / 0.5f + 0.5f, 1f) - 0.5f) * -2f + 0.42f;
                    float crown = Mathf.Max(q.x - 0.6f - (p.y - 0.3f) * 0.2f, Mathf.Max(0.24f - p.y, (p.y - peak - 0.12f) * 0.5f));
                    crown = Mathf.Max(crown, 0.025f - Mathf.Abs(p.y - 0.36f));
                    return Mathf.Min(coin, crown);
                }
                case 6: // Hammer over anvil.
                {
                    float anvil = Mathf.Max(Mathf.Abs(p.x - 0.04f) - 0.62f, Mathf.Abs(p.y + 0.2f) - 0.12f);
                    anvil = Mathf.Min(anvil, Mathf.Max(q.x - 0.2f - Mathf.Max(0f, -0.55f - p.y) * 0.8f, Mathf.Abs(p.y + 0.55f) - 0.28f));
                    anvil = Mathf.Min(anvil, Mathf.Max(Mathf.Abs(p.x) - 0.46f, Mathf.Abs(p.y + 0.86f) - 0.07f));
                    Vector2 h = Spin(p - new Vector2(0.05f, 0.42f), 0.6f);
                    float hammer = Mathf.Min(Mathf.Max(Mathf.Abs(h.x) - 0.26f, Mathf.Abs(h.y - 0.26f) - 0.12f), Mathf.Max(Mathf.Abs(h.x) - 0.05f, Mathf.Abs(h.y + 0.1f) - 0.42f));
                    return Mathf.Min(anvil, hammer);
                }
                case 7: // An open hand.
                {
                    float d = Mathf.Max(Mathf.Abs(p.x) - 0.3f, Mathf.Abs(p.y + 0.3f) - 0.3f) - 0.08f;
                    float[] tall = { 0.52f, 0.78f, 0.84f, 0.66f };
                    for (int i = 0; i < 4; i++)
                    {
                        float x = -0.29f + i * 0.193f;
                        d = Mathf.Min(d, Line(p, new Vector2(x, -0.1f), new Vector2(x * 1.35f, tall[i])) - 0.078f);
                    }

                    d = Mathf.Min(d, Line(p, new Vector2(0.24f, -0.4f), new Vector2(0.68f, 0.08f)) - 0.09f);
                    // A ring in the palm.
                    return Mathf.Max(d, 0.03f - Mathf.Abs((p - new Vector2(0f, -0.28f)).magnitude - 0.17f));
                }
                default: // Four rings, each through its neighbours.
                {
                    float d = 9f;
                    for (int i = 0; i < 4; i++)
                    {
                        float a = Mathf.PI * (0.25f + i * 0.5f);
                        d = Mathf.Min(d, Mathf.Abs((p - new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.46f).magnitude - 0.45f) - 0.055f);
                    }

                    return Mathf.Min(d, Mathf.Abs(p.x) + Mathf.Abs(p.y) - 0.12f);
                }
            }
        }

        // ------------------------------------------------------------------ Mantle and lining

        /// <summary>u round the shoulders; v from the lower edge up to the neck.</summary>
        private static Color Mantle(int cape, float u, float v, Color cloth, Color trim)
        {
            float x = u * 0.95f, y = v * 0.22f;
            if (CapeLook.MantleOf(cape) == CapeMantle.Fur)
            {
                Color root = cape == 5 ? Rgb(0x8d8470) : cape == 3 ? Rgb(0x2b2620) : Rgb(0x17141c), tip = cape == 5 ? Rgb(0xe6dfcd) : cape == 3 ? Rgb(0x857a6a) : Rgb(0x67616f);
                float lie = (Fbm(x * 14f, y * 14f, 81) - 0.5f) * 0.08f, strand = Noise((x + lie) * 420f, y * 34f, 83) * 0.6f + Noise((x + lie) * 190f, y * 18f, 85) * 0.4f;
                float clump = Fbm((x + lie) * 34f, y * 12f, 87);
                Color fur = Color.Lerp(root, tip, Step(0.22f, 0.86f, strand * 0.55f + clump * 0.6f));
                if (cape == 5)
                {
                    // Ermine: black tails in rows.
                    float row = Mathf.Floor(v * 4f), tu = Mathf.Repeat(u * 13f + row * 0.5f, 1f) - 0.5f, tv = Mathf.Repeat(v * 4f, 1f) - 0.5f;
                    fur = Color.Lerp(fur, Rgb(0x14110f), (1f - Step(0.05f, 0.11f, Mathf.Abs(tu) + Mathf.Abs(tv) * 0.16f)) * Step(0.42f, 0.2f, Mathf.Abs(tv)));
                }

                fur.a = 1f;
                return fur;
            }

            Color made = Woven(cape == 1 ? 6 : cape, x + 0.3f, y, cape == 1 ? Rgb(0x2b2723) : cape == 6 ? cloth * 0.75f : cloth * 0.88f);
            // The lower edge, cut to a pattern.
            float cut = cape switch
            {
                1 => 0.10f * Step(0.86f, 0.9f, Mathf.Abs(Mathf.Repeat(u * 9f, 1f) * 2f - 1f)),
                4 => 0.2f * Mathf.Abs(Mathf.Repeat(u * 15f, 1f) * 2f - 1f),
                6 => 0.17f * (1f - Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Repeat(u * 11f, 1f) * 2f - 1f, 2f)))),
                7 => 0.02f,
                _ => 0.08f * Fbm(u * 30f, cape, 91),
            };
            float left = v - cut;
            made = Color.Lerp(made, trim * Thread(x, y), Mathf.Max(Band(left - 0.11f, 0.028f), cape == 7 ? Band(left - 0.2f, 0.028f) : 0f) * Kept(x, y, 0.45f));
            if (cape == 1 || cape == 4)
            {
                // Studs on the Warden's leather; scales on the Deepwalker's.
                float su = Mathf.Repeat(u * (cape == 1 ? 18f : 30f) + (cape == 4 ? Mathf.Floor(v * 6f) * 0.5f : 0f), 1f) - 0.5f, sv = cape == 1 ? (left - 0.28f) * 4.4f : Mathf.Repeat(v * 6f, 1f) - 0.2f;
                float r = Mathf.Sqrt(su * su + sv * sv);
                made = cape == 1 ? Color.Lerp(made, Rgb(0x8a9098) * (1.15f - r * 1.6f), 1f - Step(0.17f, 0.22f, r)) : left > 0.2f ? made * Mathf.Lerp(0.55f, 1.25f, Step(0.75f, 0.3f, r)) : made;
            }

            made *= Mathf.Lerp(0.6f, 1f, Step(0f, 0.05f, left)) * Mathf.Lerp(1f, 0.7f, Step(0.8f, 1f, v));
            made.a = left < 0f ? 0f : 1f;
            return made;
        }

        private static Color Lining(int cape, float u, float v, Color cloth, Color trim)
        {
            Color of = cape switch { 0 => Rgb(0x1d1618), 1 => Rgb(0x3a2c22), 2 => Rgb(0x4a3f2c), 3 => Rgb(0x3b342a), 4 => Rgb(0x1f3d46), 5 => Rgb(0x5a1a1e), 6 => Rgb(0x5a4a38), 7 => Rgb(0x6e2422), _ => Rgb(0x4b4852) };
            float x = u * 0.7f, y = v;
            Color made = Woven(cape, x, y + 3f, of) * Mathf.Lerp(0.75f, 1f, Step(0.6f, 0.2f, Fbm(x * 5f, y * 5f, 95)));
            // Cut and torn just as the outside is.
            made.a = Face(cape, (u - 0.5f) * Wide, (1f - v) * Long, cloth, trim).a;
            return made;
        }

        // ------------------------------------------------------------------ Small parts

        /// <summary>Stitches, lying side by side at a slant.</summary>
        private static float Thread(float x, float y) => 0.72f + 0.3f * Mathf.Abs(Mathf.Sin((x * 0.8f + y) * 620f)) + (Fbm(x * 50f, y * 50f, 97) - 0.5f) * 0.5f;

        /// <summary>How much of the thread is still there.</summary>
        private static float Kept(float x, float y, float share) => 1f - Step(share + 0.17f, share + 0.26f, Fbm(x * 26f, y * 26f, 99)) * 0.85f;

        private static float Band(float away, float half) => 1f - Step(half * 0.6f, half, Mathf.Abs(away));

        private static float Line(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            return (p - a - ab * Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude)).magnitude;
        }

        private static Vector2 Spin(Vector2 p, float by) => new Vector2(p.x * Mathf.Cos(by) - p.y * Mathf.Sin(by), p.x * Mathf.Sin(by) + p.y * Mathf.Cos(by));

        private static float Step(float from, float to, float value)
        {
            float t = Mathf.Clamp01((value - from) / (to - from));
            return t * t * (3f - 2f * t);
        }

        private static Color Rgb(int hex) => new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f);

        private static float Hash(int i, int j, int seed = 0)
        {
            unchecked
            {
                uint h = (uint)(i * 374761393 + j * 668265263 + seed * 982451653);
                h = (h ^ h >> 13) * 1274126177u;
                return ((h ^ h >> 16) & 0xffffff) / 16777215f;
            }
        }

        private static float Noise(float x, float y, int seed)
        {
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
            float u = Step(0f, 1f, x - i), v = Step(0f, 1f, y - j);
            return Mathf.Lerp(Mathf.Lerp(Hash(i, j, seed), Hash(i + 1, j, seed), u), Mathf.Lerp(Hash(i, j + 1, seed), Hash(i + 1, j + 1, seed), u), v);
        }

        private static float Fbm(float x, float y, int seed) =>
            Noise(x, y, seed) * 0.5f + Noise(x * 2.1f, y * 2.1f, seed + 1) * 0.3f + Noise(x * 4.3f, y * 4.3f, seed + 2) * 0.2f;
    }
}

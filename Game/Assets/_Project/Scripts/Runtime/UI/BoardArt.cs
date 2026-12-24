using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>The iron-bound board behind the inventory's pages (0.17.6): dark leather, a double rim and bracketed corners, drawn here.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class BoardArt
    {
        private const int Size = 128;
        private const int Border = 46;

        private static Sprite _board;
        private static Sprite _line;

        public static Sprite Board
        {
            get
            {
                if (_board == null)
                {
                    _board = Sprite.Create(Draw(), new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(Border, Border, Border, Border));
                    _board.name = "UiBoard";
                }

                return _board;
            }
        }

        /// <summary>A rule that fades out towards both ends.</summary>
        public static Sprite Line
        {
            get
            {
                if (_line == null)
                {
                    Texture2D texture = New(64, 2);
                    for (int x = 0; x < 64; x++)
                    {
                        float a = Mathf.Sin((x + 0.5f) / 64f * Mathf.PI);
                        texture.SetPixel(x, 0, new Color(1f, 1f, 1f, a));
                        texture.SetPixel(x, 1, new Color(1f, 1f, 1f, a));
                    }

                    texture.Apply(false, false);
                    _line = Sprite.Create(texture, new Rect(0f, 0f, 64f, 2f), new Vector2(0.5f, 0.5f));
                    _line.name = "UiLine";
                }

                return _line;
            }
        }

        private static Texture2D New(int wide, int high) => new Texture2D(wide, high, TextureFormat.RGBA32, false)
        {
            name = "UiBoard",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };

        private static Texture2D Draw()
        {
            Texture2D texture = New(Size, Size);
            Color hide = UiTheme.Hex(0x100f11, 0.97f), rim = UiTheme.Hex(0x1b1a1d, 1f), iron = UiTheme.Hex(0x4c4a4d), bright = UiTheme.Hex(0x9b958c), dark = UiTheme.Hex(0x060607);
            for (int py = 0; py < Size; py++)
            {
                for (int px = 0; px < Size; px++)
                {
                    // Measured in from the nearest corner, so all four match.
                    int x = Mathf.Min(px, Size - 1 - px), y = Mathf.Min(py, Size - 1 - py);
                    int edge = Mathf.Min(x, y), far = Mathf.Max(x, y), sum = x + y;
                    Color c = edge < 1 ? dark : edge < 3 ? iron : edge < 9 ? rim : edge < 10 ? iron : hide;
                    // A darker fall towards the rim.
                    c = edge >= 10 && edge < 22 ? Color.Lerp(dark, hide, (edge - 10) / 12f + 0.25f) : c;
                    if (far < 40 && edge < 11)
                    {
                        // The bracket: a thick band along both sides, pointed where it ends.
                        bool inside = far < 40 - Mathf.Abs(edge - 5);
                        c = !inside ? c : edge < 2 || edge > 8 ? bright : Color.Lerp(iron, bright, py > Size / 2 ? 0.35f : 0.12f);
                        c = inside && edge > 3 && edge < 7 && (far == 24 || far == 25 || far == 26) ? dark : c;
                    }

                    // A brace across the corner, and a stud within it.
                    c = sum >= 27 && sum <= 29 && edge >= 10 ? bright : c;
                    c = sum < 27 && edge >= 10 ? rim : c;
                    int stud = Mathf.Abs(x - 6) + Mathf.Abs(y - 6);
                    c = stud <= 4 ? (stud == 4 ? dark : UiTheme.Gold) : c;
                    // The corner is cut off.
                    c = sum < 4 ? Color.clear : sum < 6 ? bright : c;
                    texture.SetPixel(px, py, c);
                }
            }

            texture.Apply(false, false);
            return texture;
        }
    }
}

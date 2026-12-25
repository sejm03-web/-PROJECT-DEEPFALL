using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>
    /// The interface's own pictures (0.19.1): thorned frames, bars, slots and signs, all packed in one. They are drawn by
    /// ArtSource/uiframes.py, which also writes the table saying where each lies. One unit is one pixel at 1080p.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class UiArt
    {
        /// <summary>Pixels to a unit in the packed picture.</summary>
        public const float Fineness = 2f;

        public sealed class Piece
        {
            public Sprite Sprite;
            /// <summary>How far it reaches beyond what it frames, for thorns and shadows.</summary>
            public Vector2 Margin;
            public Vector2 Size;
            /// <summary>Drawn out between its ends or corners, which keep their shape.</summary>
            public bool Drawn;
        }

        private static Dictionary<string, Piece> _pieces;
        private static Texture2D _hide;

        /// <summary>The dark hide behind a menu.</summary>
        public static Texture2D Hide => _hide != null ? _hide : (_hide = Resources.Load<Texture2D>("UI/Board"));

        public static Piece Get(string name)
        {
            if (_pieces == null || !_pieces.TryGetValue(name, out Piece piece) || piece.Sprite == null)
            {
                Load();
                if (!_pieces.TryGetValue(name, out piece))
                {
                    Debug.LogError($"DEEPFALL: there is no interface picture called {name}.");
                    piece = new Piece { Size = Vector2.one };
                    _pieces[name] = piece;
                }
            }

            return piece;
        }

        private static void Load()
        {
            _pieces = new Dictionary<string, Piece>();
            var picture = Resources.Load<Texture2D>("UI/Frames");
            var table = Resources.Load<TextAsset>("UI/Pieces");
            if (picture == null || table == null)
            {
                return;
            }

            foreach (string line in table.text.Split('\n'))
            {
                string[] part = line.Trim().Split(' ');
                if (part.Length != 11 || part[0] == "name")
                {
                    continue;
                }

                float N(int i) => float.Parse(part[i], CultureInfo.InvariantCulture);
                var border = new Vector4(N(7), N(8), N(9), N(10));
                var sprite = Sprite.Create(picture, new Rect(N(1), N(2), N(3), N(4)), new Vector2(0.5f, 0.5f), 100f * Fineness, 0, SpriteMeshType.FullRect, border);
                sprite.name = "Ui" + part[0];
                _pieces[part[0]] = new Piece
                {
                    Sprite = sprite,
                    Margin = new Vector2(N(5), N(6)),
                    Size = new Vector2(N(3), N(4)) / Fineness - new Vector2(N(5), N(6)) * 2f,
                    Drawn = border != Vector4.zero,
                };
            }
        }
    }
}

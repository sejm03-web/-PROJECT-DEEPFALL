using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>
    /// DEEPFALL's colours, typefaces (Cinzel for titles, EB Garamond for the rest) and scale (0.6.3). Everything is laid out
    /// on a 1080-line page and grows with the screen. The parts the interface is made of are in <see cref="UiKit"/>.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class UiTheme
    {
        // ------------------------------------------------------------------ Colours

        public static readonly Color Silver = Hex(0x8f8a86);
        public static readonly Color Parchment = Hex(0xe6dccb);
        public static readonly Color Grey = Hex(0x9a9188);
        public static readonly Color Gold = Hex(0xd9b45a);
        public static readonly Color Danger = Hex(0xd0503c);

        // ------------------------------------------------------------------ Scale

        /// <summary>The design height everything is sized for.</summary>
        public const float DesignHeight = 1080f;
        public const float DesignWidth = 1920f;

        /// <summary>Gap kept clear at the screen's edges at 1080p (a webcam on top of the monitor hid text once).</summary>
        public const float EdgeMargin = 40f;

        /// <summary>The scale for a screen this many pixels tall.</summary>
        public static float UnitFor(float screenHeight) => Mathf.Max(0.5f, screenHeight / DesignHeight);

        /// <summary>The scale for the current screen: 1 at 1080p, 1.33 at 1440p, 2 at 4K.</summary>
        public static float Unit => UnitFor(Screen.width, Screen.height);

        /// <summary>By height, or by width on a screen narrower than usual, so that a whole page always fits (0.19.1).</summary>
        public static float UnitFor(float screenWidth, float screenHeight) => Mathf.Min(UnitFor(screenHeight), Mathf.Max(0.5f, screenWidth / DesignWidth));

        // ------------------------------------------------------------------ Fonts

        private static Font _title;
        private static Font _body;

        /// <summary>Cinzel: small-caps serif for titles and headings.</summary>
        public static Font TitleFont => _title != null ? _title : (_title = Load("Fonts/Cinzel"));

        /// <summary>EB Garamond: the serif for body text and numbers.</summary>
        public static Font Font => _body != null ? _body : (_body = Load("Fonts/EBGaramond"));

        private static Font Load(string path)
        {
            var font = Resources.Load<Font>(path);
            return font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        // ------------------------------------------------------------------ Helpers

        public static Color Hex(int rgb, float alpha = 1f) =>
            new Color(((rgb >> 16) & 0xff) / 255f, ((rgb >> 8) & 0xff) / 255f, (rgb & 0xff) / 255f, alpha);
    }
}

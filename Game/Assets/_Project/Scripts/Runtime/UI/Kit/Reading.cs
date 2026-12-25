using System;
using System.Collections.Generic;
using Deepfall.Audio;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>
    /// How easily the interface reads (0.19.4): the size of its words, and whether they stand on plain dark backs. Everything
    /// made of the shared parts is kept here, so that a change shows at once, and whoever lays words out looks at
    /// <see cref="Version"/> to lay them out again.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Reading
    {
        public static readonly string[] Names = { "Normal", "Large", "Largest" };
        private static readonly float[] Shares = { 1f, 1.12f, 1.25f };

        /// <summary>What a plain back is filled with.</summary>
        public static readonly Color PlainBack = UiTheme.Hex(0x0d0c0e);

        private static readonly List<(Text Text, int Size)> Words = new List<(Text, int)>();
        private static readonly List<(Graphic Back, Action<bool> Paint)> Backs = new List<(Graphic, Action<bool>)>();
        private static int _wordsUntilSweep = 1024;
        private static int _backsUntilSweep = 256;
        private static bool _read;
        private static int _size;
        private static bool _plain;

        /// <summary>A number that changes whenever words or backs do.</summary>
        public static int Version { get; private set; }

        /// <summary>0 normal, 1 large, 2 largest.</summary>
        public static int TextSize
        {
            get
            {
                Read();
                return _size;
            }
        }

        public static bool Plain
        {
            get
            {
                Read();
                return _plain;
            }
        }

        /// <summary>How large words of a usual size are drawn now.</summary>
        public static int Of(int size) => Of(size, TextSize);

        /// <summary>Small words grow the most. A title is large enough as it is, and would run off its board.</summary>
        public static int Of(int size, int level) =>
            Mathf.RoundToInt(size * Mathf.Lerp(1f, Shares[Mathf.Clamp(level, 0, Shares.Length - 1)], Mathf.InverseLerp(44f, 24f, size)));

        /// <summary>Takes up what the player has chosen in the settings.</summary>
        public static void Apply() => Use(Asked("-deepfallText", GameSettings.TextSize), GameSettings.PlainBacks || Asked("-deepfallPlain", 0) > 0);

        /// <summary>Changes how things read now, without keeping it.</summary>
        public static void Use(int size, bool plain)
        {
            size = Mathf.Clamp(size, 0, Shares.Length - 1);
            if (_read && size == _size && plain == _plain)
            {
                return;
            }

            _read = true;
            _size = size;
            _plain = plain;
            Version++;
            Words.RemoveAll(kept => kept.Text == null);
            Backs.RemoveAll(kept => kept.Back == null);
            foreach ((Text text, int usual) in Words)
            {
                Size(text, usual);
            }

            foreach ((Graphic _, Action<bool> paint) in Backs)
            {
                paint(plain);
            }
        }

        /// <summary>Keeps words at their size, however it changes.</summary>
        public static void Keep(Text text, int size)
        {
            Size(text, size);
            Words.Add((text, size));
            if (Words.Count > _wordsUntilSweep)
            {
                Words.RemoveAll(kept => kept.Text == null);
                _wordsUntilSweep = Mathf.Max(1024, Words.Count * 2);
            }
        }

        /// <summary>Keeps a back painted for whether plain ones are wanted.</summary>
        public static void Keep(Graphic back, Action<bool> paint)
        {
            paint(Plain);
            Backs.Add((back, paint));
            if (Backs.Count > _backsUntilSweep)
            {
                Backs.RemoveAll(kept => kept.Back == null);
                _backsUntilSweep = Mathf.Max(256, Backs.Count * 2);
            }
        }

        private static void Size(Text text, int usual)
        {
            text.fontSize = Of(usual);
            if (text.resizeTextForBestFit)
            {
                text.resizeTextMaxSize = text.fontSize;
            }
        }

        private static void Read()
        {
            if (!_read)
            {
                Apply();
            }
        }

        /// <summary>What a photograph run asks for, which must not touch the player's own settings.</summary>
        private static int Asked(string name, int otherwise)
        {
            string[] words = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(words, name);
            return at >= 0 && at + 1 < words.Length && int.TryParse(words[at + 1], out int level) ? level : otherwise;
        }
    }
}

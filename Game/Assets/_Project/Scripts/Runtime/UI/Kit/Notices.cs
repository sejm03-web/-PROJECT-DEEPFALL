using System.Collections.Generic;
using Deepfall.Items;
using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>
    /// What the game has to say, newest first (0.19.3). Messages down the left edge show them in play, and whatever menu is
    /// open repeats the last (0.19.2): a trader's refusal was hidden behind the very screen it was about.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Notices
    {
        public sealed class Note
        {
            public string Words;
            /// <summary>News of the floor or the fight, rather than small change.</summary>
            public bool Weighty;
            public float Age;
            public float Lasts;
            /// <summary>Where it stands in the column, for easing down as others come in above it.</summary>
            public float Y = -1f;
            internal bool Read;
            internal int Frame;

            public float Level => Mathf.Clamp01(Mathf.Min(Age / 0.15f, (Lasts - Age) / 0.9f));
        }

        public const int Most = 4;

        /// <summary>Seconds a menu shows one for.</summary>
        private const float Shown = 6f;

        private static readonly List<Note> Kept = new List<Note>();
        private static string _words;
        private static float _said = float.NegativeInfinity;

        /// <summary>Those still showing, newest first.</summary>
        public static IReadOnlyList<Note> All => Kept;

        /// <summary>Long enough to read, however long it is.</summary>
        public static float TimeFor(string words) => Mathf.Clamp(3f + words.Length * 0.06f, 4f, 9f);

        public static void Say(string words, bool weighty = false)
        {
            _words = words;
            _said = Time.unscaledTime;
            if (string.IsNullOrEmpty(words))
            {
                return;
            }

            // Said again, it is one message that stays longer.
            Note note = Find(words) ?? new Note { Words = words };
            Kept.Remove(note);
            note.Weighty = weighty;
            note.Age = Mathf.Min(note.Age, 0.15f);
            note.Lasts = TimeFor(words);
            note.Read = false;
            note.Frame = Time.frameCount;
            Kept.Insert(0, note);
            if (Kept.Count > Most)
            {
                Kept.RemoveAt(Most);
            }
        }

        /// <summary>Something picked up off the floor: how many there were before, less what is left lying.</summary>
        public static void Took(ItemStack stack, int before)
        {
            int taken = before - stack.Count;
            if (taken > 0)
            {
                Say(taken > 1 ? $"Took {taken} {stack.Name}" : $"Took {stack.Name}");
            }
        }

        /// <summary>Takes one away early.</summary>
        public static void Forget(string words)
        {
            Note note = Find(words);
            if (note != null)
            {
                note.Age = Mathf.Max(note.Age, note.Lasts - 0.9f);
            }
        }

        /// <summary>Drops whatever was said before this frame: the last place's news means nothing in the next.</summary>
        public static void ForgetOld() => Kept.RemoveAll(note => note.Frame != Time.frameCount);

        /// <summary>Ages them. While held, only those a menu has already repeated.</summary>
        public static void Step(float dt, bool held)
        {
            for (int i = Kept.Count - 1; i >= 0; i--)
            {
                Note note = Kept[i];
                if (held && !note.Read)
                {
                    continue;
                }

                note.Age += dt;
                if (note.Age >= note.Lasts)
                {
                    Kept.RemoveAt(i);
                }
            }
        }

        /// <summary>What has been said since a moment, such as when a menu was opened, or nothing.</summary>
        public static string Since(float moment)
        {
            if (_said < moment || Time.unscaledTime - _said >= Shown || _said > Time.unscaledTime)
            {
                return string.Empty;
            }

            Note note = Find(_words);
            if (note != null)
            {
                note.Read = true;
            }

            return _words;
        }

        private static Note Find(string words)
        {
            foreach (Note note in Kept)
            {
                if (note.Words == words)
                {
                    return note;
                }
            }

            return null;
        }
    }
}

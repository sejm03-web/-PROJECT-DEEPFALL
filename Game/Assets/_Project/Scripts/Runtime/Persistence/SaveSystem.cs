using System;
using System.IO;
using UnityEngine;

namespace Deepfall.Persistence
{
    /// <summary>What a save slot holds, for choosing between them (0.8.10).</summary>
    public struct SlotSummary
    {
        public bool Empty;
        public bool Unreadable;
        /// <summary>Who plays it, as CharacterRules counts them; 0 if never chosen.</summary>
        public int Character;
        public int Copper;
        public int DeepestFloor;
        public int Expeditions;
        public DateTime LastPlayed;
    }

    /// <summary>Reads and writes the save file. A missing or unreadable save starts a fresh one; an unreadable one is kept aside.</summary>
    public static class SaveSystem
    {
        public const string FileName = "deepfall_save.json";

        /// <summary>
        /// The save in use: <see cref="FileName"/>, or with -deepfallSave NAME on the command line, a save of its own
        /// (5.5), so two copies of the game on one PC can each keep their own in a co-op test.
        /// </summary>
        public static string DefaultPath => SlotPath(Slot);

        /// <summary>How many saves a player can keep (0.8.10).</summary>
        public const int SlotCount = 3;

        private const string SlotKey = "deepfall.saveSlot";
        private const string OldSaveKey = "deepfall.oldSaveMoved";

        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static int _slot;

        /// <summary>True if this copy of the game was started for a test, with a save apart from the player's own.</summary>
        public static bool UsesTestSave => SlotFileName(Environment.GetCommandLineArgs()) != FileName;

        /// <summary>The save slot in use, 1 to 3: the one last played, until another is chosen.</summary>
        public static int Slot
        {
            get
            {
                if (_slot == 0)
                {
                    _slot = UsesTestSave ? 1 : Mathf.Clamp(PlayerPrefs.GetInt(SlotKey, 1), 1, SlotCount);
                }

                return _slot;
            }
            set
            {
                _slot = Mathf.Clamp(value, 1, SlotCount);
                if (!UsesTestSave)
                {
                    PlayerPrefs.SetInt(SlotKey, _slot);
                    PlayerPrefs.Save();
                }
            }
        }

        /// <summary>A slot's file: slot 1 keeps the name the only save had before there were slots.</summary>
        public static string SlotFile(string baseName, int slot) =>
            slot <= 1 ? baseName : $"{Path.GetFileNameWithoutExtension(baseName)}_slot{slot}.json";

        public static string SlotPath(int slot) =>
            Path.Combine(Application.persistentDataPath, SlotFile(SlotFileName(Environment.GetCommandLineArgs()), slot));

        public static SlotSummary Summarise(int slot) => Summarise(SlotPath(slot));

        /// <summary>Looks at a save without changing anything.</summary>
        public static SlotSummary Summarise(string path)
        {
            foreach (string file in new[] { path, path + ".tmp", path + ".bak" })
            {
                if (TryRead(file, out SaveData data))
                {
                    return new SlotSummary
                    {
                        Character = data.character,
                        Copper = data.copper,
                        DeepestFloor = data.deepestFloor,
                        Expeditions = data.expeditions,
                        LastPlayed = File.GetLastWriteTime(file),
                    };
                }
            }

            return File.Exists(path)
                ? new SlotSummary { Unreadable = true, LastPlayed = File.GetLastWriteTime(path) }
                : new SlotSummary { Empty = true };
        }

        /// <summary>Empties a slot. One copy is kept beside it, ending in .deleted, in case it was a mistake.</summary>
        public static void DeleteSlot(int slot)
        {
            string path = SlotPath(slot);
            try
            {
                if (File.Exists(path))
                {
                    File.Copy(path, path + ".deleted", true);
                }

                Delete(path);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"DEEPFALL: couldn't delete the save ({exception.Message}).");
            }
        }

        /// <summary>The save's file name for these command-line arguments.</summary>
        public static string SlotFileName(string[] args)
        {
            for (int i = 0; args != null && i < args.Length - 1; i++)
            {
                if (args[i] == "-deepfallSave")
                {
                    string slot = args[i + 1];
                    foreach (char c in Path.GetInvalidFileNameChars())
                    {
                        slot = slot.Replace(c.ToString(), string.Empty);
                    }

                    if (slot.Length > 0)
                    {
                        return $"deepfall_save_{slot}.json";
                    }
                }
            }

            // The automated co-op test switches never touch the player's own save: stopping a test mid-expedition
            // would count as abandoning it.
            if (args != null)
            {
                foreach (string arg in args)
                {
                    if (arg == "-deepfallCoopHostOnline" || arg == "-deepfallCoopHost")
                    {
                        return "deepfall_save_testhost.json";
                    }

                    if (arg == "-deepfallCoopJoinCode" || arg == "-deepfallCoopJoin")
                    {
                        return "deepfall_save_testjoin.json";
                    }

                    if (arg == "-deepfallUiShots")
                    {
                        return "deepfall_save_uishots.json";
                    }
                }
            }

            return FileName;
        }

        public static SaveData Load()
        {
            MoveOldSave();
            return Load(DefaultPath);
        }

        /// <summary>
        /// Before 0.2.8 the game was "Game" by "DefaultCompany", so saves lived in a different folder.
        /// Copies such a save across once, so progress isn't lost.
        /// </summary>
        private static void MoveOldSave()
        {
            // Only ever into slot 1, and only once: a slot emptied on purpose, or a test's, must stay empty.
            if (UsesTestSave || Slot != 1 || PlayerPrefs.GetInt(OldSaveKey, 0) != 0)
            {
                return;
            }

            try
            {
                PlayerPrefs.SetInt(OldSaveKey, 1);
                if (File.Exists(DefaultPath))
                {
                    return;
                }

                DirectoryInfo companyFolder = Directory.GetParent(Application.persistentDataPath);
                string old = companyFolder?.Parent == null ? null : Path.Combine(companyFolder.Parent.FullName, "DefaultCompany", "Game", FileName);
                if (old != null && File.Exists(old))
                {
                    Directory.CreateDirectory(Application.persistentDataPath);
                    File.Copy(old, DefaultPath);
                    Debug.Log($"DEEPFALL: copied the save from {old}.");
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"DEEPFALL: couldn't copy the old save ({exception.Message}).");
            }
        }

        public static void Save(SaveData data) => Save(data, DefaultPath);

        public static SaveData Load(string path)
        {
            // A save written but not yet swapped in (the game stopped mid-save) is the newest one: finish the swap.
            string temporary = path + ".tmp";
            if (File.Exists(temporary) && TryRead(temporary, out _))
            {
                try
                {
                    Swap(temporary, path);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning($"DEEPFALL: couldn't finish an interrupted save ({exception.Message}).");
                }
            }

            if (!File.Exists(path))
            {
                return new SaveData();
            }

            if (TryRead(path, out SaveData data))
            {
                return data;
            }

            // Unreadable: keep a copy to look at, and fall back to the save before it if there is one.
            Debug.LogWarning("DEEPFALL: save file unreadable; trying the previous save.");
            File.Copy(path, path + ".broken", true);
            return TryRead(path + ".bak", out SaveData previous) ? previous : new SaveData();
        }

        /// <summary>
        /// Reads a save from its text. Before version 4 the expedition's fields sat at the top of the save under the
        /// same names, so they are read straight into its own part.
        /// </summary>
        public static SaveData FromJson(string json)
        {
            SaveData data = JsonUtility.FromJson<SaveData>(json);
            if (data != null && data.version < 4)
            {
                data.expedition = JsonUtility.FromJson<ExpeditionState>(json);
            }

            return data;
        }

        private static bool TryRead(string path, out SaveData data)
        {
            data = null;
            try
            {
                data = File.Exists(path) ? FromJson(File.ReadAllText(path)) : null;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"DEEPFALL: couldn't read {Path.GetFileName(path)} ({exception.Message}).");
                return false;
            }

            if (data == null)
            {
                return false;
            }

            data.stash ??= new System.Collections.Generic.List<SavedItem>();
            data.sellBox ??= new System.Collections.Generic.List<SavedItem>();
            data.loadout ??= new SavedLoadout();
            data.Upgrade();
            return true;
        }

        /// <summary>
        /// Writes the save without ever leaving it missing or half-written: the new save goes to a temporary file,
        /// which then replaces the old one in a single step, keeping the old one as a backup. A failure is logged,
        /// never thrown, so a full disk can't interrupt play.
        /// </summary>
        public static bool Save(SaveData data, string path)
        {
            string temporary = path + ".tmp";
            try
            {
                File.WriteAllText(temporary, JsonUtility.ToJson(data, true));
                Swap(temporary, path);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"DEEPFALL: couldn't save ({exception.Message}).");
                return false;
            }
        }

        private static void Swap(string temporary, string path)
        {
            if (File.Exists(path))
            {
                File.Replace(temporary, path, path + ".bak", ignoreMetadataErrors: true);
            }
            else
            {
                File.Move(temporary, path);
            }
        }

        /// <summary>Deletes the save, with its backup and any half-finished save.</summary>
        public static void Delete(string path)
        {
            foreach (string file in new[] { path, path + ".tmp", path + ".bak" })
            {
                if (File.Exists(file))
                {
                    File.Delete(file);
                }
            }
        }
    }
}

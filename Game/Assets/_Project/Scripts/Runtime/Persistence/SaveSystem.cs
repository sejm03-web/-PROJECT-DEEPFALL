using System;
using System.IO;
using UnityEngine;

namespace Deepfall.Persistence
{
    /// <summary>Reads and writes the save file. A missing or unreadable save starts a fresh one; an unreadable one is kept aside.</summary>
    public static class SaveSystem
    {
        public const string FileName = "deepfall_save.json";

        public static string DefaultPath => Path.Combine(Application.persistentDataPath, FileName);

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
            try
            {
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

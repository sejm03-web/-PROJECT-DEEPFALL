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
            if (!File.Exists(path))
            {
                return new SaveData();
            }

            try
            {
                SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                if (data != null)
                {
                    data.stash ??= new System.Collections.Generic.List<SavedItem>();
                    data.sellBox ??= new System.Collections.Generic.List<SavedItem>();
                    data.loadout ??= new SavedLoadout();
                    data.Upgrade();
                    return data;
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"DEEPFALL: save file unreadable ({exception.Message}); starting fresh.");
            }

            File.Copy(path, path + ".broken", true);
            return new SaveData();
        }

        public static void Save(SaveData data, string path)
        {
            // Write to a temporary file first, so a crash mid-write can't corrupt the save.
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, JsonUtility.ToJson(data, true));
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            File.Move(temporary, path);
        }

        public static void Delete(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}

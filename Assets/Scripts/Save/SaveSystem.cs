using System.IO;
using UnityEngine;

namespace CountingStar.Save
{
    /// <summary>
    /// Loads and writes the single save file (JSON) in Application.persistentDataPath.
    /// Writes go to a temporary file first, so a crash mid-write cannot corrupt the save.
    /// </summary>
    public static class SaveSystem
    {
        static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");

        static SaveData current;

        /// <summary>The loaded save, read from disk on first access.</summary>
        public static SaveData Current => current ??= Load();

        public static void Save()
        {
            string tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(Current, true));
            if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null);
            else File.Move(tmp, FilePath);
        }

        static SaveData Load()
        {
            if (!File.Exists(FilePath)) return new SaveData();
            try
            {
                return JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath)) ?? new SaveData();
            }
            catch (System.Exception e)
            {
                string backup = FilePath + ".corrupt";
                File.Copy(FilePath, backup, true);
                Debug.LogError($"Save file could not be read; starting fresh. Copy kept at {backup}\n{e}");
                return new SaveData();
            }
        }
    }
}

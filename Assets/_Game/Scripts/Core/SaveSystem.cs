using System;
using System.IO;
using UnityEngine;

namespace EndlessRunner
{
    /// <summary>JSON persistence with atomic writes, a backup file and validated fallbacks.</summary>
    public sealed class SaveSystem
    {
        private readonly string path;
        /// <summary>The live profile. Never null.</summary>
        public SaveData Data { get; private set; }
        /// <summary>Raised after any persisted change, so UI can refresh.</summary>
        public event Action Changed;

        public SaveSystem(string filePath = null)
        {
            path = filePath ?? Path.Combine(Application.persistentDataPath, "profile.json");
            Load();
        }

        /// <summary>Loads the profile, then its backup, then defaults.</summary>
        public void Load()
        {
            Data = Read(path) ?? Read(path + ".bak") ?? new SaveData();
            Data.Validate();
        }

        /// <summary>Writes the profile. Failure is logged and gameplay continues.</summary>
        public bool Save()
        {
            Data.Validate();
            bool ok = true;
            try
            {
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(Data, true));
                if (File.Exists(path)) { File.Copy(path, path + ".bak", true); File.Delete(path); }
                File.Move(tmp, path);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("Save failed: " + e.Message); ok = false;
            }
            Changed?.Invoke();
            return ok;
        }

        /// <summary>Removes coins when affordable.</summary>
        public bool TrySpend(int amount)
        {
            if (amount < 0 || Data.coins < amount) return false;
            Data.coins -= amount; return true;
        }

        private static SaveData Read(string file)
        {
            try { return File.Exists(file) ? JsonUtility.FromJson<SaveData>(File.ReadAllText(file)) : null; }
            catch (Exception e) when (e is IOException || e is ArgumentException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("Ignoring unreadable save " + Path.GetFileName(file) + ": " + e.Message); return null;
            }
        }
    }
}

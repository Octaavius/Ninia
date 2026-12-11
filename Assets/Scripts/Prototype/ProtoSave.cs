using System;
using System.IO;
using UnityEngine;

namespace NiniaPrototype
{
    /// <summary>
    /// Everything kept between runs. Saved as one JSON file with a version number, so old saves keep loading
    /// after updates: when a field is added, give it a default here; when the meaning of a field changes,
    /// raise CurrentVersion and convert old data in ProtoSave.Migrate.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public int coins;
        public int bestWave;
        public int bestScore;
        public int runs;
    }

    /// <summary>
    /// Loads and writes SaveData (a global service, so static). The file is written to a temporary file first
    /// and then swapped in, so a crash while saving can't leave a half-written save. A save that can't be read
    /// is kept next to it as .bad instead of being overwritten silently.
    /// File: Application.persistentDataPath/ninia_save.json. Editor menu Ninia > Reset Prototype Save deletes it.
    /// </summary>
    public static class ProtoSave
    {
        public const string FileName = "ninia_save.json";

        static SaveData data;

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        /// <summary>The current save, loaded from disk the first time it's needed.</summary>
        public static SaveData Data => data ??= Load();

        static SaveData Load()
        {
            string path = FilePath;
            if (!File.Exists(path)) return new SaveData();
            try
            {
                SaveData loaded = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                if (loaded == null) throw new InvalidDataException("empty save file");
                Migrate(loaded);
                return loaded;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Save file could not be read, starting a new one ({e.Message}). Old file kept as {path}.bad");
                try { File.Copy(path, path + ".bad", true); } catch (Exception) { /* nothing more to do */ }
                return new SaveData();
            }
        }

        /// <summary>Brings an older save up to CurrentVersion. Add a step here whenever CurrentVersion goes up.</summary>
        static void Migrate(SaveData d)
        {
            // Version 1 is the first one: nothing to convert yet.
            d.version = SaveData.CurrentVersion;
        }

        public static void Write()
        {
            if (data == null) return; // never loaded, so nothing changed
            string path = FilePath;
            string tmp = path + ".tmp";
            try
            {
                File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
                if (!File.Exists(path))
                {
                    File.Move(tmp, path);
                    return;
                }
                try
                {
                    File.Replace(tmp, path, null);
                }
                catch (Exception)
                {
                    // File.Replace may be unsupported on some platforms: swap by hand. The full new file is
                    // already in tmp, so only a crash in this tiny gap could lose the old one.
                    File.Delete(path);
                    File.Move(tmp, path);
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"Could not save to {path}: {e.Message}");
            }
        }

        /// <summary>Forgets everything (the file and the copy in memory).</summary>
        public static void Reset()
        {
            data = new SaveData();
            if (File.Exists(FilePath)) File.Delete(FilePath);
        }
    }
}

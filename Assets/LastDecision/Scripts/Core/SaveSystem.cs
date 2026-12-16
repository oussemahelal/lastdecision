using System.IO;
using UnityEngine;

namespace LastDecision.Core
{
    public static class SaveSystem
    {
        private static string Path => System.IO.Path.Combine(Application.persistentDataPath, "lastdecision_save.json");

        public static void Save(SaveData data)
        {
            data.player.Clamp();
            File.WriteAllText(Path, JsonUtility.ToJson(data, true));
        }

        public static SaveData Load()
        {
            if (!File.Exists(Path)) return new SaveData();
            try
            {
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(Path));
                return data ?? new SaveData();
            }
            catch
            {
                return new SaveData();
            }
        }

        public static void Delete()
        {
            if (File.Exists(Path)) File.Delete(Path);
        }
    }
}

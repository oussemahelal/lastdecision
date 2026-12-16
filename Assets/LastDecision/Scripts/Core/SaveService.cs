using System;
using System.IO;
using UnityEngine;

namespace LastDecision.Core
{
    /// <summary>
    /// Reads and writes the story save as versioned JSON.
    /// Writes are atomic (temp file, then swap) so an interrupted save never corrupts the previous one.
    /// </summary>
    public sealed class SaveService
    {
        public const int CurrentVersion = 1;
        public const string FileName = "lastdecision_save.json";

        private readonly string savePath;
        private readonly string tempPath;
        private readonly string backupPath;

        public SaveService(string directory)
        {
            if (string.IsNullOrEmpty(directory))
                throw new ArgumentException("Save directory is required.", nameof(directory));

            savePath = Path.Combine(directory, FileName);
            tempPath = savePath + ".tmp";
            backupPath = savePath + ".bak";
        }

        public string SavePath => savePath;

        public bool TryLoad(out SaveData data)
        {
            data = null;

            try
            {
                RecoverInterruptedWrite();

                if (!File.Exists(savePath))
                    return false;

                string json = File.ReadAllText(savePath);
                SaveData parsed = JsonUtility.FromJson<SaveData>(json);

                if (!TryMigrate(parsed, out string problem))
                {
                    Debug.LogError($"SaveService: save file is invalid ({problem}). It was moved to {backupPath}.");
                    MoveToBackup();
                    return false;
                }

                data = parsed;
                return true;
            }
            catch (ArgumentException exception)
            {
                Debug.LogError($"SaveService: save file is not valid JSON ({exception.Message}). It was moved to {backupPath}.");
                MoveToBackup();
                return false;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                Debug.LogError($"SaveService: could not read {savePath}: {exception.Message}");
                return false;
            }
        }

        public bool Save(SaveData data)
        {
            if (data?.player == null)
            {
                Debug.LogError("SaveService: refusing to save data without player state.");
                return false;
            }

            data.version = CurrentVersion;

            try
            {
                File.WriteAllText(tempPath, JsonUtility.ToJson(data, true));

                if (File.Exists(savePath))
                    File.Delete(savePath);

                File.Move(tempPath, savePath);
                return true;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                Debug.LogError($"SaveService: could not write {savePath}: {exception.Message}");
                return false;
            }
        }

        public void Delete()
        {
            try
            {
                if (File.Exists(savePath))
                    File.Delete(savePath);

                if (File.Exists(tempPath))
                    File.Delete(tempPath);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                Debug.LogError($"SaveService: could not delete save files: {exception.Message}");
            }
        }

        private static bool TryMigrate(SaveData data, out string problem)
        {
            if (data?.player == null)
            {
                problem = "missing player state";
                return false;
            }

            if (data.version > CurrentVersion)
            {
                problem = $"version {data.version} is newer than supported version {CurrentVersion}";
                return false;
            }

            // Version 0 (prototype) has the same layout as version 1.
            if (data.version < 1)
                data.version = 1;

            problem = null;
            return true;
        }

        /// <summary>
        /// A crash between deleting the old save and moving the temp file leaves only the temp file: restore it.
        /// A crash while writing the temp file leaves both: the old save is intact, so the partial temp file is dropped.
        /// </summary>
        private void RecoverInterruptedWrite()
        {
            if (!File.Exists(tempPath))
                return;

            if (File.Exists(savePath))
                File.Delete(tempPath);
            else
                File.Move(tempPath, savePath);
        }

        private void MoveToBackup()
        {
            try
            {
                if (File.Exists(backupPath))
                    File.Delete(backupPath);

                if (File.Exists(savePath))
                    File.Move(savePath, backupPath);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                Debug.LogError($"SaveService: could not back up the invalid save file: {exception.Message}");
            }
        }
    }
}

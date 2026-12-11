using System;
using System.IO;
using UnityEngine;

namespace GodOfPickaxe
{
    [Serializable]
    public class GameSaveData
    {
        public int gold;
        public int currentHp;
        public int equippedShopIndex = -1;
        public bool[] ownedWeapons;
        public int[] potionCounts;
        public int soldierQuestState;
        public int soldierQuestKillCount;
        public int highestClearedStage = -1;
        public string savedAt = string.Empty;
    }

    public static class GameSaveSystem
    {
        private const string SaveFileName = "savegame.json";

        public static string SaveFilePath => Path.Combine(Application.persistentDataPath, SaveFileName);

        public static bool HasSaveFile()
        {
            return File.Exists(SaveFilePath);
        }

        public static bool Save(GameSaveData data)
        {
            if (data == null)
            {
                return false;
            }

            try
            {
                data.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                string dir = Path.GetDirectoryName(SaveFilePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(SaveFilePath, json);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GameSaveSystem] Save failed: " + ex.Message);
                return false;
            }
        }

        public static bool TryLoad(out GameSaveData data)
        {
            data = null;
            if (!File.Exists(SaveFilePath))
            {
                return false;
            }

            try
            {
                string json = File.ReadAllText(SaveFilePath);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return false;
                }

                data = JsonUtility.FromJson<GameSaveData>(json);
                return data != null;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GameSaveSystem] Load failed: " + ex.Message);
                data = null;
                return false;
            }
        }

        public static void DeleteSave()
        {
            try
            {
                if (File.Exists(SaveFilePath))
                {
                    File.Delete(SaveFilePath);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GameSaveSystem] Delete failed: " + ex.Message);
            }
        }
    }
}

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
        private const string WebSavePrefKey = "GodOfPickaxe.WebSaveJson";

        public static string SaveFilePath => Path.Combine(Application.persistentDataPath, SaveFileName);

        public static bool HasSaveFile()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return PlayerPrefs.HasKey(WebSavePrefKey) && !string.IsNullOrWhiteSpace(PlayerPrefs.GetString(WebSavePrefKey, string.Empty));
#else
            return File.Exists(SaveFilePath);
#endif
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
                string json = JsonUtility.ToJson(data, true);
#if UNITY_WEBGL && !UNITY_EDITOR
                PlayerPrefs.SetString(WebSavePrefKey, json);
                PlayerPrefs.Save();
                return true;
#else
                string dir = Path.GetDirectoryName(SaveFilePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                File.WriteAllText(SaveFilePath, json);
                return true;
#endif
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
#if UNITY_WEBGL && !UNITY_EDITOR
            if (!PlayerPrefs.HasKey(WebSavePrefKey))
            {
                return false;
            }
#else
            if (!File.Exists(SaveFilePath))
            {
                return false;
            }
#endif

            try
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                string json = PlayerPrefs.GetString(WebSavePrefKey, string.Empty);
#else
                string json = File.ReadAllText(SaveFilePath);
#endif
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
#if UNITY_WEBGL && !UNITY_EDITOR
                if (PlayerPrefs.HasKey(WebSavePrefKey))
                {
                    PlayerPrefs.DeleteKey(WebSavePrefKey);
                    PlayerPrefs.Save();
                }
#else
                if (File.Exists(SaveFilePath))
                {
                    File.Delete(SaveFilePath);
                }
#endif
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GameSaveSystem] Delete failed: " + ex.Message);
            }
        }
    }
}

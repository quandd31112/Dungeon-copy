using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

public static class SaveManager
{
    private const string LegacySavePrefix = "SaveSlot_";
    private const string SaveDirectoryName = "Saves";
    private const string SaveFilePrefix = "slot_";
    private const string SaveFileExtension = ".json";
    private const string TempSaveExtension = ".tmp";
    private const string BackupSaveExtension = ".bak";
    private const int CurrentSaveVersion = 12;

    [System.Serializable]
    public class SavedItemData
    {
        public string configName; 
        public int quantity;
        public int level;
        public bool isEquipped;
        public EquipmentSlot equipSlot;
    }

    // --- MỚI: Cấu trúc để lưu lại Cây Kỹ Năng ---
    [System.Serializable]
    public class SavedSkillNode
    {
        public int x;
        public int y;
        public bool isUnlocked;
        public bool hasConfig;
        public StatUpgradeType statType;
        public float amount;
    }

    [System.Serializable]
    public class SavedEnemyKillCount
    {
        public string enemyName;
        public int killCount;
    }

    [System.Serializable]
    public class SavedShopStock
    {
        public int shopIndex;
        public List<string> remainingItemConfigNames = new List<string>();
    }

    [System.Serializable]
    public class SaveData
    {
        public int saveVersion = CurrentSaveVersion;
        public int slotIndex = -1;
        public string saveCreatedAtUtc = "";
        public string saveUpdatedAtUtc = "";
        public int lastAreaIndex = 0;
        public string lastAreaName = "";
        public bool tutorialCompleted = false;
        public string className;
        public string playerName = "";
        public int level = 1;
        public int exp = 0;
        public int gold = 0;
        public float currentHp = 100f; 
        public bool hasSavedBaseStats = false;
        public float baseMaxHP = 100f;
        public float baseAttack = 10f;
        public float baseArmor = 5f;
        public float baseArmorPenetration = 0f;
        public float baseSpeed = 5f;
        public float baseCritChance = 0.05f;
        public float baseCritDamage = 1.5f;
        public float baseDoubleAttackRate = 0.05f;
        public float baseDodgeRate = 0.05f;
        public float baseAccuracy = 0.95f;
        public float baseEffectResistance = 0f;
        public List<string> killedUniqueEnemies = new List<string>(); 
        public List<SavedEnemyKillCount> enemyKillCounts = new List<SavedEnemyKillCount>();
        public List<string> clearedBossIds = new List<string>();
        public List<SavedShopStock> shopStocks = new List<SavedShopStock>();
        public List<SavedItemData> inventory = new List<SavedItemData>();
        public string quickUseItemConfigName = "";
        public SavedSoulData equippedSoul = new SavedSoulData();
        public List<SavedUnlockedSoulData> unlockedSoulIds = new List<SavedUnlockedSoulData>();
        public SavedSkillLoadoutData activeSkillLoadout = new SavedSkillLoadoutData();
        public List<string> unlockedClassPassives = new List<string>();

        public int achievementPerfectStrikes = 0;
        public int achievementSkillTreePointsEarned = 0;
        public int achievementPlayerDeaths = 0;
        public int achievementShopPurchases = 0;
        public int achievementRareItemsReceived = 0;
        public int achievementEpicItemsReceived = 0;
        public int achievementAncientItemsReceived = 0;
        public int achievementMythicItemsReceived = 0;
        public List<string> viewedStoryPanelIds = new List<string>();
        
        // --- MỚI: Lưu Cây Kỹ Năng và Điểm SP còn dư ---
        public List<SavedSkillNode> skillTree = new List<SavedSkillNode>();
        public int skillPoints = 0;
    }

    public static string GetSaveDirectoryPath()
    {
        return Path.Combine(Application.persistentDataPath, SaveDirectoryName);
    }

    public static string GetSlotFilePath(int slot)
    {
        return Path.Combine(GetSaveDirectoryPath(), $"{SaveFilePrefix}{slot}{SaveFileExtension}");
    }

    public static void Save(int slot, SaveData data)
    {
        if (slot < 0)
        {
            Debug.LogWarning($"[SaveManager] Ignored save request for invalid slot {slot}.");
            return;
        }

        data ??= new SaveData();
        NormalizeLoadedData(data, slot);
        PrepareForSave(slot, data);

        string savePath = GetSlotFilePath(slot);
        string tempPath = savePath + TempSaveExtension;
        string backupPath = savePath + BackupSaveExtension;

        try
        {
            EnsureSaveDirectoryExists();

            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(tempPath, json, new UTF8Encoding(false));

            if (File.Exists(savePath))
            {
                File.Copy(savePath, backupPath, true);
                File.Delete(savePath);
            }

            File.Move(tempPath, savePath);
            Debug.Log($"[SaveManager] Saved slot {slot} to '{savePath}' (v{data.saveVersion}, class={data.className}, lv={data.level}).");
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager] Failed to save slot {slot} to '{savePath}': {e}");
            TryDeleteFile(tempPath);
        }
    }

    public static SaveData Load(int slot)
    {
        if (slot < 0)
        {
            Debug.LogWarning($"[SaveManager] Invalid load slot {slot}. Returning empty save.");
            return CreateEmptyData(slot);
        }

        string savePath = GetSlotFilePath(slot);
        if (TryLoadFromFile(slot, savePath, out SaveData fileData))
        {
            return fileData;
        }

        string backupPath = savePath + BackupSaveExtension;
        if (TryLoadFromFile(slot, backupPath, out SaveData backupData))
        {
            Debug.LogWarning($"[SaveManager] Main save for slot {slot} failed. Loaded backup '{backupPath}' instead.");
            return backupData;
        }

        if (TryLoadLegacyPlayerPrefs(slot, out SaveData legacyData))
        {
            Debug.LogWarning($"[SaveManager] Migrating legacy PlayerPrefs save for slot {slot} to file '{savePath}'.");
            Save(slot, legacyData);
            return legacyData;
        }

        Debug.Log($"[SaveManager] Slot {slot} is empty.");
        return CreateEmptyData(slot);
    }

    public static bool Exists(int slot)
    {
        bool exists =
            File.Exists(GetSlotFilePath(slot)) ||
            File.Exists(GetSlotFilePath(slot) + BackupSaveExtension) ||
            LegacyExists(slot);
        Debug.Log($"[SaveManager] Exists check for slot {slot}: {exists}");
        return exists;
    }

    public static void Delete(int slot)
    {
        Debug.Log($"[SaveManager] Deleting slot {slot}");
        TryDeleteFile(GetSlotFilePath(slot));
        TryDeleteFile(GetSlotFilePath(slot) + BackupSaveExtension);
        TryDeleteFile(GetSlotFilePath(slot) + TempSaveExtension);
        DeleteLegacyPlayerPrefs(slot);
    }

    private static SaveData CreateEmptyData(int slot)
    {
        return new SaveData
        {
            saveVersion = CurrentSaveVersion,
            slotIndex = slot
        };
    }

    private static void PrepareForSave(int slot, SaveData data)
    {
        string nowUtc = DateTime.UtcNow.ToString("o");
        if (string.IsNullOrWhiteSpace(data.saveCreatedAtUtc))
        {
            data.saveCreatedAtUtc = nowUtc;
        }

        data.saveUpdatedAtUtc = nowUtc;
        data.slotIndex = slot;
        data.saveVersion = CurrentSaveVersion;
    }

    private static void EnsureSaveDirectoryExists()
    {
        Directory.CreateDirectory(GetSaveDirectoryPath());
    }

    private static bool TryLoadFromFile(int slot, string path, out SaveData data)
    {
        data = null;
        if (!File.Exists(path)) return false;

        try
        {
            string json = File.ReadAllText(path, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(json))
            {
                Debug.LogWarning($"[SaveManager] Save file '{path}' is empty.");
                return false;
            }

            data = JsonUtility.FromJson<SaveData>(json);
            if (data == null)
            {
                Debug.LogWarning($"[SaveManager] Could not deserialize save file '{path}'.");
                return false;
            }

            NormalizeLoadedData(data, slot);
            Debug.Log($"[SaveManager] Loaded slot {slot} from '{path}' (v{data.saveVersion}, class={data.className}, lv={data.level}).");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[SaveManager] Failed reading save file '{path}': {e.Message}");
            return false;
        }
    }

    private static bool TryLoadLegacyPlayerPrefs(int slot, out SaveData data)
    {
        data = null;
        if (!LegacyExists(slot)) return false;

        string json = PlayerPrefs.GetString(LegacySavePrefix + slot, string.Empty);
        if (string.IsNullOrWhiteSpace(json)) return false;

        try
        {
            data = JsonUtility.FromJson<SaveData>(json);
            if (data == null) return false;

            NormalizeLoadedData(data, slot);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[SaveManager] Failed migrating legacy PlayerPrefs save in slot {slot}: {e.Message}");
            data = null;
            return false;
        }
    }

    private static void NormalizeLoadedData(SaveData data, int slot)
    {
        if (data == null) return;

        if (data.saveVersion <= 0) data.saveVersion = 1;
        if (data.slotIndex < 0) data.slotIndex = slot;
        data.killedUniqueEnemies ??= new List<string>();
        data.enemyKillCounts ??= new List<SavedEnemyKillCount>();
        data.clearedBossIds ??= new List<string>();
        data.shopStocks ??= new List<SavedShopStock>();
        data.inventory ??= new List<SavedItemData>();
        data.equippedSoul ??= new SavedSoulData();
        data.unlockedSoulIds ??= new List<SavedUnlockedSoulData>();
        data.activeSkillLoadout ??= new SavedSkillLoadoutData();
        data.activeSkillLoadout.unlockedSkillIds ??= new List<string>();
        data.activeSkillLoadout.equippedSkillIds ??= new List<string>();
        if (!data.activeSkillLoadout.firstGachaRollUsed && data.activeSkillLoadout.unlockedSkillIds.Count > 0)
        {
            data.activeSkillLoadout.firstGachaRollUsed = true;
        }
        if (!data.activeSkillLoadout.secondGachaRollUsed && data.activeSkillLoadout.unlockedSkillIds.Count > 1)
        {
            data.activeSkillLoadout.secondGachaRollUsed = true;
        }
        data.unlockedClassPassives ??= new List<string>();
        data.viewedStoryPanelIds ??= new List<string>();
        data.skillTree ??= new List<SavedSkillNode>();
        data.quickUseItemConfigName ??= string.Empty;
        data.lastAreaName ??= string.Empty;
        data.className ??= string.Empty;
        data.playerName ??= string.Empty;
        if (string.IsNullOrWhiteSpace(data.saveCreatedAtUtc)) data.saveCreatedAtUtc = data.saveUpdatedAtUtc;
    }

    private static bool LegacyExists(int slot)
    {
        return PlayerPrefs.HasKey(LegacySavePrefix + slot + "_Exists");
    }

    private static void DeleteLegacyPlayerPrefs(int slot)
    {
        PlayerPrefs.DeleteKey(LegacySavePrefix + slot);
        PlayerPrefs.DeleteKey(LegacySavePrefix + slot + "_Exists");
        PlayerPrefs.Save();
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[SaveManager] Failed deleting '{path}': {e.Message}");
        }
    }
}

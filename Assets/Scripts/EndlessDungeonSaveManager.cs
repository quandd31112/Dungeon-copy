using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

public static class EndlessDungeonSaveManager
{
    private const int CurrentSaveVersion = 1;
    private const string SaveDirectoryName = "Saves";
    private const string SaveFilePrefix = "endless_slot_";
    private const string SaveFileExtension = ".json";
    private const string TempSaveExtension = ".tmp";
    private const string BackupSaveExtension = ".bak";

    [Serializable]
    public class BuffStackData
    {
        public string buffId;
        public int stack;
    }

    [Serializable]
    public class SavedEquipmentData
    {
        public EquipmentSlot slot;
        public string itemName;
    }

    [Serializable]
    public class SaveData
    {
        public int saveVersion = CurrentSaveVersion;
        public int slotIndex = -1;
        public string saveCreatedAtUtc = "";
        public string saveUpdatedAtUtc = "";
        public bool hasRun = false;
        public bool activeRun = false;
        public string className = "";
        public string playerName = "";
        public int currentFloor = 1;
        public int highestFloor = 0;
        public int gold = 0;
        public float currentHp = 0f;
        public int routeColumn = -1;
        public int routeRow = 1;
        public int routeSeed = 0;
        public List<BuffStackData> buffs = new List<BuffStackData>();
        public string gachaSkillId = "";
        public string soulEnemyName = "";
        public List<SavedEquipmentData> equipment = new List<SavedEquipmentData>();
    }

    public static string GetSaveDirectoryPath()
    {
        return Path.Combine(Application.persistentDataPath, SaveDirectoryName);
    }

    public static string GetSlotFilePath(int slot)
    {
        return Path.Combine(GetSaveDirectoryPath(), $"{SaveFilePrefix}{slot}{SaveFileExtension}");
    }

    public static bool Exists(int slot)
    {
        return File.Exists(GetSlotFilePath(slot)) || File.Exists(GetSlotFilePath(slot) + BackupSaveExtension);
    }

    public static SaveData Load(int slot)
    {
        if (slot < 0) return CreateEmptyData(slot);

        if (TryLoad(slot, GetSlotFilePath(slot), out SaveData data)) return data;
        if (TryLoad(slot, GetSlotFilePath(slot) + BackupSaveExtension, out SaveData backup)) return backup;
        return CreateEmptyData(slot);
    }

    public static void Save(int slot, SaveData data)
    {
        if (slot < 0) return;

        data ??= CreateEmptyData(slot);
        PrepareForSave(slot, data);

        string savePath = GetSlotFilePath(slot);
        string tempPath = savePath + TempSaveExtension;
        string backupPath = savePath + BackupSaveExtension;

        try
        {
            Directory.CreateDirectory(GetSaveDirectoryPath());
            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(tempPath, json, new UTF8Encoding(false));

            if (File.Exists(savePath))
            {
                File.Copy(savePath, backupPath, true);
                File.Delete(savePath);
            }

            File.Move(tempPath, savePath);
        }
        catch (Exception e)
        {
            Debug.LogError($"[EndlessSave] Failed to save slot {slot}: {e}");
            TryDeleteFile(tempPath);
        }
    }

    public static void Delete(int slot)
    {
        TryDeleteFile(GetSlotFilePath(slot));
        TryDeleteFile(GetSlotFilePath(slot) + BackupSaveExtension);
        TryDeleteFile(GetSlotFilePath(slot) + TempSaveExtension);
    }

    private static bool TryLoad(int slot, string path, out SaveData data)
    {
        data = null;
        if (!File.Exists(path)) return false;

        try
        {
            string json = File.ReadAllText(path, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(json)) return false;
            data = JsonUtility.FromJson<SaveData>(json);
            Normalize(slot, data);
            return data != null;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[EndlessSave] Failed to load '{path}': {e.Message}");
            data = null;
            return false;
        }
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
        Normalize(slot, data);
        string nowUtc = DateTime.UtcNow.ToString("o");
        if (string.IsNullOrWhiteSpace(data.saveCreatedAtUtc)) data.saveCreatedAtUtc = nowUtc;
        data.saveUpdatedAtUtc = nowUtc;
        data.saveVersion = CurrentSaveVersion;
        data.slotIndex = slot;
    }

    private static void Normalize(int slot, SaveData data)
    {
        if (data == null) return;

        data.slotIndex = slot;
        data.saveVersion = Mathf.Max(data.saveVersion, CurrentSaveVersion);
        data.currentFloor = Mathf.Max(1, data.currentFloor);
        data.highestFloor = Mathf.Max(0, data.highestFloor);
        data.gold = Mathf.Max(0, data.gold);
        data.routeRow = Mathf.Clamp(data.routeRow, 0, 2);
        data.buffs ??= new List<BuffStackData>();
        data.equipment ??= new List<SavedEquipmentData>();
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[EndlessSave] Failed to delete '{path}': {e.Message}");
        }
    }
}

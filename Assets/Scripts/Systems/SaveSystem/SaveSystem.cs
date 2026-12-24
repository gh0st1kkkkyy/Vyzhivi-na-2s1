
using System;
using System.IO;
using UnityEngine;

public static class SaveSystem
{
    public const int MaxSlots = 3;

    private static string SaveDirectory =>
        Path.Combine(Application.persistentDataPath, "Saves");

    private static string GetSlotPath(int slot)
    {
        if (slot < 1 || slot > MaxSlots)
            throw new ArgumentOutOfRangeException(nameof(slot));

        return Path.Combine(
            SaveDirectory,
            $"save_slot_{slot}.json"
        );
    }

    public static bool HasSave(int slot)
    {
        return File.Exists(GetSlotPath(slot));
    }

    public static void Save(int slot, SaveData data)
    {
        if (data == null)
            throw new ArgumentNullException(nameof(data));

        Directory.CreateDirectory(SaveDirectory);

        data.slotNumber = slot;
        data.saveDate = DateTime.Now.ToString("dd.MM.yyyy HH:mm");

        string json = JsonUtility.ToJson(data, true);

        string path = GetSlotPath(slot);
        string tempPath = path + ".tmp";

        try
        {
            File.WriteAllText(tempPath, json);

            if (File.Exists(path))
            {
                string backupPath = path + ".bak";

                if (File.Exists(backupPath))
                    File.Delete(backupPath);

                File.Replace(tempPath, path, backupPath);
            }
            else
            {
                File.Move(tempPath, path);
            }

            Debug.Log($"Сохранение {slot} успешно записано.");
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"Ошибка сохранения слота {slot}: {exception}"
            );

            if (File.Exists(tempPath))
                File.Delete(tempPath);

            throw;
        }
    }

    public static SaveData Load(int slot)
    {
        string path = GetSlotPath(slot);

        if (!File.Exists(path))
            return null;

        try
        {
            string json = File.ReadAllText(path);

            SaveData data = JsonUtility.FromJson<SaveData>(json);

            if (data == null)
                throw new Exception("Файл сохранения пуст.");

            if (data.saveVersion != 1)
                throw new Exception(
                    $"Несовместимая версия сохранения: {data.saveVersion}"
                );

            return data;
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"Ошибка загрузки слота {slot}: {exception}"
            );

            return null;
        }
    }

    public static void Delete(int slot)
    {
        string path = GetSlotPath(slot);

        if (File.Exists(path))
            File.Delete(path);

        string backupPath = path + ".bak";

        if (File.Exists(backupPath))
            File.Delete(backupPath);

        Debug.Log($"Сохранение {slot} удалено.");
    }

    public static SaveSlotInfo GetSlotInfo(int slot)
    {
        SaveData data = Load(slot);

        if (data == null)
        {
            return new SaveSlotInfo
            {
                slotNumber = slot,
                hasSave = false,
                saveName = "Пустой слот"
            };
        }

        return new SaveSlotInfo
        {
            slotNumber = slot,
            hasSave = true,
            saveName = data.saveName,
            saveDate = data.saveDate,
            gameHour = data.gameHour,
            gameMinute = data.gameMinute,
            balance = data.balance,
            dayShiftCount = data.dayShiftCount,
            nightShiftCount = data.nightShiftCount
        };
    }
}

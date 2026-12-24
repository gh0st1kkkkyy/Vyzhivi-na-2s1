
using System.Collections.Generic;
using UnityEngine;

public class StorageSlotManager : MonoBehaviour
{
    [Header("Storage Settings")]
    public int totalSlots = 180;

    private HashSet<int> occupiedSlots = new HashSet<int>();

    public int OccupiedCount => occupiedSlots.Count;
    public int FreeCount => totalSlots - occupiedSlots.Count;

    public bool TryGetFreeSlot(out int slotNumber)
    {
        for (int i = 1; i <= totalSlots; i++)
        {
            if (occupiedSlots.Contains(i))
                continue;

            occupiedSlots.Add(i);
            slotNumber = i;

            Debug.Log($"Выдана ячейка №{slotNumber}");
            return true;
        }

        slotNumber = -1;

        Debug.LogWarning("Свободных ячеек больше нет!");

        return false;
    }

    public void ReleaseSlot(int slotNumber)
    {
        if (occupiedSlots.Remove(slotNumber))
        {
            Debug.Log($"Ячейка №{slotNumber} освобождена.");
        }
    }

    public bool IsOccupied(int slotNumber)
    {
        return occupiedSlots.Contains(slotNumber);
    }

    // Получение списка занятых ячеек для сохранения
    public List<int> GetOccupiedSlots()
    {
        return new List<int>(occupiedSlots);
    }

    // Восстановление занятых ячеек из сохранения
    public void RestoreOccupiedSlots(List<int> savedSlots)
    {
        occupiedSlots.Clear();

        if (savedSlots == null)
            return;

        foreach (int slot in savedSlots)
        {
            if (slot < 1 || slot > totalSlots)
                continue;

            occupiedSlots.Add(slot);
        }

        Debug.Log(
            $"Занятые ячейки восстановлены: {occupiedSlots.Count}/{totalSlots}"
        );
    }

    // Полная очистка при начале новой игры
    public void ClearOccupiedSlots()
    {
        occupiedSlots.Clear();

        Debug.Log("Все ячейки освобождены.");
    }
}

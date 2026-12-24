using System.Collections.Generic;
using UnityEngine;

public class StorageManager : MonoBehaviour
{
    [SerializeField] private int maxCells = 190;

    private List<StorageCell> cells = new();

    private void Awake()
    {
        InitializeStorage();
    }

    private void InitializeStorage()
    {
        cells.Clear();

        for (int i = 1; i <= maxCells; i++)
        {
            cells.Add(new StorageCell(i));
        }

        Debug.Log($"Склад создан. Ячеек: {cells.Count}");
    }

    public StorageCell FindCellForOrder(string orderId)
    {
        foreach (StorageCell cell in cells)
        {
            if (cell.OrderId == orderId)
                return cell;
        }

        foreach (StorageCell cell in cells)
        {
            if (!cell.IsOccupied && cell.AssignOrder(orderId))
                return cell;
        }

        Debug.LogWarning("Нет свободных ячеек!");
        return null;
    }

    public bool RegisterProduct(string orderId, string productId)
    {
        StorageCell cell = FindCellForOrder(orderId);

        return cell != null && cell.AddProduct(productId, orderId);
    }

    public bool RegisterPlacement(string orderId, string productId)
    {
        StorageCell cell = FindCellForOrder(orderId);

        return cell != null && cell.MarkProductPlaced(productId);
    }

    public int GetFreeCellCount()
    {
        int count = 0;

        foreach (StorageCell cell in cells)
        {
            if (!cell.IsOccupied)
                count++;
        }

        return count;
    }
}
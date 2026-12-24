using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class StorageCell
{
    [SerializeField] private int cellNumber;
    [SerializeField] private string orderId;

    [SerializeField] private List<string> productIds = new();
    [SerializeField] private List<string> placedProductIds = new();

    public int CellNumber => cellNumber;
    public string OrderId => orderId;

    public bool IsOccupied => !string.IsNullOrEmpty(orderId);

    public StorageCell(int number)
    {
        cellNumber = number;
    }

    public bool AssignOrder(string newOrderId)
    {
        if (IsOccupied || string.IsNullOrEmpty(newOrderId))
            return false;

        orderId = newOrderId;
        return true;
    }

    public bool AddProduct(string productId, string newOrderId)
    {
        if (orderId != newOrderId || string.IsNullOrEmpty(productId))
            return false;

        if (productIds.Contains(productId))
            return false;

        productIds.Add(productId);
        return true;
    }

    public bool MarkProductPlaced(string productId)
    {
        if (!productIds.Contains(productId))
            return false;

        if (placedProductIds.Contains(productId))
            return false;

        placedProductIds.Add(productId);
        return true;
    }

    public void Release()
    {
        orderId = null;
        productIds.Clear();
        placedProductIds.Clear();
    }
}
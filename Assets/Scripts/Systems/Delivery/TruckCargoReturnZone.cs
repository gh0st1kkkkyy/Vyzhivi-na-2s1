
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class TruckCargoReturnZone : MonoBehaviour
{
    private BoxCollider cargoZone;

    private readonly List<TruckDeliveryItem> trackedItems = new();

    private DeliveryTruckManager manager;

    private void Awake()
    {
        cargoZone = GetComponent<BoxCollider>();
        cargoZone.isTrigger = true;
    }

    // Обычная инициализация новой поставки.
    public void Initialize(
        DeliveryTruckManager deliveryManager,
        TruckDeliveryItem[] items)
    {
        Setup(deliveryManager, items);
    }

    // Инициализация зоны при восстановлении сохранения.
    public void RestoreInitialize(
        DeliveryTruckManager deliveryManager,
        TruckDeliveryItem[] items)
    {
        Setup(deliveryManager, items);
    }

    private void Setup(
        DeliveryTruckManager deliveryManager,
        TruckDeliveryItem[] items)
    {
        manager = deliveryManager;

        trackedItems.Clear();

        if (items == null)
            return;

        foreach (TruckDeliveryItem item in items)
        {
            if (item != null && !trackedItems.Contains(item))
                trackedItems.Add(item);
        }
    }

    private void Update()
    {
        if (cargoZone == null)
            return;

        Bounds zoneBounds = cargoZone.bounds;

        foreach (TruckDeliveryItem item in trackedItems)
        {
            if (item == null || item.IsReturned)
                continue;

            if (!zoneBounds.Contains(item.transform.position))
                item.MarkLeftCargoZone();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        CheckReturnedItem(other);
    }

    private void OnTriggerStay(Collider other)
    {
        CheckReturnedItem(other);
    }

    private void CheckReturnedItem(Collider other)
    {
        if (manager == null || !manager.IsReturningBoxes)
            return;

        TruckDeliveryItem item =
            other.GetComponentInParent<TruckDeliveryItem>();

        if (item == null || !trackedItems.Contains(item))
            return;

        item.TryReturn();
    }
}

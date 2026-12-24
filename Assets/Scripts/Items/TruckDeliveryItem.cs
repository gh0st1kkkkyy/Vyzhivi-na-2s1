
using System;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

public partial class TruckDeliveryItem : MonoBehaviour
{
    [AutoStaticsCleanup]
    public static event Action OnAnyItemReturned;

    private DeliveryTruckManager manager;

    public bool IsUnpacked { get; private set; }
    public bool HasLeftCargoZone { get; private set; }
    public bool IsReturned { get; private set; }

    public void Initialize(DeliveryTruckManager deliveryManager)
    {
        manager = deliveryManager;

        IsUnpacked = false;
        HasLeftCargoZone = false;
        IsReturned = false;
    }

    public void RestoreState(
        DeliveryTruckManager deliveryManager,
        bool isUnpacked,
        bool hasLeftCargoZone,
        bool isReturned)
    {
        manager = deliveryManager;

        IsUnpacked = isUnpacked;
        HasLeftCargoZone = hasLeftCargoZone;
        IsReturned = isReturned;
    }

    public void OnContentsUnpacked()
    {
        if (IsUnpacked)
            return;

        IsUnpacked = true;

        if (manager != null)
            manager.RegisterUnloadedItem(this);
    }

    public void MarkLeftCargoZone()
    {
        if (IsReturned)
            return;

        HasLeftCargoZone = true;
    }

    public void TryReturn()
    {
        if (!IsUnpacked || !HasLeftCargoZone || IsReturned)
            return;

        if (manager != null)
            manager.RegisterReturnedItem(this);
    }

    public void MarkReturned()
    {
        if (IsReturned)
            return;

        IsReturned = true;

        OnAnyItemReturned?.Invoke();
    }
}

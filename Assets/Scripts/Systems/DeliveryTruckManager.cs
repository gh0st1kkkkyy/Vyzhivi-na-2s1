
using System.Collections.Generic;
using UnityEngine;

public class DeliveryTruckManager : MonoBehaviour
{
    [Header("References")]
    public GameClock gameClock;
    public EconomyManager economyManager;
    public ShiftPerformanceManager performanceManager;
    public GameObject truckPrefab;
    public Transform spawnPoint;

    [Header("Delivery Settings")]
    public int penaltyPerBox = 1000;
    public int deliveryDurationMinutes = 10;
    public int returnDurationMinutes = 5;

    [Header("Testing")]
    public bool testDeliveryOnStart = false;

    private GameObject currentTruck;

    private readonly HashSet<TruckDeliveryItem> unpackedItems = new();
    private readonly HashSet<TruckDeliveryItem> returnedItems = new();

    private TruckDeliveryItem[] currentItems;

    private int totalItems;
    private int remainingGameMinutes;

    private bool deliveryActive;
    private bool returningBoxes;

    private int lastDeliveryDay = -1;
    private int lastDeliveryHour = -1;

    public bool DeliveryActive => deliveryActive;
    public bool IsReturningBoxes => returningBoxes;
    public int RemainingGameMinutes => remainingGameMinutes;
    public int TotalItems => totalItems;
    public int UnpackedCount => unpackedItems.Count;
    public int ReturnedCount => returnedItems.Count;

    public float RemainingDeliveryTime =>
        deliveryActive && gameClock != null
            ? remainingGameMinutes * gameClock.realSecondsPerGameMinute
            : 0f;

    private void Start()
    {
        if (gameClock == null ||
            economyManager == null ||
            performanceManager == null ||
            truckPrefab == null ||
            spawnPoint == null)
        {
            Debug.LogError(
                "DeliveryTruckManager: не назначены все ссылки!"
            );

            enabled = false;
            return;
        }

        gameClock.OnMinuteChanged += OnGameMinuteChanged;

        if (testDeliveryOnStart)
        {
            SpawnTruck();
            return;
        }

        CheckDeliveryTime(
            gameClock.CurrentHour,
            gameClock.CurrentMinute
        );
    }

    private void OnDestroy()
    {
        if (gameClock != null)
            gameClock.OnMinuteChanged -= OnGameMinuteChanged;
    }

    private void OnGameMinuteChanged(int hour, int minute)
    {
        if (deliveryActive)
        {
            remainingGameMinutes--;

            if (remainingGameMinutes <= 0)
                FinishDelivery();

            return;
        }

        CheckDeliveryTime(hour, minute);
    }

    private void CheckDeliveryTime(int hour, int minute)
    {
        if (minute != 0 || (hour != 9 && hour != 21))
            return;

        int currentDay = GetCurrentDay();

        if (lastDeliveryDay == currentDay &&
            lastDeliveryHour == hour)
            return;

        lastDeliveryDay = currentDay;
        lastDeliveryHour = hour;

        SpawnTruck();
    }

    private int GetCurrentDay()
    {
        return performanceManager != null
            ? performanceManager.CurrentDay
            : 0;
    }

    private void SpawnTruck()
    {
        if (deliveryActive)
            FinishDelivery();

        currentTruck = Instantiate(
            truckPrefab,
            spawnPoint.position,
            spawnPoint.rotation
        );

        unpackedItems.Clear();
        returnedItems.Clear();

        returningBoxes = false;

        currentItems =
            currentTruck.GetComponentsInChildren<TruckDeliveryItem>(true);

        totalItems = currentItems.Length;

        if (totalItems == 0)
        {
            Debug.LogError(
                "В машине не найдены тарники с TruckDeliveryItem!"
            );

            Destroy(currentTruck);
            currentTruck = null;
            currentItems = null;
            return;
        }

        foreach (TruckDeliveryItem item in currentItems)
            item.Initialize(this);

        TruckCargoReturnZone returnZone =
            currentTruck.GetComponentInChildren<TruckCargoReturnZone>(true);

        if (returnZone == null)
        {
            Debug.LogError(
                "В префабе машины отсутствует TruckCargoReturnZone!"
            );

            Destroy(currentTruck);
            currentTruck = null;
            currentItems = null;
            totalItems = 0;
            return;
        }

        returnZone.Initialize(this, currentItems);

        remainingGameMinutes = deliveryDurationMinutes;
        deliveryActive = true;

        Debug.Log(
            $"Поставка прибыла! Тарников: {totalItems}. " +
            $"На распаковку: {deliveryDurationMinutes} игровых минут."
        );
    }

    public void RegisterUnloadedItem(TruckDeliveryItem item)
    {
        if (!deliveryActive || returningBoxes || item == null)
            return;

        if (!unpackedItems.Add(item))
            return;

        Debug.Log(
            $"Распаковано: {unpackedItems.Count}/{totalItems}"
        );

        if (unpackedItems.Count >= totalItems)
            StartReturnPhase();
    }

    private void StartReturnPhase()
    {
        returningBoxes = true;
        remainingGameMinutes = returnDurationMinutes;

        Debug.Log(
            $"Все товары распакованы! " +
            $"Теперь верните {totalItems} пустых коробок за " +
            $"{returnDurationMinutes} игровых минут."
        );
    }

    public void RegisterReturnedItem(TruckDeliveryItem item)
    {
        if (!deliveryActive || !returningBoxes || item == null)
            return;

        if (!item.IsUnpacked || !item.HasLeftCargoZone)
            return;

        if (!returnedItems.Add(item))
            return;

        item.MarkReturned();

        Debug.Log(
            $"Возвращено коробок: {returnedItems.Count}/{totalItems}"
        );

        if (returnedItems.Count >= totalItems)
        {
            Debug.Log("Вся поставка успешно разгружена и возвращена!");
            RemoveTruck();
        }
    }

    private void FinishDelivery()
    {
        if (!deliveryActive)
            return;

        int remaining;

        if (!returningBoxes)
        {
            remaining = totalItems - unpackedItems.Count;

            if (remaining > 0)
            {
                int penalty = remaining * penaltyPerBox;

                economyManager.RemoveMoney(
                    penalty,
                    $"Штраф за нераспакованные тарники ({remaining} шт.)"
                );

                performanceManager.RegisterErrors(remaining);

                Debug.Log(
                    $"Не распаковано коробок: {remaining}. " +
                    $"Штраф: {penalty} ₽"
                );
            }
        }
        else
        {
            remaining = totalItems - returnedItems.Count;

            if (remaining > 0)
            {
                int penalty = remaining * penaltyPerBox;

                economyManager.RemoveMoney(
                    penalty,
                    $"Штраф за невозвращённые коробки ({remaining} шт.)"
                );

                performanceManager.RegisterErrors(remaining);

                Debug.Log(
                    $"Не возвращено пустых коробок: {remaining}. " +
                    $"Штраф: {penalty} ₽"
                );
            }
        }

        RemoveTruck();
    }

    private void RemoveTruck()
    {
        ProductScanningManager manager =
            FindAnyObjectByType<ProductScanningManager>();

        if (manager != null)
            manager.StartScanningTimer();

        deliveryActive = false;
        returningBoxes = false;
        remainingGameMinutes = 0;

        if (currentTruck != null)
            Destroy(currentTruck);

        currentTruck = null;
        currentItems = null;

        unpackedItems.Clear();
        returnedItems.Clear();

        totalItems = 0;
    }

    public SavedDelivery CaptureState()
    {
        SavedDelivery saved = new SavedDelivery();

        saved.deliveryActive = deliveryActive;
        saved.returningBoxes = returningBoxes;
        saved.totalItems = totalItems;
        saved.remainingGameMinutes = remainingGameMinutes;
        saved.lastDeliveryDay = lastDeliveryDay;
        saved.lastDeliveryHour = lastDeliveryHour;

        saved.items = new List<SavedTruckItem>();

        if (currentItems != null)
        {
            foreach (TruckDeliveryItem item in currentItems)
            {
                if (item == null)
                    continue;

                ContainerContents contents =
                    item.GetComponent<ContainerContents>();

                saved.items.Add(new SavedTruckItem
                {
                    isUnpacked = item.IsUnpacked,
                    hasLeftCargoZone = item.HasLeftCargoZone,
                    isReturned = item.IsReturned,
                    contentsEmpty = contents != null && contents.IsEmpty
                });
            }
        }

        return saved;
    }

    public bool RestoreState(SavedDelivery saved)
    {
        if (saved == null)
        {
            Debug.LogError(
                "DeliveryTruckManager: данные поставки отсутствуют!"
            );

            return false;
        }

        if (currentTruck != null)
            Destroy(currentTruck);

        currentTruck = null;
        currentItems = null;

        unpackedItems.Clear();
        returnedItems.Clear();

        deliveryActive = false;
        returningBoxes = false;
        remainingGameMinutes = 0;
        totalItems = 0;

        lastDeliveryDay = saved.lastDeliveryDay;
        lastDeliveryHour = saved.lastDeliveryHour;

        if (!saved.deliveryActive)
        {
            Debug.Log("Активной поставки в сохранении нет.");
            return true;
        }

        if (saved.items == null ||
            saved.items.Count == 0 ||
            saved.totalItems <= 0)
        {
            Debug.LogError(
                "DeliveryTruckManager: некорректные данные тарников!"
            );

            return false;
        }

        currentTruck = Instantiate(
            truckPrefab,
            spawnPoint.position,
            spawnPoint.rotation
        );

        currentItems =
            currentTruck.GetComponentsInChildren<TruckDeliveryItem>(true);

        if (currentItems.Length != saved.items.Count ||
            currentItems.Length != saved.totalItems)
        {
            Debug.LogError(
                "Количество тарников в prefab не совпадает " +
                "с сохранением. Восстановление отменено."
            );

            Destroy(currentTruck);
            currentTruck = null;
            currentItems = null;

            return false;
        }

        totalItems = currentItems.Length;

        for (int i = 0; i < currentItems.Length; i++)
        {
            TruckDeliveryItem item = currentItems[i];
            SavedTruckItem savedItem = saved.items[i];

            if (item == null || savedItem == null)
                continue;

            item.RestoreState(
                this,
                savedItem.isUnpacked,
                savedItem.hasLeftCargoZone,
                savedItem.isReturned
            );

            ContainerContents contents =
                item.GetComponent<ContainerContents>();

            if (contents != null)
            {
                contents.RestoreEmptyState(
                    savedItem.contentsEmpty || savedItem.isUnpacked
                );
            }

            if (item.IsUnpacked)
                unpackedItems.Add(item);

            if (item.IsReturned)
                returnedItems.Add(item);
        }

        TruckCargoReturnZone returnZone =
            currentTruck.GetComponentInChildren<TruckCargoReturnZone>(true);

        if (returnZone == null)
        {
            Debug.LogError(
                "В восстановленной машине отсутствует TruckCargoReturnZone!"
            );

            Destroy(currentTruck);
            currentTruck = null;
            currentItems = null;

            unpackedItems.Clear();
            returnedItems.Clear();
            totalItems = 0;

            return false;
        }

        returnZone.RestoreInitialize(this, currentItems);

        returningBoxes = saved.returningBoxes;
        remainingGameMinutes =
            Mathf.Max(0, saved.remainingGameMinutes);

        deliveryActive = true;

        Debug.Log(
            $"Поставка восстановлена. " +
            $"Распаковано: {unpackedItems.Count}/{totalItems}. " +
            $"Возвращено: {returnedItems.Count}/{totalItems}. " +
            $"Фаза возврата: {returningBoxes}. " +
            $"Осталось минут: {remainingGameMinutes}."
        );

        return true;
    }
}

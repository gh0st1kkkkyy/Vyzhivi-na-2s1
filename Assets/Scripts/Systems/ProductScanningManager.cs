
using System;
using System.Collections.Generic;
using UnityEngine;

public class ProductScanningManager : MonoBehaviour
{
    [Header("References")]
    public GameClock gameClock;
    public EconomyManager economyManager;
    public ShiftPerformanceManager performanceManager;

    [Header("Scanning Settings")]
    public int penaltyPerProduct = 100;

    private readonly HashSet<ProductLabel> products = new();
    private readonly HashSet<int> availableScannedSlots = new();

    private int remainingGameMinutes;
    private bool timerActive;

    private int startHour;
    private int startMinute;

    private GUIStyle crosshairStyle;
    private bool hasScannedAnyProduct;

    public bool TimerActive => timerActive;
    public int RemainingGameMinutes => remainingGameMinutes;
    public bool HasScannedAnyProduct => hasScannedAnyProduct;

    public event Action OnFirstProductScanned;

    private void Start()
    {
        if (gameClock == null ||
            economyManager == null ||
            performanceManager == null)
        {
            Debug.LogError(
                "ProductScanningManager: не назначены ссылки!"
            );

            enabled = false;
            return;
        }

        gameClock.OnMinuteChanged += OnGameMinuteChanged;
    }

    private void OnDestroy()
    {
        if (gameClock != null)
            gameClock.OnMinuteChanged -= OnGameMinuteChanged;
    }

    public void ResetFirstScanForNewShift()
    {
        hasScannedAnyProduct = false;

        Debug.Log(
            "Новая смена: ожидание первого отсканированного товара."
        );
    }

    public void RegisterProduct(ProductLabel product)
    {
        if (product != null)
            products.Add(product);
    }

    // Регистрация товара после восстановления сохранения.
    // Не вызывает событие первого сканирования.
    public void RegisterRestoredProduct(ProductLabel product)
    {
        if (product == null)
            return;

        products.Add(product);
    }

    public void RegisterScanned(ProductLabel product)
    {
        if (product == null || !product.IsLabeled)
            return;

        products.Add(product);
        availableScannedSlots.Add(product.SlotNumber);

        if (!hasScannedAnyProduct)
        {
            hasScannedAnyProduct = true;

            Debug.Log(
                "Первый товар отсканирован! Запущен таймер клиентов."
            );

            OnFirstProductScanned?.Invoke();
        }

        if (timerActive && AreAllProductsScanned())
        {
            timerActive = false;
            remainingGameMinutes = 0;

            Debug.Log("Все товары успешно отсканированы!");

            products.Clear();
        }
    }

    public bool TryGetRandomAvailableSlot(out int slotNumber)
    {
        slotNumber = 0;

        if (availableScannedSlots.Count == 0)
            return false;

        List<int> slots = new List<int>(availableScannedSlots);

        slotNumber = slots[
            UnityEngine.Random.Range(0, slots.Count)
        ];

        return true;
    }

    public bool ConsumeAvailableSlot(int slotNumber)
    {
        if (!availableScannedSlots.Contains(slotNumber))
            return false;

        availableScannedSlots.Remove(slotNumber);

        Debug.Log(
            $"Товар №{slotNumber} выдан клиенту и удалён из доступных."
        );

        return true;
    }

    private bool AreAllProductsScanned()
    {
        foreach (ProductLabel product in products)
        {
            if (product != null && !product.IsLabeled)
                return false;
        }

        return true;
    }

    public void StartScanningTimer()
    {
        if (timerActive || products.Count == 0)
            return;

        int unscanned = 0;

        foreach (ProductLabel product in products)
        {
            if (product != null && !product.IsLabeled)
                unscanned++;
        }

        if (unscanned == 0)
        {
            Debug.Log("Все товары уже отсканированы!");
            products.Clear();
            return;
        }

        remainingGameMinutes = unscanned;

        startHour = gameClock.CurrentHour;
        startMinute = gameClock.CurrentMinute;

        timerActive = true;

        Debug.Log(
            $"Началось сканирование! Необходимо отсканировать " +
            $"{unscanned} товаров за {remainingGameMinutes} игровых минут."
        );
    }

    private void OnGameMinuteChanged(int hour, int minute)
    {
        if (!timerActive)
            return;

        if (hour == startHour && minute == startMinute)
            return;

        startHour = hour;
        startMinute = minute;

        remainingGameMinutes--;

        if (remainingGameMinutes <= 0)
            FinishScanning();
    }

    private void FinishScanning()
    {
        timerActive = false;
        remainingGameMinutes = 0;

        int unscanned = 0;

        foreach (ProductLabel product in products)
        {
            if (product != null && !product.IsLabeled)
                unscanned++;
        }

        if (unscanned > 0)
        {
            int penalty = unscanned * penaltyPerProduct;

            economyManager.RemoveMoney(
                penalty,
                $"Не отсканировано {unscanned} товаров"
            );

            performanceManager.RegisterErrors(unscanned);

            Debug.Log(
                $"Не отсканировано {unscanned} товаров. " +
                $"Штраф: {penalty} ₽."
            );
        }
        else
        {
            Debug.Log("Все товары успешно отсканированы!");
        }

        products.Clear();
    }

    // Сбор состояния системы для сохранения
    public SavedScanning CaptureState()
    {
        SavedScanning saved = new SavedScanning();

        saved.timerActive = timerActive;
        saved.remainingGameMinutes = remainingGameMinutes;

        saved.startHour = startHour;
        saved.startMinute = startMinute;

        saved.hasScannedAnyProduct = hasScannedAnyProduct;

        saved.availableScannedSlots =
            new List<int>(availableScannedSlots);

        return saved;
    }

    // Восстановление состояния после восстановления товаров
    public void RestoreState(
        SavedScanning saved,
        List<ProductLabel> restoredProducts)
    {
        if (saved == null)
        {
            Debug.LogWarning(
                "ProductScanningManager: данные сохранения отсутствуют."
            );

            return;
        }

        products.Clear();
        availableScannedSlots.Clear();

        if (restoredProducts != null)
        {
            foreach (ProductLabel product in restoredProducts)
            {
                if (product != null)
                    products.Add(product);
            }
        }

        if (saved.availableScannedSlots != null)
        {
            foreach (int slot in saved.availableScannedSlots)
            {
                if (slot > 0)
                    availableScannedSlots.Add(slot);
            }
        }

        timerActive = saved.timerActive;

        remainingGameMinutes =
            Mathf.Max(0, saved.remainingGameMinutes);

        startHour = Mathf.Clamp(saved.startHour, 0, 23);
        startMinute = Mathf.Clamp(saved.startMinute, 0, 59);

        hasScannedAnyProduct = saved.hasScannedAnyProduct;

        Debug.Log(
            $"Состояние сканирования восстановлено. " +
            $"Таймер: {timerActive}, " +
            $"осталось минут: {remainingGameMinutes}, " +
            $"доступных товаров: {availableScannedSlots.Count}, " +
            $"товаров партии: {products.Count}."
        );
    }

    // Полная очистка при начале новой игры
    public void ClearScanningState()
    {
        products.Clear();
        availableScannedSlots.Clear();

        timerActive = false;
        remainingGameMinutes = 0;

        startHour = 0;
        startMinute = 0;

        hasScannedAnyProduct = false;

        Debug.Log("Состояние сканирования очищено.");
    }

    private void OnGUI()
    {
        if (crosshairStyle == null)
        {
            crosshairStyle = new GUIStyle(GUI.skin.label);
            crosshairStyle.alignment = TextAnchor.MiddleCenter;
            crosshairStyle.fontSize = 18;
            crosshairStyle.normal.textColor = Color.white;
        }

        GUI.Label(
            new Rect(
                Screen.width / 2f - 10f,
                Screen.height / 2f - 14f,
                20f,
                28f
            ),
            "+",
            crosshairStyle
        );
    }
}

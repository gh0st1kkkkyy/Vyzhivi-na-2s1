
using System.Collections;
using UnityEngine;
using TMPro;

public class GameHUD : MonoBehaviour
{
    [Header("References")]
    public GameClock gameClock;
    public DeliveryTruckManager deliveryManager;
    public EconomyManager economyManager;
    public ShiftPerformanceManager performanceManager;
    public ProductScanningManager scanningManager;

    [Header("UI")]
    public TextMeshProUGUI gameTimeText;
    public TextMeshProUGUI deliveryTimerText;
    public TextMeshProUGUI balanceText;
    public TextMeshProUGUI balanceChangeText;
    public TextMeshProUGUI balanceReasonText;
    public TextMeshProUGUI errorCountText;

    private Coroutine balanceChangeCoroutine;

    private void Start()
    {
        if (gameClock != null)
        {
            gameClock.OnMinuteChanged += UpdateGameTime;

            UpdateGameTime(
                gameClock.CurrentHour,
                gameClock.CurrentMinute
            );
        }

        if (deliveryTimerText != null)
            deliveryTimerText.gameObject.SetActive(false);

        if (economyManager != null)
            economyManager.OnBalanceChanged += ShowBalanceChange;

        if (performanceManager != null)
        {
            performanceManager.OnErrorsChanged += UpdateErrorCount;
            UpdateErrorCount(performanceManager.ErrorsThisWeek);
        }

        UpdateBalance();

        if (balanceChangeText != null)
            balanceChangeText.gameObject.SetActive(false);

        if (balanceReasonText != null)
            balanceReasonText.gameObject.SetActive(false);
    }

    private void Update()
    {
        UpdateDeliveryTimer();
        UpdateBalance();
    }

    private void UpdateGameTime(int hour, int minute)
    {
        if (gameTimeText != null)
            gameTimeText.text = $"{hour:00}:{minute:00}";
    }

    private void UpdateErrorCount(int errors)
    {
        if (errorCountText == null || performanceManager == null)
            return;

        errorCountText.text =
            $"Ошибки за неделю: {errors} / {performanceManager.maxErrorsForBonus}";

        errorCountText.color =
            errors > performanceManager.maxErrorsForBonus
                ? new Color(1f, 0.25f, 0.25f)
                : Color.white;
    }

    private void UpdateDeliveryTimer()
    {
        if (deliveryTimerText == null)
            return;

        // Сначала проверяем таймер поставки.
        if (deliveryManager != null &&
            deliveryManager.DeliveryActive)
        {
            deliveryTimerText.gameObject.SetActive(true);

            int gameMinutes = 0;

            if (gameClock != null &&
                gameClock.realSecondsPerGameMinute > 0f)
            {
                gameMinutes = Mathf.CeilToInt(
                    deliveryManager.RemainingDeliveryTime /
                    gameClock.realSecondsPerGameMinute
                );
            }

            deliveryTimerText.text = deliveryManager.IsReturningBoxes
                ? $"Возврат коробок: {gameMinutes} мин."
                : $"Распаковка: {gameMinutes} мин.";

            return;
        }

        // Если поставка закончилась, показываем таймер сканирования.
        if (scanningManager != null &&
            scanningManager.TimerActive)
        {
            deliveryTimerText.gameObject.SetActive(true);

            deliveryTimerText.text =
                $"Сканирование товаров: {scanningManager.RemainingGameMinutes} мин.";

            return;
        }

        deliveryTimerText.gameObject.SetActive(false);
    }

    private void UpdateBalance()
    {
        if (balanceText == null || economyManager == null)
            return;

        balanceText.text = $"{economyManager.Balance:N0} ₽";
    }

    private void ShowBalanceChange(int amount, string reason)
    {
        if (balanceChangeText == null ||
            balanceReasonText == null)
            return;

        if (balanceChangeCoroutine != null)
            StopCoroutine(balanceChangeCoroutine);

        balanceChangeCoroutine = StartCoroutine(
            BalanceChangeAnimation(amount, reason)
        );
    }

    private IEnumerator BalanceChangeAnimation(
        int amount,
        string reason)
    {
        balanceChangeText.gameObject.SetActive(true);
        balanceReasonText.gameObject.SetActive(true);

        balanceChangeText.text = amount > 0
            ? $"+{amount:N0} ₽"
            : $"-{Mathf.Abs(amount):N0} ₽";

        balanceReasonText.text = reason;

        Color color = amount > 0
            ? new Color(0.2f, 0.9f, 0.3f)
            : new Color(1f, 0.25f, 0.25f);

        color.a = 1f;
        balanceChangeText.color = color;

        yield return new WaitForSeconds(2.5f);

        float duration = 0.5f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            color.a = Mathf.Lerp(
                1f,
                0f,
                elapsed / duration
            );

            balanceChangeText.color = color;

            balanceReasonText.color =
                new Color(1f, 1f, 1f, color.a);

            yield return null;
        }

        balanceChangeText.gameObject.SetActive(false);
        balanceReasonText.gameObject.SetActive(false);

        balanceChangeCoroutine = null;
    }

    private void OnDestroy()
    {
        if (gameClock != null)
            gameClock.OnMinuteChanged -= UpdateGameTime;

        if (economyManager != null)
            economyManager.OnBalanceChanged -= ShowBalanceChange;

        if (performanceManager != null)
            performanceManager.OnErrorsChanged -= UpdateErrorCount;
    }
}

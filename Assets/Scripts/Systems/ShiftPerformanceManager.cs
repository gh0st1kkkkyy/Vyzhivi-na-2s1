
using System;
using UnityEngine;

public class ShiftPerformanceManager : MonoBehaviour
{
    [Header("References")]
    public GameClock gameClock;

    [Header("Performance Rules")]
    public int maxErrorsForBonus = 3;

    public int ErrorsThisWeek { get; private set; }

    public int CurrentDay => currentDay;

    public event Action<int> OnErrorsChanged;

    private int currentDay;

    private void Start()
    {
        if (gameClock == null)
        {
            Debug.LogError(
                "ShiftPerformanceManager: не назначен GameClock!"
            );

            enabled = false;
            return;
        }

        gameClock.OnMinuteChanged += OnGameMinuteChanged;

        OnErrorsChanged?.Invoke(ErrorsThisWeek);
    }

    private void OnDestroy()
    {
        if (gameClock != null)
            gameClock.OnMinuteChanged -= OnGameMinuteChanged;
    }

    private void OnGameMinuteChanged(int hour, int minute)
    {
        if (hour != 0 || minute != 0)
            return;

        currentDay++;

        if (currentDay % 7 == 0)
        {
            Debug.Log(
                $"Новая игровая неделя! Предыдущая неделя: " +
                $"{ErrorsThisWeek} ошибок."
            );

            ErrorsThisWeek = 0;

            OnErrorsChanged?.Invoke(ErrorsThisWeek);
        }
    }

    public void RegisterErrors(int amount)
    {
        if (amount <= 0)
            return;

        ErrorsThisWeek += amount;

        OnErrorsChanged?.Invoke(ErrorsThisWeek);

        Debug.Log(
            $"Добавлено ошибок: {amount}. " +
            $"Всего за неделю: {ErrorsThisWeek}."
        );
    }

    public bool CanReceiveBonus()
    {
        return ErrorsThisWeek <= maxErrorsForBonus;
    }

    // Восстановление данных из сохранения
    public void RestoreState(int savedErrors, int savedCurrentDay)
    {
        ErrorsThisWeek = Mathf.Max(0, savedErrors);
        currentDay = Mathf.Max(0, savedCurrentDay);

        Debug.Log(
            $"Статистика восстановлена. Ошибок: {ErrorsThisWeek}, " +
            $"игровой день: {currentDay}."
        );

        OnErrorsChanged?.Invoke(ErrorsThisWeek);
    }
}

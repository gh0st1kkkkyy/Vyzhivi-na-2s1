
using System;
using UnityEngine;
using TMPro;

public class ShiftCounterManager : MonoBehaviour
{
    public GameClock gameClock;
    public TextMeshProUGUI shiftText;

    private int dayShiftCount;
    private int nightShiftCount;

    public event Action<bool> OnShiftStarted;

    public bool IsNightShift { get; private set; }

    public int DayShiftCount => dayShiftCount;
    public int NightShiftCount => nightShiftCount;

    private void Start()
    {
        if (gameClock == null || shiftText == null)
        {
            Debug.LogError(
                "ShiftCounterManager: не назначены ссылки!"
            );

            enabled = false;
            return;
        }

        gameClock.OnMinuteChanged += UpdateShift;

        shiftText.text = "Подготовка к дневной смене";
    }

    private void UpdateShift(int hour, int minute)
    {
        if (minute != 0)
            return;

        if (hour == 9)
        {
            dayShiftCount++;

            IsNightShift = false;

            shiftText.text =
                $"Дневная смена {dayShiftCount}";

            Debug.Log(
                $"Началась дневная смена {dayShiftCount}"
            );

            OnShiftStarted?.Invoke(false);
        }
        else if (hour == 21)
        {
            nightShiftCount++;

            IsNightShift = true;

            shiftText.text =
                $"Ночная смена {nightShiftCount}";

            Debug.Log(
                $"Началась ночная смена {nightShiftCount}"
            );

            OnShiftStarted?.Invoke(true);
        }
    }

    // Восстановление счётчиков без запуска новой смены
    public void RestoreState(
        int savedDayShiftCount,
        int savedNightShiftCount,
        bool savedIsNightShift)
    {
        dayShiftCount = Mathf.Max(0, savedDayShiftCount);
        nightShiftCount = Mathf.Max(0, savedNightShiftCount);

        IsNightShift = savedIsNightShift;

        if (shiftText != null)
        {
            if (dayShiftCount == 0 && nightShiftCount == 0)
            {
                shiftText.text = "Подготовка к дневной смене";
            }
            else if (IsNightShift)
            {
                shiftText.text =
                    $"Ночная смена {nightShiftCount}";
            }
            else
            {
                shiftText.text =
                    $"Дневная смена {dayShiftCount}";
            }
        }

        Debug.Log("Счётчики смен восстановлены.");
    }

    private void OnDestroy()
    {
        if (gameClock != null)
            gameClock.OnMinuteChanged -= UpdateShift;
    }
}

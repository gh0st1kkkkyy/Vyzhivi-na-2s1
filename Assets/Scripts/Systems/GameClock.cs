
using UnityEngine;
using System;

public class GameClock : MonoBehaviour
{
    [Header("Game Time")]
    [Range(0, 23)]
    public int startHour = 8;

    [Range(0, 59)]
    public int startMinute = 56;

    [Header("Time Settings")]
    [Min(0.01f)]
    public float realSecondsPerGameMinute = 10f;

    public int CurrentHour { get; private set; }
    public int CurrentMinute { get; private set; }

    private float timer;

    public event Action<int, int> OnMinuteChanged;

    private void OnValidate()
    {
        realSecondsPerGameMinute =
            Mathf.Max(0.01f, realSecondsPerGameMinute);
    }

    private void Start()
    {
        realSecondsPerGameMinute =
            Mathf.Max(0.01f, realSecondsPerGameMinute);

        CurrentHour = startHour;
        CurrentMinute = startMinute;

        UpdateTime();
    }

    private void Update()
    {
        float interval =
            Mathf.Max(0.01f, realSecondsPerGameMinute);

        timer += Time.deltaTime;

        int safetyCounter = 0;

        while (timer >= interval && safetyCounter < 10)
        {
            timer -= interval;
            AdvanceMinute();
            safetyCounter++;
        }
    }

    private void AdvanceMinute()
    {
        CurrentMinute++;

        if (CurrentMinute >= 60)
        {
            CurrentMinute = 0;
            CurrentHour++;
        }

        if (CurrentHour >= 24)
            CurrentHour = 0;

        UpdateTime();
    }

    private void UpdateTime()
    {
        OnMinuteChanged?.Invoke(CurrentHour, CurrentMinute);

        Debug.Log(
            $"Игровое время: {CurrentHour:00}:{CurrentMinute:00}"
        );
    }

    public bool IsTime(int hour, int minute)
    {
        return CurrentHour == hour &&
               CurrentMinute == minute;
    }

    public void SetTime(int hour, int minute)
    {
        CurrentHour = Mathf.Clamp(hour, 0, 23);
        CurrentMinute = Mathf.Clamp(minute, 0, 59);

        UpdateTime();
    }

    // Данные для сохранения
    public float GetTimer()
    {
        return timer;
    }

    // Восстановление без вызова событий смены и других систем
    public void RestoreTime(int hour, int minute, float savedTimer)
    {
        CurrentHour = Mathf.Clamp(hour, 0, 23);
        CurrentMinute = Mathf.Clamp(minute, 0, 59);

        float interval =
            Mathf.Max(0.01f, realSecondsPerGameMinute);

        timer = Mathf.Clamp(savedTimer, 0f, interval);

        Debug.Log(
            $"Время восстановлено: {CurrentHour:00}:{CurrentMinute:00}"
        );
    }
}

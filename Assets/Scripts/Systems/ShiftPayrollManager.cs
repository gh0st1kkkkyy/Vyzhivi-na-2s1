
using UnityEngine;

public class ShiftPayrollManager : MonoBehaviour
{
    [Header("References")]
    public GameClock gameClock;
    public EconomyManager economyManager;
    public ShiftPerformanceManager performanceManager;

    [Header("Salary")]
    public int regularSalary = 4000;
    public int perfectSalary = 5000;

    private int currentDay = 0;
    private int lastPaidDay = -1;
    private int lastPaidHour = -1;

    private void Start()
    {
        if (gameClock == null ||
            economyManager == null ||
            performanceManager == null)
        {
            Debug.LogError(
                "ShiftPayrollManager: не назначены ссылки!"
            );

            enabled = false;
            return;
        }

        gameClock.OnMinuteChanged += CheckSalaryTime;
    }

    private void OnDestroy()
    {
        if (gameClock != null)
            gameClock.OnMinuteChanged -= CheckSalaryTime;
    }

    private void CheckSalaryTime(int hour, int minute)
    {
        if (hour == 0 && minute == 0)
            currentDay++;

        if (minute != 55)
            return;

        if (hour != 8 && hour != 20)
            return;

        if (lastPaidDay == currentDay &&
            lastPaidHour == hour)
            return;

        lastPaidDay = currentDay;
        lastPaidHour = hour;

        PaySalary(hour);
    }

    private void PaySalary(int hour)
    {
        bool nightShift = hour == 8;

        int salary = performanceManager.CanReceiveBonus()
            ? perfectSalary
            : regularSalary;

        string shiftName = nightShift
            ? "ночную смену"
            : "обычную смену";

        string reason = salary == perfectSalary
            ? $"Зарплата за {shiftName} (премия, ошибок: {performanceManager.ErrorsThisWeek})"
            : $"Зарплата за {shiftName} (ошибок: {performanceManager.ErrorsThisWeek})";

        economyManager.AddMoney(salary, reason);

        Debug.Log(
            $"Выплачена зарплата за {shiftName}: {salary} ₽. " +
            $"Ошибок за неделю: {performanceManager.ErrorsThisWeek}."
        );
    }
}

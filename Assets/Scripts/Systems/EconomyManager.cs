
using System;
using UnityEngine;

public class EconomyManager : MonoBehaviour
{
    [Header("Player Money")]
    [SerializeField] private int startingBalance = 10000;

    public int Balance { get; private set; }

    public event Action<int, string> OnBalanceChanged;

    private void Awake()
    {
        Balance = startingBalance;

        Debug.Log("Начальный баланс: " + Balance + " ₽");
    }

    public void AddMoney(int amount, string reason)
    {
        if (amount <= 0)
            return;

        Balance += amount;

        OnBalanceChanged?.Invoke(amount, reason);

        Debug.Log(
            $"Получено: {amount} ₽. Причина: {reason}. " +
            $"Баланс: {Balance} ₽"
        );
    }

    public void RemoveMoney(int amount, string reason)
    {
        if (amount <= 0)
            return;

        Balance -= amount;

        OnBalanceChanged?.Invoke(-amount, reason);

        Debug.Log(
            $"Списано: {amount} ₽. Причина: {reason}. " +
            $"Баланс: {Balance} ₽"
        );

        if (Balance < 0)
            Debug.LogWarning("У игрока отрицательный баланс!");
    }

    // Восстановление баланса из сохранения
    public void RestoreBalance(int savedBalance)
    {
        Balance = savedBalance;

        Debug.Log(
            $"Баланс восстановлен: {Balance} ₽"
        );
    }
}

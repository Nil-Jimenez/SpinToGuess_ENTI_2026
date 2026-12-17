using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    [SerializeField] private RoundManager roundManager;
    [SerializeField] private int startingMoney = 0;
    [SerializeField] private int maxComodines = 3;
    [SerializeField] private TMP_Text totalMoneyText;
    [SerializeField] private int startingDebt = 5000;

    [SerializeField] private List<Comodin> startingComodins = new List<Comodin>();

    public int Debt { get; private set; }
    public event Action DebtCleared;

    private readonly List<Comodin> comodines = new List<Comodin>();

    public int Money { get; private set; }
    public IReadOnlyList<Comodin> Comodines => comodines;
    public bool IsFull => comodines.Count >= maxComodines;

    public event Action Changed;

    private void Awake()
    {
        Money = startingMoney;
        Debt = startingDebt;
        GiveStartingComodins();
    }

    private void Start()
    {
        UpdateTotalMoney();
        Changed?.Invoke();   
    }

    private void GiveStartingComodins()
    {
        foreach (var comodin in startingComodins)
        {
            if (comodin != null && !IsFull) comodines.Add(comodin);
        }
    }

    private void UpdateTotalMoney() => totalMoneyText.text = $"Dinero Total: {Money} €";

    private void OnEnable()
    {
        roundManager.RoundWon += AddMoney;
        Changed += UpdateTotalMoney;
    }

    private void OnDisable()
    {
        Changed -= UpdateTotalMoney;
        roundManager.RoundWon -= AddMoney;
    }

    public void AddMoney(int amount)
    {
        Money = Mathf.Max(0, Money + amount);
        Changed?.Invoke();
    }

    public bool AddComodin(Comodin comodin)
    {
        if (comodin == null || IsFull) return false;

        comodines.Add(comodin);
        Changed?.Invoke();
        return true;
    }

    public bool TrySpend(int amount)
    {
        if (Money < amount) return false;
        Money -= amount;
        Changed?.Invoke();
        return true;
    }

    public bool TryBuy(Comodin comodin)
    {
        if (comodin == null || IsFull || !TrySpend(comodin.price)) return false;
        comodines.Add(comodin);
        Changed?.Invoke();
        return true;
    }

    public void Use(int index)
    {
        if (index < 0 || index >= comodines.Count) return;
        if (!roundManager.UseComodin(comodines[index])) return;
        comodines.RemoveAt(index);
        Changed?.Invoke();
    }


    public void ResetRun()
    {
        Money = startingMoney;
        Debt = startingDebt;
        comodines.Clear();
        GiveStartingComodins();
        Changed?.Invoke();
    }

    public bool PayDebt(int amount)
    {
        amount = Mathf.Min(amount, Debt);
        if (amount <= 0 || Money < amount) return false;

        Money -= amount;
        Debt -= amount;
        Changed?.Invoke();

        if (Debt == 0) DebtCleared?.Invoke();
        return true;
    }
}
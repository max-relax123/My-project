using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System;

public class AddCurrency : MonoBehaviour
{
    public static int Amount = 0;
    public static int Workers = 0;
    public static event Action OnDataChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSessionData()
    {
        Amount = 0;
        Workers = 0;
        OnDataChanged = null;
    }

    [Header("UI")]
    public TextMeshProUGUI currencyText;
    public Button empowerClickButton;

    [Header("Click Upgrade")]
    public int clickValue = 1;
    public int empowerClickCost = 5;

    [SerializeField] private TMP_Text empowerClickButtonLabel;

    public int currencyAmount
    {
        get => Amount;
        set => SetAmount(value);
    }

    public int workersAmount
    {
        get => Workers;
        set => SetWorkers(value);
    }

    private void Awake()
    {
        CacheButtonLabel();
    }

    private void OnEnable()
    {
        OnDataChanged += RefreshUI;
        PlayerCustomization.OnChanged += RefreshUI;
    }

    private void OnDisable()
    {
        OnDataChanged -= RefreshUI;
        PlayerCustomization.OnChanged -= RefreshUI;
    }

    private void Start()
    {
        RefreshUI();
    }

    public void ClickButton()
    {
        Add(clickValue);
        NotifyWorkerSystem();
    }

    public void BuyClickUpgrade()
    {
        if (!Spend(empowerClickCost))
            return;

        clickValue++;
        empowerClickCost += 5;

        RefreshUI();
        NotifyWorkerSystem();
    }

    public static void Add(int amount)
    {
        if (amount <= 0)
            return;

        Amount += amount;
        NotifyDataChanged();
    }

    public static bool Spend(int amount)
    {
        if (amount < 0 || Amount < amount)
            return false;

        Amount -= amount;
        NotifyDataChanged();
        return true;
    }

    public static void AddWorkers(int amount)
    {
        if (amount <= 0)
            return;

        Workers += amount;
        NotifyDataChanged();
    }

    public static void RemoveWorkers(int amount)
    {
        if (amount <= 0)
            return;

        Workers = Mathf.Max(0, Workers - amount);
        NotifyDataChanged();
    }

    public static void SetAmount(int amount)
    {
        Amount = Mathf.Max(0, amount);
        NotifyDataChanged();
    }

    public static void SetWorkers(int amount)
    {
        Workers = Mathf.Max(0, amount);
        NotifyDataChanged();
    }

    public static void NotifyDataChanged()
    {
        OnDataChanged?.Invoke();
    }

    public void RefreshUI()
    {
        if (currencyText != null)
        {
            string currencyName = PlayerCustomization.IsConfirmed &&
                                  !string.IsNullOrWhiteSpace(PlayerCustomization.CurrencyName)
                ? PlayerCustomization.CurrencyName
                : "Валюта";

            currencyText.text = currencyName + ": " + Amount;
        }

        UpdateEmpowerClickButton();
    }

    private void CacheButtonLabel()
    {
        if (empowerClickButtonLabel == null && empowerClickButton != null)
            empowerClickButtonLabel = empowerClickButton.GetComponentInChildren<TMP_Text>(true);
    }

    private void UpdateEmpowerClickButton()
    {
        if (empowerClickButton != null)
            empowerClickButton.interactable = Amount >= empowerClickCost;

        if (empowerClickButtonLabel != null)
            empowerClickButtonLabel.text = "Усилить клик (+" + clickValue + ")\nЦена: " + empowerClickCost;
    }

    private void NotifyWorkerSystem()
    {
        HireWorkerScript workerScript = FindAnyObjectByType<HireWorkerScript>();

        if (workerScript != null)
            workerScript.OnSomethingHappened();
    }
}

public static class CurrencyData
{
    public static int Amount
    {
        get => AddCurrency.Amount;
        set => AddCurrency.SetAmount(value);
    }

    public static int Workers
    {
        get => AddCurrency.Workers;
        set => AddCurrency.SetWorkers(value);
    }

    public static event Action OnDataChanged
    {
        add => AddCurrency.OnDataChanged += value;
        remove => AddCurrency.OnDataChanged -= value;
    }

    public static void Add(int amount)
    {
        AddCurrency.Add(amount);
    }

    public static bool Spend(int amount)
    {
        return AddCurrency.Spend(amount);
    }

    public static void AddWorkers(int amount)
    {
        AddCurrency.AddWorkers(amount);
    }

    public static void RemoveWorkers(int amount)
    {
        AddCurrency.RemoveWorkers(amount);
    }
}

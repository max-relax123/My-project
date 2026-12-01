using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class HireWorkerScript : MonoBehaviour
{
    public Button HireWorker;
    public AddCurrency AddCurrency;
    public AddWorkers AddWorkers;

    [SerializeField] private int workerCost = 10;
    [SerializeField] private int workerCostIncrease = 10;

    private bool isTimerRunning = false;
    [SerializeField] private TMP_Text hireWorkerButtonLabel;

    private void Awake()
    {
        if (hireWorkerButtonLabel == null && HireWorker != null)
            hireWorkerButtonLabel = HireWorker.GetComponentInChildren<TMP_Text>(true);
    }

    private void Start()
    {
        SyncWorkers();
        UpdateButtonState();
        OnSomethingHappened();
    }

    private void Update()
    {
        UpdateButtonState();
    }

    private void UpdateButtonState()
    {
        if (HireWorker != null)
        {
            HireWorker.interactable = AddCurrency != null &&
                                      AddCurrency.currencyAmount >= workerCost;
        }

        if (hireWorkerButtonLabel != null)
            hireWorkerButtonLabel.text = "Нанять рабочего\nЦена: " + workerCost;
    }

    public void OnSomethingHappened()
    {
        UpdateButtonState();

        if (AddWorkers != null && AddWorkers.workerAmount > 0 && !isTimerRunning)
            StartCoroutine(AutoGoldIncome());
    }

    public void OnHireWorkerClick()
    {
        if (AddCurrency == null || AddWorkers == null)
        {
            Debug.LogError("HireWorkerScript: назначьте AddCurrency и AddWorkers в Inspector.", this);
            return;
        }

        if (AddCurrency.currencyAmount < workerCost)
        {
            UpdateButtonState();
            return;
        }

        if (!CurrencyData.Spend(workerCost))
            return;

        workerCost += workerCostIncrease;
        AddWorkers.AddWorker();
        SyncWorkers();
        AddCurrency.RefreshUI();
        OnSomethingHappened();
    }

    private IEnumerator AutoGoldIncome()
    {
        isTimerRunning = true;

        while (AddWorkers != null && AddWorkers.workerAmount > 0)
        {
            yield return new WaitForSeconds(1f);

            if (AddCurrency == null || AddWorkers == null)
                break;

            CurrencyData.Add(AddWorkers.workerAmount);
            SyncWorkers();
            AddCurrency.RefreshUI();
            OnSomethingHappened();
        }

        isTimerRunning = false;
    }

    private void SyncWorkers()
    {
        if (AddCurrency != null && AddWorkers != null)
            AddCurrency.workersAmount = AddWorkers.workerAmount;
    }
}

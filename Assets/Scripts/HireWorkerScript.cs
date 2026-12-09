using UnityEngine;
using UnityEngine.UI;

public class HireWorkerScript : MonoBehaviour
{
    public Button HireWorker;
    public AddCurrency AddCurrency;
    public AddWorkers AddWorkers;

    private void Awake()
    {
        if (HireWorker != null)
            HireWorker.interactable = false;
    }

    public void OnSomethingHappened()
    {
    }

    public void OnHireWorkerClick()
    {
        Debug.Log("Теперь рабочих нанимают через меню построенного завода.", this);
    }
}

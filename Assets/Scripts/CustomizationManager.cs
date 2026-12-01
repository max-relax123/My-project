using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public static class PlayerCustomization
{
    public static Sprite CountryFlag { get; internal set; }
    public static string CountryName { get; internal set; }
    public static string CurrencyName { get; internal set; }
    public static bool IsConfirmed { get; internal set; }

    public static event Action OnChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSessionData()
    {
        CountryFlag = null;
        CountryName = null;
        CurrencyName = null;
        IsConfirmed = false;
        OnChanged = null;
    }

    public static void NotifyChanged()
    {
        OnChanged?.Invoke();
    }
}

public class CustomizationManager : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject customizationPanel;
    [SerializeField] private GameObject mainMenuPanel;

    [Header("Flag Selection")]
    [SerializeField] private Image flagPreview;
    [SerializeField] private Image[] flags;

    [Header("Input Fields")]
    [SerializeField] private TMP_InputField countryNameInput;
    [SerializeField] private TMP_InputField currencyNameInput;

    [Header("Game UI")]
    [SerializeField] private Image[] flagDisplays;
    [SerializeField] private TMP_Text[] countryNameDisplays;

    private Sprite[] flagSprites;
    private int selectedFlagIndex;

    private void Awake()
    {
        if (flags == null || flags.Length == 0)
            return;

        flagSprites = new Sprite[flags.Length];

        for (int i = 0; i < flags.Length; i++)
        {
            if (flags[i] != null)
                flagSprites[i] = flags[i].sprite;
        }
    }

    private void Start()
    {
        if (customizationPanel != null)
            customizationPanel.SetActive(true);

        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(false);

        UpdateFlag();
    }

    public void NextFlag()
    {
        if (flagSprites == null || flagSprites.Length == 0)
            return;

        selectedFlagIndex = (selectedFlagIndex + 1) % flagSprites.Length;
        UpdateFlag();
    }

    public void PreviousFlag()
    {
        if (flagSprites == null || flagSprites.Length == 0)
            return;

        selectedFlagIndex = (selectedFlagIndex - 1 + flagSprites.Length) % flagSprites.Length;
        UpdateFlag();
    }

    private void UpdateFlag()
    {
        if (flagSprites == null || flagSprites.Length == 0 || flagPreview == null)
            return;

        if (flagSprites[selectedFlagIndex] == null)
            return;

        flagPreview.sprite = flagSprites[selectedFlagIndex];
        flagPreview.preserveAspect = true;
    }

    public void ConfirmCustomization()
    {
        if (countryNameInput == null || currencyNameInput == null)
        {
            Debug.LogError("Не назначены поля ввода страны или валюты в Inspector.");
            return;
        }

        string country = countryNameInput.text.Trim();
        string currency = currencyNameInput.text.Trim();

        if (string.IsNullOrWhiteSpace(country))
        {
            countryNameInput.Select();
            return;
        }

        if (string.IsNullOrWhiteSpace(currency))
        {
            currencyNameInput.Select();
            return;
        }

        if (flagSprites == null || flagSprites.Length == 0 || flagSprites[selectedFlagIndex] == null)
        {
            Debug.LogError("Не выбран флаг или в массиве Flags отсутствует изображение.");
            return;
        }

        PlayerCustomization.CountryFlag = flagSprites[selectedFlagIndex];
        PlayerCustomization.CountryName = country;
        PlayerCustomization.CurrencyName = currency;
        PlayerCustomization.IsConfirmed = true;

        if (flagDisplays != null)
        {
            foreach (Image image in flagDisplays)
            {
                if (image != null)
                {
                    image.sprite = PlayerCustomization.CountryFlag;
                    image.preserveAspect = true;
                }
            }
        }

        if (countryNameDisplays != null)
        {
            foreach (TMP_Text text in countryNameDisplays)
            {
                if (text != null)
                    text.text = PlayerCustomization.CountryName;
            }
        }

        if (customizationPanel != null)
            customizationPanel.SetActive(false);

        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(true);

        PlayerCustomization.NotifyChanged();
    }
}

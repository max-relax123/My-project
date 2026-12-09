using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Text;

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

    [Header("Character Counters")]
    [SerializeField] private TMP_Text countryNameCounter;
    [SerializeField] private TMP_Text currencyNameCounter;

    [Header("Confirmation")]
    [SerializeField] private Button confirmButton;

    [Header("Game UI")]
    [SerializeField] private Image[] flagDisplays;
    [SerializeField] private TMP_Text[] countryNameDisplays;

    private const int MaxNameLength = 10;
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

        ConfigureInputField(countryNameInput);
        ConfigureInputField(currencyNameInput);

        if (countryNameInput != null)
            countryNameInput.onValueChanged.AddListener(OnInputChanged);

        if (currencyNameInput != null)
            currencyNameInput.onValueChanged.AddListener(OnInputChanged);

        UpdateFlag();
        RefreshInputUI();
    }

    private void OnDestroy()
    {
        if (countryNameInput != null)
            countryNameInput.onValueChanged.RemoveListener(OnInputChanged);

        if (currencyNameInput != null)
            currencyNameInput.onValueChanged.RemoveListener(OnInputChanged);
    }

    private void ConfigureInputField(TMP_InputField input)
    {
        if (input == null)
            return;

        input.characterLimit = MaxNameLength;
        input.characterValidation = TMP_InputField.CharacterValidation.None;
        input.onValidateInput = ValidateLetter;

        if (input.textComponent != null)
            input.textComponent.raycastTarget = false;

        if (input.placeholder != null)
            input.placeholder.raycastTarget = false;

        input.SetTextWithoutNotify(FilterLetters(input.text));
    }

    private char ValidateLetter(string currentText, int characterIndex, char addedCharacter)
    {
        return char.IsLetter(addedCharacter) ? addedCharacter : '\0';
    }

    private string FilterLetters(string value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        StringBuilder result = new StringBuilder(MaxNameLength);

        foreach (char character in value)
        {
            if (!char.IsLetter(character))
                continue;

            result.Append(character);

            if (result.Length >= MaxNameLength)
                break;
        }

        return result.ToString();
    }

    private void OnInputChanged(string value)
    {
        SanitizeInputField(countryNameInput);
        SanitizeInputField(currencyNameInput);
        RefreshInputUI();
    }

    private void SanitizeInputField(TMP_InputField input)
    {
        if (input == null)
            return;

        string filtered = FilterLetters(input.text);

        if (input.text != filtered)
            input.SetTextWithoutNotify(filtered);
    }

    private void RefreshInputUI()
    {
        string country = countryNameInput != null ? countryNameInput.text : string.Empty;
        string currency = currencyNameInput != null ? currencyNameInput.text : string.Empty;

        if (countryNameCounter != null)
            countryNameCounter.text = country.Length + "/" + MaxNameLength;

        if (currencyNameCounter != null)
            currencyNameCounter.text = currency.Length + "/" + MaxNameLength;

        if (confirmButton != null)
            confirmButton.interactable = !string.IsNullOrEmpty(country) && !string.IsNullOrEmpty(currency);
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

        SanitizeInputField(countryNameInput);
        SanitizeInputField(currencyNameInput);
        RefreshInputUI();

        string country = countryNameInput.text.Trim();
        string currency = currencyNameInput.text.Trim();

        if (string.IsNullOrEmpty(country))
        {
            countryNameInput.Select();
            return;
        }

        if (string.IsNullOrEmpty(currency))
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

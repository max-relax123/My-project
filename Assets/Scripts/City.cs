using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class City : MonoBehaviour
{
    [Header("Кнопки и элементы интерфейса")]
    [SerializeField] private GameObject cityButton;
    [SerializeField] private GameObject returnFromCityButton;
    [SerializeField] private GameObject flag;
    [SerializeField] private GameObject flagButton;
    [SerializeField] private GameObject upgradeClickButton;
    [SerializeField] private GameObject hireWorkerButton;
    [SerializeField] private TMP_Text countryName;

    [Header("Поле строительства")]
    [SerializeField, Min(1)] private int gridColumns = 8;
    [SerializeField, Min(1)] private int gridRows = 6;
    [SerializeField] private Vector2 cellSize = new Vector2(72f, 72f);
    [SerializeField, Min(0f)] private float cellSpacing = 3f;
    [SerializeField] private GameObject buildingPrefab;
    [SerializeField] private Color groundColor = new Color(0.10f, 0.34f, 0.14f, 1f);
    [SerializeField] private Color emptyCellColor = new Color(0.35f, 0.68f, 0.35f, 1f);
    [SerializeField] private Color occupiedCellColor = new Color(0.24f, 0.48f, 0.25f, 1f);

    [Header("Покупка домов")]
    [SerializeField, Min(1)] private int firstHousePrice = 100;
    [SerializeField, Min(1)] private int priceIncreasePerHouse = 100;
    [SerializeField] private Vector2 purchaseMenuSize = new Vector2(250f, 142f);

    private static Sprite runtimeUISprite;

    private GameObject cityGridRoot;
    private readonly List<Button> gridCells = new List<Button>();
    private bool[] occupiedCells;
    private Canvas parentCanvas;
    private RectTransform canvasRect;
    private GameObject purchaseMenuRoot;
    private Button buildHouseButton;
    private TMP_Text buildHouseButtonLabel;
    private int selectedCellIndex = -1;
    private int nextHousePrice;

    private void Awake()
    {
        nextHousePrice = Mathf.Max(1, firstHousePrice);
    }

    private void OnEnable()
    {
        AddCurrency.OnDataChanged += RefreshPurchaseMenu;
        PlayerCustomization.OnChanged += RefreshPurchaseMenu;
    }

    private void OnDisable()
    {
        AddCurrency.OnDataChanged -= RefreshPurchaseMenu;
        PlayerCustomization.OnChanged -= RefreshPurchaseMenu;
    }

    public void OpenCity()
    {
        SetActiveSafe(cityButton, false);
        SetActiveSafe(returnFromCityButton, true);
        SetActiveSafe(flag, false);
        SetActiveSafe(flagButton, false);
        SetActiveSafe(upgradeClickButton, false);
        SetActiveSafe(hireWorkerButton, true);

        if (countryName != null)
            countryName.enabled = false;

        CreateGridIfNeeded();

        if (cityGridRoot != null)
            cityGridRoot.SetActive(true);
    }

    public void ExitCity()
    {
        SetActiveSafe(cityButton, true);
        SetActiveSafe(returnFromCityButton, false);
        SetActiveSafe(flag, true);
        SetActiveSafe(flagButton, true);
        SetActiveSafe(upgradeClickButton, true);
        SetActiveSafe(hireWorkerButton, false);

        if (countryName != null)
            countryName.enabled = true;

        ClosePurchaseMenu();

        if (cityGridRoot != null)
            cityGridRoot.SetActive(false);
    }

    private void CreateGridIfNeeded()
    {
        if (cityGridRoot != null)
            return;

        canvasRect = ResolveCanvasRect();

        if (canvasRect == null)
        {
            Debug.LogError("City: объект CityManager должен находиться внутри GameCanvas с компонентом Canvas.", this);
            return;
        }

        gridColumns = Mathf.Max(1, gridColumns);
        gridRows = Mathf.Max(1, gridRows);

        cityGridRoot = new GameObject("CityGrid", typeof(RectTransform), typeof(Image), typeof(GridLayoutGroup));
        cityGridRoot.transform.SetParent(canvasRect, false);

        RectTransform gridRect = cityGridRoot.GetComponent<RectTransform>();
        gridRect.anchorMin = new Vector2(0.5f, 0.5f);
        gridRect.anchorMax = new Vector2(0.5f, 0.5f);
        gridRect.pivot = new Vector2(0.5f, 0.5f);
        gridRect.anchoredPosition = Vector2.zero;

        float width = gridColumns * cellSize.x + (gridColumns - 1) * cellSpacing + 16f;
        float height = gridRows * cellSize.y + (gridRows - 1) * cellSpacing + 16f;
        gridRect.sizeDelta = new Vector2(width, height);

        Image ground = cityGridRoot.GetComponent<Image>();
        ground.sprite = GetDefaultUISprite();
        ground.color = groundColor;
        ground.raycastTarget = false;

        GridLayoutGroup layout = cityGridRoot.GetComponent<GridLayoutGroup>();
        layout.cellSize = cellSize;
        layout.spacing = new Vector2(cellSpacing, cellSpacing);
        layout.padding = new RectOffset(8, 8, 8, 8);
        layout.startCorner = GridLayoutGroup.Corner.UpperLeft;
        layout.startAxis = GridLayoutGroup.Axis.Horizontal;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = gridColumns;

        gridCells.Clear();
        occupiedCells = new bool[gridColumns * gridRows];

        for (int i = 0; i < occupiedCells.Length; i++)
            CreateCell(i);

        cityGridRoot.transform.SetAsFirstSibling();
    }

    private RectTransform ResolveCanvasRect()
    {
        parentCanvas = GetComponentInParent<Canvas>();

        if (parentCanvas == null)
            parentCanvas = FindFirstObjectByType<Canvas>();

        return parentCanvas != null ? parentCanvas.transform as RectTransform : null;
    }

    private void CreateCell(int index)
    {
        GameObject cellObject = new GameObject("Cell_" + index, typeof(RectTransform), typeof(Image), typeof(Button));
        cellObject.transform.SetParent(cityGridRoot.transform, false);

        Image cellImage = cellObject.GetComponent<Image>();
        cellImage.sprite = GetDefaultUISprite();
        cellImage.color = emptyCellColor;

        Button cellButton = cellObject.GetComponent<Button>();
        cellButton.targetGraphic = cellImage;
        cellButton.navigation = new Navigation { mode = Navigation.Mode.None };
        cellButton.onClick.AddListener(() => ShowPurchaseMenu(index));

        ColorBlock colors = cellButton.colors;
        colors.normalColor = emptyCellColor;
        colors.highlightedColor = new Color(0.48f, 0.78f, 0.48f, 1f);
        colors.pressedColor = new Color(0.25f, 0.55f, 0.25f, 1f);
        colors.selectedColor = emptyCellColor;
        cellButton.colors = colors;

        gridCells.Add(cellButton);
    }

    private void ShowPurchaseMenu(int index)
    {
        if (occupiedCells == null || index < 0 || index >= occupiedCells.Length || occupiedCells[index])
            return;

        selectedCellIndex = index;
        CreatePurchaseMenuIfNeeded();

        if (purchaseMenuRoot == null)
            return;

        PositionPurchaseMenu(index);
        purchaseMenuRoot.SetActive(true);
        purchaseMenuRoot.transform.SetAsLastSibling();
        RefreshPurchaseMenu();
    }

    private void CreatePurchaseMenuIfNeeded()
    {
        if (purchaseMenuRoot != null)
            return;

        if (canvasRect == null)
            canvasRect = ResolveCanvasRect();

        if (canvasRect == null)
            return;

        purchaseMenuRoot = new GameObject("HousePurchaseMenu", typeof(RectTransform), typeof(Image));
        purchaseMenuRoot.transform.SetParent(canvasRect, false);

        RectTransform panelRect = purchaseMenuRoot.GetComponent<RectTransform>();
        SetCenteredRect(panelRect, purchaseMenuSize);

        Image panelImage = purchaseMenuRoot.GetComponent<Image>();
        panelImage.sprite = GetDefaultUISprite();
        panelImage.color = new Color(0.10f, 0.14f, 0.10f, 0.97f);
        panelImage.raycastTarget = true;

        buildHouseButton = CreateMenuButton(
            purchaseMenuRoot.transform,
            "BuildHouseButton",
            new Vector2(220f, 58f),
            new Vector2(0f, 31f),
            new Color(0.16f, 0.52f, 0.22f, 1f),
            out buildHouseButtonLabel
        );
        buildHouseButton.onClick.AddListener(ConfirmBuildHouse);

        TMP_Text cancelLabel;
        Button cancelButton = CreateMenuButton(
            purchaseMenuRoot.transform,
            "CancelButton",
            new Vector2(220f, 42f),
            new Vector2(0f, -39f),
            new Color(0.30f, 0.32f, 0.30f, 1f),
            out cancelLabel
        );
        cancelLabel.text = "Отмена";
        cancelButton.onClick.AddListener(ClosePurchaseMenu);

        purchaseMenuRoot.SetActive(false);
    }

    private Button CreateMenuButton(Transform parent, string objectName, Vector2 size, Vector2 position, Color color, out TMP_Text label)
    {
        GameObject buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);

        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        SetCenteredRect(buttonRect, size);
        buttonRect.anchoredPosition = position;

        Image buttonImage = buttonObject.GetComponent<Image>();
        buttonImage.sprite = GetDefaultUISprite();
        buttonImage.color = color;
        buttonImage.raycastTarget = true;

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = buttonImage;
        button.navigation = new Navigation { mode = Navigation.Mode.None };

        ColorBlock colors = button.colors;
        colors.normalColor = color;
        colors.highlightedColor = new Color(
            Mathf.Clamp01(color.r + 0.10f),
            Mathf.Clamp01(color.g + 0.10f),
            Mathf.Clamp01(color.b + 0.10f),
            color.a
        );
        colors.pressedColor = new Color(
            color.r * 0.8f,
            color.g * 0.8f,
            color.b * 0.8f,
            color.a
        );
        colors.disabledColor = new Color(0.35f, 0.35f, 0.35f, 0.75f);
        button.colors = colors;

        GameObject labelObject = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(buttonObject.transform, false);

        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(6f, 3f);
        labelRect.offsetMax = new Vector2(-6f, -3f);

        label = labelObject.GetComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null)
            label.font = TMP_Settings.defaultFontAsset;
        label.fontSize = 17f;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        label.enableWordWrapping = true;
        label.raycastTarget = false;

        return button;
    }

    private void PositionPurchaseMenu(int index)
    {
        if (parentCanvas == null || canvasRect == null || purchaseMenuRoot == null)
            return;

        RectTransform cellRect = gridCells[index].GetComponent<RectTransform>();
        Camera eventCamera = parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : parentCanvas.worldCamera;
        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(eventCamera, cellRect.position);
        Vector2 localPoint;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, eventCamera, out localPoint))
            return;

        float halfWidth = purchaseMenuSize.x * 0.5f;
        float halfHeight = purchaseMenuSize.y * 0.5f;
        Rect canvasBounds = canvasRect.rect;

        localPoint.x = Mathf.Clamp(localPoint.x, canvasBounds.xMin + halfWidth + 8f, canvasBounds.xMax - halfWidth - 8f);
        localPoint.y = Mathf.Clamp(localPoint.y + halfHeight + 20f, canvasBounds.yMin + halfHeight + 8f, canvasBounds.yMax - halfHeight - 8f);

        RectTransform menuRect = purchaseMenuRoot.GetComponent<RectTransform>();
        menuRect.anchoredPosition = localPoint;
    }

    private void ConfirmBuildHouse()
    {
        if (selectedCellIndex < 0 || occupiedCells == null || selectedCellIndex >= occupiedCells.Length || occupiedCells[selectedCellIndex])
        {
            ClosePurchaseMenu();
            return;
        }

        if (!AddCurrency.Spend(nextHousePrice))
        {
            RefreshPurchaseMenu();
            return;
        }

        PlaceBuilding(selectedCellIndex);
        nextHousePrice += Mathf.Max(1, priceIncreasePerHouse);
        ClosePurchaseMenu();
    }

    private void PlaceBuilding(int index)
    {
        if (occupiedCells == null || index < 0 || index >= occupiedCells.Length || occupiedCells[index])
            return;

        Button cellButton = gridCells[index];

        if (buildingPrefab != null)
        {
            GameObject building = Instantiate(buildingPrefab, cellButton.transform, false);
            RectTransform buildingRect = building.GetComponent<RectTransform>();

            if (buildingRect != null)
            {
                buildingRect.anchorMin = new Vector2(0.5f, 0.5f);
                buildingRect.anchorMax = new Vector2(0.5f, 0.5f);
                buildingRect.pivot = new Vector2(0.5f, 0.5f);
                buildingRect.anchoredPosition = Vector2.zero;
                buildingRect.localScale = Vector3.one;
            }
        }
        else
        {
            CreateDefaultBuilding(cellButton.transform);
        }

        occupiedCells[index] = true;
        cellButton.interactable = false;
        cellButton.GetComponent<Image>().color = occupiedCellColor;
    }

    private void CreateDefaultBuilding(Transform parent)
    {
        RectTransform body = CreateVisual(parent, "Building_Body", new Vector2(38f, 38f), new Color(0.42f, 0.38f, 0.32f, 1f), Vector2.zero);
        CreateVisual(body, "Roof", new Vector2(46f, 9f), new Color(0.55f, 0.18f, 0.13f, 1f), new Vector2(0f, 20f));
        CreateVisual(body, "Window_Left", new Vector2(7f, 9f), new Color(0.75f, 0.88f, 0.95f, 1f), new Vector2(-9f, 4f));
        CreateVisual(body, "Window_Right", new Vector2(7f, 9f), new Color(0.75f, 0.88f, 0.95f, 1f), new Vector2(9f, 4f));
        CreateVisual(body, "Door", new Vector2(8f, 14f), new Color(0.24f, 0.16f, 0.10f, 1f), new Vector2(0f, -12f));
    }

    private RectTransform CreateVisual(Transform parent, string objectName, Vector2 size, Color color, Vector2 position)
    {
        GameObject visual = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        visual.transform.SetParent(parent, false);

        RectTransform rect = visual.GetComponent<RectTransform>();
        SetCenteredRect(rect, size);
        rect.anchoredPosition = position;

        Image image = visual.GetComponent<Image>();
        image.sprite = GetDefaultUISprite();
        image.color = color;
        image.raycastTarget = false;

        return rect;
    }

    private void RefreshPurchaseMenu()
    {
        if (purchaseMenuRoot == null || !purchaseMenuRoot.activeSelf || buildHouseButton == null || buildHouseButtonLabel == null)
            return;

        string currencyName = PlayerCustomization.IsConfirmed && !string.IsNullOrWhiteSpace(PlayerCustomization.CurrencyName)
            ? PlayerCustomization.CurrencyName
            : "монет";

        buildHouseButtonLabel.text = "Построить дом\nЦена: " + nextHousePrice + " " + currencyName;
        buildHouseButton.interactable = AddCurrency.Amount >= nextHousePrice;
    }

    private void ClosePurchaseMenu()
    {
        selectedCellIndex = -1;

        if (purchaseMenuRoot != null)
            purchaseMenuRoot.SetActive(false);
    }

    private void SetCenteredRect(RectTransform rect, Vector2 size)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = Vector2.zero;
        rect.localScale = Vector3.one;
    }

    private Sprite GetDefaultUISprite()
    {
        if (runtimeUISprite == null)
        {
            runtimeUISprite = Sprite.Create(
                Texture2D.whiteTexture,
                new Rect(0f, 0f, 1f, 1f),
                new Vector2(0.5f, 0.5f),
                100f
            );
            runtimeUISprite.name = "RuntimeUISprite";
        }

        return runtimeUISprite;
    }

    public void ClearBuildings()
    {
        ClosePurchaseMenu();

        for (int i = 0; i < gridCells.Count; i++)
        {
            Button cell = gridCells[i];

            for (int child = cell.transform.childCount - 1; child >= 0; child--)
                Destroy(cell.transform.GetChild(child).gameObject);

            cell.interactable = true;
            cell.GetComponent<Image>().color = emptyCellColor;
        }

        if (occupiedCells != null)
            Array.Clear(occupiedCells, 0, occupiedCells.Length);
    }

    private void SetActiveSafe(GameObject target, bool value)
    {
        if (target != null)
            target.SetActive(value);
    }
}

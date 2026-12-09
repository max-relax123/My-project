using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class City : MonoBehaviour
{
    private enum BuildingType
    {
        Empty,
        House,
        Factory
    }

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

    [Header("Цены построек")]
    [SerializeField, Min(1)] private int firstHousePrice = 100;
    [SerializeField, Min(1)] private int housePriceIncrease = 100;
    [SerializeField, Min(1)] private int firstFactoryPrice = 500;
    [SerializeField, Min(1)] private int factoryPriceIncrease = 250;

    [Header("Рабочие и заводы")]
    [SerializeField, Min(1)] private int workersPerHouse = 5;
    [SerializeField, Min(1)] private int workplacesPerFactory = 10;
    [SerializeField, Min(1)] private int firstWorkerPrice = 10;
    [SerializeField, Min(0)] private int workerPriceIncrease = 10;
    [SerializeField, Min(1)] private int incomePerWorkerPerSecond = 1;

    [Header("Меню строительства")]
    [SerializeField] private Vector2 purchaseMenuSize = new Vector2(280f, 300f);

    private static Sprite runtimeUISprite;

    private GameObject cityGridRoot;
    private readonly List<Button> gridCells = new List<Button>();
    private BuildingType[] cellBuildings;
    private int[] factoryWorkerCounts;

    private Canvas parentCanvas;
    private RectTransform canvasRect;

    private GameObject purchaseMenuRoot;
    private TMP_Text menuInfoLabel;
    private Button buildHouseButton;
    private TMP_Text buildHouseButtonLabel;
    private Button buildFactoryButton;
    private TMP_Text buildFactoryButtonLabel;
    private Button hireFactoryWorkerButton;
    private TMP_Text hireFactoryWorkerButtonLabel;
    private Button cancelButton;

    private GameObject statsObject;
    private TMP_Text statsText;

    private int selectedCellIndex = -1;
    private int houseCount;
    private int factoryCount;
    private int employedWorkers;
    private int nextHousePrice;
    private int nextFactoryPrice;
    private int nextWorkerPrice;
    private Coroutine incomeCoroutine;

    private void Awake()
    {
        nextHousePrice = Mathf.Max(1, firstHousePrice);
        nextFactoryPrice = Mathf.Max(1, firstFactoryPrice);
        nextWorkerPrice = Mathf.Max(1, firstWorkerPrice);
    }

    private void OnEnable()
    {
        AddCurrency.OnDataChanged += RefreshInterface;
        PlayerCustomization.OnChanged += RefreshInterface;
    }

    private void OnDisable()
    {
        AddCurrency.OnDataChanged -= RefreshInterface;
        PlayerCustomization.OnChanged -= RefreshInterface;
    }

    public void OpenCity()
    {
        SetActiveSafe(cityButton, false);
        SetActiveSafe(returnFromCityButton, true);
        SetActiveSafe(flag, false);
        SetActiveSafe(flagButton, false);
        SetActiveSafe(upgradeClickButton, false);
        SetActiveSafe(hireWorkerButton, false);

        if (countryName != null)
            countryName.enabled = false;

        CreateGridIfNeeded();

        if (cityGridRoot != null)
            cityGridRoot.SetActive(true);

        CreateStatsIfNeeded();
        if (statsObject != null)
        {
            statsObject.SetActive(true);
            statsObject.transform.SetAsLastSibling();
        }

        UpdateCityStats();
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

        if (statsObject != null)
            statsObject.SetActive(false);
    }

    private void CreateGridIfNeeded()
    {
        if (cityGridRoot != null)
            return;

        canvasRect = ResolveCanvasRect();

        if (canvasRect == null)
        {
            Debug.LogError("City: CityManager должен находиться внутри GameCanvas с компонентом Canvas.", this);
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

        int totalCells = gridColumns * gridRows;
        cellBuildings = new BuildingType[totalCells];
        factoryWorkerCounts = new int[totalCells];
        gridCells.Clear();

        for (int i = 0; i < totalCells; i++)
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
        cellButton.onClick.AddListener(() => ShowCellMenu(index));

        ColorBlock colors = cellButton.colors;
        colors.normalColor = emptyCellColor;
        colors.highlightedColor = new Color(0.48f, 0.78f, 0.48f, 1f);
        colors.pressedColor = new Color(0.25f, 0.55f, 0.25f, 1f);
        colors.selectedColor = emptyCellColor;
        cellButton.colors = colors;

        gridCells.Add(cellButton);
    }

    private void ShowCellMenu(int index)
    {
        if (cellBuildings == null || index < 0 || index >= cellBuildings.Length)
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

        purchaseMenuRoot = new GameObject("BuildingMenu", typeof(RectTransform), typeof(Image));
        purchaseMenuRoot.transform.SetParent(canvasRect, false);
        SetCenteredRect(purchaseMenuRoot.GetComponent<RectTransform>(), purchaseMenuSize);

        Image panelImage = purchaseMenuRoot.GetComponent<Image>();
        panelImage.sprite = GetDefaultUISprite();
        panelImage.color = new Color(0.10f, 0.14f, 0.10f, 0.98f);
        panelImage.raycastTarget = true;

        menuInfoLabel = CreateMenuLabel(purchaseMenuRoot.transform, "Info", new Vector2(250f, 42f), new Vector2(0f, 119f), 17f);

        buildHouseButton = CreateMenuButton(
            purchaseMenuRoot.transform, "BuildHouseButton", new Vector2(250f, 52f), new Vector2(0f, 57f),
            new Color(0.16f, 0.52f, 0.22f, 1f), out buildHouseButtonLabel);
        buildHouseButton.onClick.AddListener(ConfirmBuildHouse);

        buildFactoryButton = CreateMenuButton(
            purchaseMenuRoot.transform, "BuildFactoryButton", new Vector2(250f, 52f), new Vector2(0f, -2f),
            new Color(0.20f, 0.39f, 0.62f, 1f), out buildFactoryButtonLabel);
        buildFactoryButton.onClick.AddListener(ConfirmBuildFactory);

        hireFactoryWorkerButton = CreateMenuButton(
            purchaseMenuRoot.transform, "HireFactoryWorkerButton", new Vector2(250f, 58f), new Vector2(0f, 20f),
            new Color(0.16f, 0.52f, 0.22f, 1f), out hireFactoryWorkerButtonLabel);
        hireFactoryWorkerButton.onClick.AddListener(ConfirmHireFactoryWorker);

        cancelButton = CreateMenuButton(
            purchaseMenuRoot.transform, "CancelButton", new Vector2(250f, 42f), new Vector2(0f, -111f),
            new Color(0.30f, 0.32f, 0.30f, 1f), out TMP_Text cancelLabel);
        cancelLabel.text = "Отмена";
        cancelButton.onClick.AddListener(ClosePurchaseMenu);

        purchaseMenuRoot.SetActive(false);
    }

    private TMP_Text CreateMenuLabel(Transform parent, string objectName, Vector2 size, Vector2 position, float fontSize)
    {
        GameObject labelObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(parent, false);

        RectTransform rect = labelObject.GetComponent<RectTransform>();
        SetCenteredRect(rect, size);
        rect.anchoredPosition = position;

        TMP_Text label = labelObject.GetComponent<TMP_Text>();
        if (TMP_Settings.defaultFontAsset != null)
            label.font = TMP_Settings.defaultFontAsset;
        label.fontSize = fontSize;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        label.enableWordWrapping = true;
        label.raycastTarget = false;
        return label;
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
            Mathf.Clamp01(color.r + 0.10f), Mathf.Clamp01(color.g + 0.10f), Mathf.Clamp01(color.b + 0.10f), color.a);
        colors.pressedColor = new Color(color.r * 0.8f, color.g * 0.8f, color.b * 0.8f, color.a);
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

    private void RefreshPurchaseMenu()
    {
        UpdateCityStats();

        if (purchaseMenuRoot == null || !purchaseMenuRoot.activeSelf || selectedCellIndex < 0 || cellBuildings == null)
            return;

        string currencyName = GetCurrencyName();
        BuildingType type = cellBuildings[selectedCellIndex];

        bool isEmpty = type == BuildingType.Empty;
        bool isHouse = type == BuildingType.House;
        bool isFactory = type == BuildingType.Factory;

        buildHouseButton.gameObject.SetActive(isEmpty);
        buildFactoryButton.gameObject.SetActive(isEmpty);
        hireFactoryWorkerButton.gameObject.SetActive(isFactory);

        if (isEmpty)
        {
            menuInfoLabel.text = "Пустой участок\nВыбери постройку";

            buildHouseButtonLabel.text = "Построить дом\nЦена: " + nextHousePrice + " " + currencyName;
            buildHouseButton.interactable = AddCurrency.Amount >= nextHousePrice;

            buildFactoryButtonLabel.text = "Построить завод\nЦена: " + nextFactoryPrice + " " + currencyName;
            buildFactoryButton.interactable = AddCurrency.Amount >= nextFactoryPrice;
        }
        else if (isHouse)
        {
            menuInfoLabel.text = "Жилой дом\nДобавляет " + workersPerHouse + " жителей";
        }
        else if (isFactory)
        {
            int factoryWorkers = factoryWorkerCounts[selectedCellIndex];
            int freeResidents = Mathf.Max(0, houseCount * workersPerHouse - employedWorkers);
            int freeFactoryPlaces = Mathf.Max(0, workplacesPerFactory - factoryWorkers);

            menuInfoLabel.text = "Завод: " + factoryWorkers + "/" + workplacesPerFactory + " рабочих\nСвободных жителей: " + freeResidents;

            if (freeResidents <= 0)
            {
                hireFactoryWorkerButtonLabel.text = "Нет свободных жителей";
                hireFactoryWorkerButton.interactable = false;
            }
            else if (freeFactoryPlaces <= 0)
            {
                hireFactoryWorkerButtonLabel.text = "Завод заполнен";
                hireFactoryWorkerButton.interactable = false;
            }
            else
            {
                hireFactoryWorkerButtonLabel.text = "Нанять рабочего\nЦена: " + nextWorkerPrice + " " + currencyName;
                hireFactoryWorkerButton.interactable = AddCurrency.Amount >= nextWorkerPrice;
            }
        }
    }

    private string GetCurrencyName()
    {
        return PlayerCustomization.IsConfirmed && !string.IsNullOrWhiteSpace(PlayerCustomization.CurrencyName)
            ? PlayerCustomization.CurrencyName
            : "монет";
    }

    private void ConfirmBuildHouse()
    {
        if (!IsSelectedEmptyCell() || !AddCurrency.Spend(nextHousePrice))
        {
            RefreshPurchaseMenu();
            return;
        }

        PlaceBuilding(selectedCellIndex, BuildingType.House);
        houseCount++;
        nextHousePrice += Mathf.Max(1, housePriceIncrease);
        ClosePurchaseMenu();
        RefreshInterface();
    }

    private void ConfirmBuildFactory()
    {
        if (!IsSelectedEmptyCell() || !AddCurrency.Spend(nextFactoryPrice))
        {
            RefreshPurchaseMenu();
            return;
        }

        PlaceBuilding(selectedCellIndex, BuildingType.Factory);
        factoryCount++;
        nextFactoryPrice += Mathf.Max(1, factoryPriceIncrease);
        ClosePurchaseMenu();
        RefreshInterface();
    }

    private void ConfirmHireFactoryWorker()
    {
        if (selectedCellIndex < 0 || cellBuildings == null || selectedCellIndex >= cellBuildings.Length)
            return;

        if (cellBuildings[selectedCellIndex] != BuildingType.Factory)
            return;

        int freeResidents = houseCount * workersPerHouse - employedWorkers;
        int freeFactoryPlaces = workplacesPerFactory - factoryWorkerCounts[selectedCellIndex];

        if (freeResidents <= 0 || freeFactoryPlaces <= 0 || !AddCurrency.Spend(nextWorkerPrice))
        {
            RefreshPurchaseMenu();
            return;
        }

        factoryWorkerCounts[selectedCellIndex]++;
        employedWorkers++;

        AddWorkers workerManager = FindFirstObjectByType<AddWorkers>();
        if (workerManager != null)
            workerManager.AddWorker();

        AddCurrency.SetWorkers(employedWorkers);
        nextWorkerPrice += workerPriceIncrease;

        StartIncomeIfNeeded();
        RefreshInterface();
    }

    private bool IsSelectedEmptyCell()
    {
        return cellBuildings != null && selectedCellIndex >= 0 && selectedCellIndex < cellBuildings.Length &&
               cellBuildings[selectedCellIndex] == BuildingType.Empty;
    }

    private void PlaceBuilding(int index, BuildingType type)
    {
        if (cellBuildings == null || index < 0 || index >= cellBuildings.Length || cellBuildings[index] != BuildingType.Empty)
            return;

        Transform cellTransform = gridCells[index].transform;

        if (type == BuildingType.House)
            CreateHouseVisual(cellTransform);
        else if (type == BuildingType.Factory)
            CreateFactoryVisual(cellTransform);

        cellBuildings[index] = type;
        gridCells[index].GetComponent<Image>().color = occupiedCellColor;
    }

    private void CreateHouseVisual(Transform parent)
    {
        if (buildingPrefab != null)
        {
            GameObject building = Instantiate(buildingPrefab, parent, false);
            RectTransform buildingRect = building.GetComponent<RectTransform>();
            if (buildingRect != null)
            {
                buildingRect.anchorMin = new Vector2(0.5f, 0.5f);
                buildingRect.anchorMax = new Vector2(0.5f, 0.5f);
                buildingRect.pivot = new Vector2(0.5f, 0.5f);
                buildingRect.anchoredPosition = Vector2.zero;
                buildingRect.localScale = Vector3.one;
            }
            return;
        }

        RectTransform body = CreateVisual(parent, "House_Body", new Vector2(36f, 32f), new Color(0.48f, 0.40f, 0.30f, 1f), Vector2.zero);
        CreateVisual(body, "Roof", new Vector2(46f, 9f), new Color(0.62f, 0.20f, 0.14f, 1f), new Vector2(0f, 18f));
        CreateVisual(body, "Window_Left", new Vector2(7f, 9f), new Color(0.75f, 0.88f, 0.95f, 1f), new Vector2(-9f, 4f));
        CreateVisual(body, "Window_Right", new Vector2(7f, 9f), new Color(0.75f, 0.88f, 0.95f, 1f), new Vector2(9f, 4f));
        CreateVisual(body, "Door", new Vector2(8f, 14f), new Color(0.24f, 0.16f, 0.10f, 1f), new Vector2(0f, -10f));
    }

    private void CreateFactoryVisual(Transform parent)
    {
        RectTransform body = CreateVisual(parent, "Factory_Body", new Vector2(48f, 32f), new Color(0.42f, 0.44f, 0.47f, 1f), Vector2.zero);
        CreateVisual(body, "Factory_Roof", new Vector2(52f, 8f), new Color(0.25f, 28f / 100f, 0.32f, 1f), new Vector2(0f, 17f));
        CreateVisual(body, "Factory_Chimney", new Vector2(9f, 24f), new Color(0.34f, 0.36f, 0.39f, 1f), new Vector2(15f, 25f));
        CreateVisual(body, "Factory_Door", new Vector2(10f, 17f), new Color(0.20f, 0.22f, 0.24f, 1f), new Vector2(-12f, -7f));
        CreateVisual(body, "Factory_Window", new Vector2(12f, 10f), new Color(0.75f, 0.88f, 0.95f, 1f), new Vector2(8f, 4f));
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

    private void StartIncomeIfNeeded()
    {
        if (incomeCoroutine == null && employedWorkers > 0)
            incomeCoroutine = StartCoroutine(FactoryIncomeRoutine());
    }

    private IEnumerator FactoryIncomeRoutine()
    {
        while (employedWorkers > 0)
        {
            yield return new WaitForSeconds(1f);

            if (employedWorkers > 0)
            {
                AddCurrency.Add(employedWorkers * incomePerWorkerPerSecond);
                UpdateCityStats();
            }
        }

        incomeCoroutine = null;
    }

    private void CreateStatsIfNeeded()
    {
        if (statsObject != null || canvasRect == null)
            return;

        statsObject = new GameObject("CityStats", typeof(RectTransform), typeof(TextMeshProUGUI));
        statsObject.transform.SetParent(canvasRect, false);

        RectTransform rect = statsObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -18f);
        rect.sizeDelta = new Vector2(760f, 66f);

        statsText = statsObject.GetComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null)
            statsText.font = TMP_Settings.defaultFontAsset;
        statsText.fontSize = 18f;
        statsText.color = Color.white;
        statsText.alignment = TextAlignmentOptions.Center;
        statsText.enableWordWrapping = true;
        statsText.raycastTarget = false;
    }

    private void UpdateCityStats()
    {
        if (statsText == null)
            return;

        int totalResidents = houseCount * workersPerHouse;
        int totalWorkplaces = factoryCount * workplacesPerFactory;
        int maxEmployableWorkers = Mathf.Min(totalResidents, totalWorkplaces);
        int freeResidents = Mathf.Max(0, totalResidents - employedWorkers);
        int freeWorkplaces = Mathf.Max(0, totalWorkplaces - employedWorkers);
        int income = employedWorkers * incomePerWorkerPerSecond;

        statsText.text = "Дома: " + houseCount + " | Жители: " + totalResidents + " (свободно: " + freeResidents + ")\n" +
                         "Заводы: " + factoryCount + " | Работают: " + employedWorkers + "/" + maxEmployableWorkers +
                         " | Доход: +" + income + "/сек";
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

        purchaseMenuRoot.GetComponent<RectTransform>().anchoredPosition = localPoint;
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
                100f);
            runtimeUISprite.name = "RuntimeUISprite";
        }

        return runtimeUISprite;
    }

    public void ClearBuildings()
    {
        ClosePurchaseMenu();

        if (gridCells != null)
        {
            for (int i = 0; i < gridCells.Count; i++)
            {
                Button cell = gridCells[i];
                for (int child = cell.transform.childCount - 1; child >= 0; child--)
                    Destroy(cell.transform.GetChild(child).gameObject);

                cell.GetComponent<Image>().color = emptyCellColor;
            }
        }

        if (cellBuildings != null)
            Array.Clear(cellBuildings, 0, cellBuildings.Length);
        if (factoryWorkerCounts != null)
            Array.Clear(factoryWorkerCounts, 0, factoryWorkerCounts.Length);

        houseCount = 0;
        factoryCount = 0;
        employedWorkers = 0;
        nextHousePrice = Mathf.Max(1, firstHousePrice);
        nextFactoryPrice = Mathf.Max(1, firstFactoryPrice);
        nextWorkerPrice = Mathf.Max(1, firstWorkerPrice);
        AddCurrency.SetWorkers(0);
        UpdateCityStats();
    }

    private void RefreshInterface()
    {
        RefreshPurchaseMenu();
    }

    private void SetActiveSafe(GameObject target, bool value)
    {
        if (target != null)
            target.SetActive(value);
    }
}


using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class PauseMenuController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SaveManager saveManager;

    private Canvas canvas;
    private GameObject pausePanel;
    private GameObject settingsPanel;

    private TextMeshProUGUI statusText;
    private Slider volumeSlider;

    private bool isPaused;
    private bool settingsOpen;

    public bool IsPaused => isPaused;

    private void Awake()
    {
        if (saveManager == null)
            saveManager = FindAnyObjectByType<SaveManager>();

        CreateInterface();
    }

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        if (!Keyboard.current.escapeKey.wasPressedThisFrame)
            return;

        if (!isPaused)
        {
            PauseGame();
            return;
        }

        if (settingsOpen)
        {
            ShowPausePanel();
            return;
        }

        ResumeGame();
    }

    private void LateUpdate()
    {
        if (!isPaused)
            return;

        // Другие скрипты не должны захватывать курсор во время паузы.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void CreateInterface()
    {
        GameObject canvasObject = new GameObject("PauseCanvas");
        canvasObject.transform.SetParent(transform, false);

        canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();

        CreatePausePanel();
        CreateSettingsPanel();

        pausePanel.SetActive(false);
        settingsPanel.SetActive(false);
    }

    private void CreatePausePanel()
    {
        pausePanel = CreatePanel(
            "PausePanel",
            new Color(0.025f, 0.035f, 0.065f, 0.97f)
        );

        CreateText(
            pausePanel.transform,
            "ПАУЗА",
            58,
            new Vector2(0, 250),
            new Vector2(700, 90)
        );

        CreateButton(
            pausePanel.transform,
            "ПРОДОЛЖИТЬ",
            new Vector2(0, 135),
            ResumeGame
        );

        CreateButton(
            pausePanel.transform,
            "СОХРАНИТЬ ИГРУ",
            new Vector2(0, 45),
            SaveGame
        );

        CreateButton(
            pausePanel.transform,
            "НАСТРОЙКИ",
            new Vector2(0, -45),
            ShowSettings
        );

        CreateButton(
            pausePanel.transform,
            "В ГЛАВНОЕ МЕНЮ",
            new Vector2(0, -135),
            ReturnToMainMenu
        );

        statusText = CreateText(
            pausePanel.transform,
            "",
            20,
            new Vector2(0, -240),
            new Vector2(900, 50)
        );
    }

    private void CreateSettingsPanel()
    {
        settingsPanel = CreatePanel(
            "PauseSettingsPanel",
            new Color(0.025f, 0.035f, 0.065f, 0.97f)
        );

        CreateText(
            settingsPanel.transform,
            "НАСТРОЙКИ",
            55,
            new Vector2(0, 180),
            new Vector2(700, 90)
        );

        CreateText(
            settingsPanel.transform,
            "ГРОМКОСТЬ",
            30,
            new Vector2(0, 65),
            new Vector2(500, 55)
        );

        GameObject sliderObject = new GameObject("VolumeSlider");
        sliderObject.transform.SetParent(settingsPanel.transform, false);

        RectTransform sliderRect =
            sliderObject.AddComponent<RectTransform>();

        sliderRect.anchorMin = new Vector2(0.5f, 0.5f);
        sliderRect.anchorMax = new Vector2(0.5f, 0.5f);
        sliderRect.anchoredPosition = new Vector2(0, -10);
        sliderRect.sizeDelta = new Vector2(500, 30);

        Image background = sliderObject.AddComponent<Image>();
        background.color = new Color(0.2f, 0.25f, 0.32f);

        volumeSlider = sliderObject.AddComponent<Slider>();
        volumeSlider.minValue = 0;
        volumeSlider.maxValue = 1;
        volumeSlider.value = AudioListener.volume;
        volumeSlider.targetGraphic = background;

        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderObject.transform, false);

        RectTransform fillAreaRect =
            fillArea.AddComponent<RectTransform>();

        fillAreaRect.anchorMin = Vector2.zero;
        fillAreaRect.anchorMax = Vector2.one;
        fillAreaRect.offsetMin = new Vector2(5, 5);
        fillAreaRect.offsetMax = new Vector2(-5, -5);

        GameObject fill = new GameObject("Fill");
        fill.transform.SetParent(fillArea.transform, false);

        RectTransform fillRect = fill.AddComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        Image fillImage = fill.AddComponent<Image>();
        fillImage.color = new Color(0.2f, 0.65f, 0.95f);

        volumeSlider.fillRect = fillRect;

        volumeSlider.onValueChanged.AddListener(
            value => AudioListener.volume = value
        );

        CreateButton(
            settingsPanel.transform,
            "НАЗАД",
            new Vector2(0, -160),
            ShowPausePanel,
            350
        );
    }

    private GameObject CreatePanel(string objectName, Color color)
    {
        GameObject panel = new GameObject(objectName);
        panel.transform.SetParent(canvas.transform, false);

        RectTransform rect = panel.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = panel.AddComponent<Image>();
        image.color = color;

        return panel;
    }

    private TextMeshProUGUI CreateText(
        Transform parent,
        string value,
        int size,
        Vector2 position,
        Vector2 dimensions)
    {
        GameObject obj = new GameObject("Text");
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = dimensions;

        TextMeshProUGUI text = obj.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = size;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;

        return text;
    }

    private Button CreateButton(
        Transform parent,
        string label,
        Vector2 position,
        UnityEngine.Events.UnityAction action,
        float width = 500)
    {
        GameObject obj = new GameObject(label + "Button");
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(width, 75);

        Image image = obj.AddComponent<Image>();
        image.color = new Color(0.08f, 0.22f, 0.48f, 0.98f);

        Button button = obj.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);

        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.08f, 0.22f, 0.48f);
        colors.highlightedColor = new Color(0.16f, 0.38f, 0.65f);
        colors.pressedColor = new Color(0.04f, 0.13f, 0.3f);
        button.colors = colors;

        CreateText(
            obj.transform,
            label,
            26,
            Vector2.zero,
            new Vector2(width - 20, 65)
        );

        return button;
    }

    private void PauseGame()
    {
        isPaused = true;
        settingsOpen = false;

        Time.timeScale = 0f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        pausePanel.SetActive(true);
        settingsPanel.SetActive(false);

        statusText.text = "";
    }

    private void ResumeGame()
    {
        isPaused = false;
        settingsOpen = false;

        Time.timeScale = 1f;

        pausePanel.SetActive(false);
        settingsPanel.SetActive(false);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void ShowSettings()
    {
        settingsOpen = true;

        pausePanel.SetActive(false);
        settingsPanel.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void ShowPausePanel()
    {
        settingsOpen = false;

        settingsPanel.SetActive(false);
        pausePanel.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void SaveGame()
    {
        if (saveManager == null)
            saveManager = FindAnyObjectByType<SaveManager>();

        if (saveManager == null)
        {
            statusText.text = "Ошибка: SaveManager не найден.";
            Debug.LogError("PauseMenuController: SaveManager не найден.");
            return;
        }

        saveManager.SaveCurrentSlot();

        statusText.text = "Сохранение отправлено. Проверь Console.";
    }

    private void ReturnToMainMenu()
    {
        MainMenuController menu =
            FindAnyObjectByType<MainMenuController>();

        if (menu == null)
        {
            Debug.LogError(
                "PauseMenuController: MainMenuController не найден."
            );
            return;
        }

        Time.timeScale = 0f;

        menu.ReturnToMainMenu();

        isPaused = false;
        settingsOpen = false;

        pausePanel.SetActive(false);
        settingsPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}

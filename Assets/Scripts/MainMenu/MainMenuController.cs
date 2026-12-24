
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using TMPro;
using Unity.Scripting.LifecycleManagement;

[NoAutoStaticsCleanup]
public class MainMenuController : MonoBehaviour
{
    private const string MainSceneName = "MainScene";
    private const string MainMenuSceneName = "MainMenu";
    private const string LastSaveKey = "LastSaveSlot";

    private static MainMenuController instance;

    private Canvas canvas;
    private Font unusedFont;

    private GameObject mainPanel;
    private GameObject slotsPanel;
    private GameObject settingsPanel;
    private GameObject confirmPanel;

    private TextMeshProUGUI statusText;
    private Slider volumeSlider;

    private bool selectingNewGame;
    private int selectedSlot = 1;

    private static bool pendingLoad;
    private static int pendingSlot;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        CreateInterface();

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            instance = null;
        }
    }

    private void CreateInterface()
    {
        GameObject canvasObject = new GameObject("MainMenuCanvas");
        canvasObject.transform.SetParent(transform, false);

        canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();

        if (FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject eventObject = new GameObject("EventSystem");
            eventObject.transform.SetParent(transform, false);
            eventObject.AddComponent<EventSystem>();
            eventObject.AddComponent<InputSystemUIInputModule>();
        }

        CreateMainPanel();
        CreateSlotsPanel();
        CreateSettingsPanel();
        CreateConfirmPanel();

        ShowMainPanel();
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
        string text,
        int size,
        Vector2 position,
        Vector2 dimensions,
        Color color,
        FontStyles style = FontStyles.Normal)
    {
        GameObject obj = new GameObject("Text");
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = dimensions;

        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.fontStyle = style;
        tmp.alignment = TextAlignmentOptions.Center;

        return tmp;
    }

    private Button CreateButton(
        Transform parent,
        string label,
        Vector2 position,
        UnityEngine.Events.UnityAction action,
        float width = 430f,
        float height = 75f)
    {
        GameObject obj = new GameObject(label + "Button");
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(width, height);

        Image image = obj.AddComponent<Image>();
        image.color = new Color(0.12f, 0.28f, 0.48f, 0.96f);

        Button button = obj.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);

        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.12f, 0.28f, 0.48f);
        colors.highlightedColor = new Color(0.2f, 0.42f, 0.65f);
        colors.pressedColor = new Color(0.07f, 0.18f, 0.32f);
        colors.selectedColor = colors.highlightedColor;
        button.colors = colors;

        CreateText(
            obj.transform,
            label,
            28,
            Vector2.zero,
            new Vector2(width - 20f, height - 10f),
            Color.white,
            FontStyles.Bold
        );

        return button;
    }

    private void CreateMainPanel()
    {
        mainPanel = CreatePanel(
            "MainPanel",
            new Color(0.035f, 0.055f, 0.085f, 0.97f)
        );

        CreateText(
            mainPanel.transform,
            "ВЫЖИВИ НА 2С1",
            76,
            new Vector2(0, 300),
            new Vector2(1100, 110),
            Color.white,
            FontStyles.Bold
        );

        CreateText(
            mainPanel.transform,
            "Пункт выдачи заказов. Обычная смена? Не сегодня.",
            25,
            new Vector2(0, 235),
            new Vector2(1100, 55),
            new Color(0.7f, 0.82f, 0.94f)
        );

        CreateButton(mainPanel.transform, "НОВАЯ ИГРА",
            new Vector2(0, 95), () => OpenSlots(true));

        CreateButton(mainPanel.transform, "ПРОДОЛЖИТЬ",
            new Vector2(0, 0), ContinueGame);

        CreateButton(mainPanel.transform, "ЗАГРУЗИТЬ ИГРУ",
            new Vector2(0, -95), () => OpenSlots(false));

        CreateButton(mainPanel.transform, "НАСТРОЙКИ",
            new Vector2(0, -190), ShowSettings);

        CreateButton(mainPanel.transform, "ВЫХОД",
            new Vector2(0, -285), ExitGame);

        CreateText(
            mainPanel.transform,
            "Версия игры",
            17,
            new Vector2(0, -475),
            new Vector2(300, 35),
            new Color(0.55f, 0.6f, 0.68f)
        );
    }

    private void CreateSlotsPanel()
    {
        slotsPanel = CreatePanel(
            "SlotsPanel",
            new Color(0.035f, 0.055f, 0.085f, 0.98f)
        );

        CreateText(
            slotsPanel.transform,
            "ВЫБОР СОХРАНЕНИЯ",
            48,
            new Vector2(0, 350),
            new Vector2(900, 80),
            Color.white,
            FontStyles.Bold
        );

        for (int i = 1; i <= SaveSystem.MaxSlots; i++)
        {
            int slot = i;

            CreateButton(
                slotsPanel.transform,
                "СЛОТ " + slot,
                new Vector2(0, 180 - (i - 1) * 125),
                () => SelectSlot(slot),
                600,
                95
            );
        }

        CreateButton(
            slotsPanel.transform,
            "НАЗАД",
            new Vector2(0, -300),
            ShowMainPanel,
            300,
            65
        );

        statusText = CreateText(
            slotsPanel.transform,
            "",
            20,
            new Vector2(0, -390),
            new Vector2(900, 60),
            Color.white
        );
    }

    private void CreateSettingsPanel()
    {
        settingsPanel = CreatePanel(
            "SettingsPanel",
            new Color(0.035f, 0.055f, 0.085f, 0.98f)
        );

        CreateText(
            settingsPanel.transform,
            "НАСТРОЙКИ",
            55,
            new Vector2(0, 260),
            new Vector2(800, 90),
            Color.white,
            FontStyles.Bold
        );

        CreateText(
            settingsPanel.transform,
            "Громкость",
            30,
            new Vector2(0, 100),
            new Vector2(500, 50),
            Color.white
        );

        GameObject sliderObject = new GameObject("VolumeSlider");
        sliderObject.transform.SetParent(settingsPanel.transform, false);

        RectTransform sliderRect = sliderObject.AddComponent<RectTransform>();
        sliderRect.anchorMin = new Vector2(0.5f, 0.5f);
        sliderRect.anchorMax = new Vector2(0.5f, 0.5f);
        sliderRect.anchoredPosition = new Vector2(0, 20);
        sliderRect.sizeDelta = new Vector2(500, 30);

        volumeSlider = sliderObject.AddComponent<Slider>();
        volumeSlider.minValue = 0f;
        volumeSlider.maxValue = 1f;
        volumeSlider.value = AudioListener.volume;
        volumeSlider.onValueChanged.AddListener(
            value => AudioListener.volume = value
        );

        Image background = sliderObject.AddComponent<Image>();
        background.color = new Color(0.2f, 0.25f, 0.32f);

        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderObject.transform, false);

        RectTransform fillRect = fillArea.AddComponent<RectTransform>();
        fillRect.anchorMin = new Vector2(0, 0.25f);
        fillRect.anchorMax = new Vector2(1, 0.75f);
        fillRect.offsetMin = new Vector2(5, 0);
        fillRect.offsetMax = new Vector2(-5, 0);

        GameObject fill = new GameObject("Fill");
        fill.transform.SetParent(fillArea.transform, false);

        RectTransform fillImageRect = fill.AddComponent<RectTransform>();
        fillImageRect.sizeDelta = Vector2.zero;

        Image fillImage = fill.AddComponent<Image>();
        fillImage.color = new Color(0.2f, 0.65f, 0.95f);

        volumeSlider.fillRect = fillImageRect;

        CreateButton(
            settingsPanel.transform,
            "НАЗАД",
            new Vector2(0, -200),
            ShowMainPanel,
            300,
            70
        );
    }

    private void CreateConfirmPanel()
    {
        confirmPanel = CreatePanel(
            "ConfirmPanel",
            new Color(0.035f, 0.055f, 0.085f, 0.99f)
        );

        CreateText(
            confirmPanel.transform,
            "В ЭТОМ СЛОТЕ УЖЕ ЕСТЬ СОХРАНЕНИЕ",
            34,
            new Vector2(0, 120),
            new Vector2(1000, 100),
            Color.white,
            FontStyles.Bold
        );

        CreateText(
            confirmPanel.transform,
            "Начало новой игры заменит выбранное сохранение при первой записи.",
            23,
            new Vector2(0, 35),
            new Vector2(1000, 80),
            new Color(0.8f, 0.83f, 0.88f)
        );

        CreateButton(
            confirmPanel.transform,
            "НАЧАТЬ НОВУЮ ИГРУ",
            new Vector2(0, -75),
            StartSelectedNewGame,
            500
        );

        CreateButton(
            confirmPanel.transform,
            "ОТМЕНА",
            new Vector2(0, -170),
            () => OpenSlots(true),
            300,
            65
        );
    }

    private void HideAllPanels()
    {
        mainPanel.SetActive(false);
        slotsPanel.SetActive(false);
        settingsPanel.SetActive(false);
        confirmPanel.SetActive(false);
    }

    private void ShowMainPanel()
    {
        HideAllPanels();
        mainPanel.SetActive(true);
    }

    private void OpenSlots(bool newGame)
    {
        selectingNewGame = newGame;

        HideAllPanels();
        slotsPanel.SetActive(true);

        statusText.text = newGame
            ? "Выбери слот для новой игры."
            : "Выбери сохранение для загрузки.";

        RefreshSlotButtons();
    }

    private void RefreshSlotButtons()
    {
        Button[] buttons = slotsPanel.GetComponentsInChildren<Button>();

        int slotIndex = 0;

        foreach (Button button in buttons)
        {
            if (slotIndex >= SaveSystem.MaxSlots)
                break;

            SaveSlotInfo info = SaveSystem.GetSlotInfo(slotIndex + 1);

            button.interactable = selectingNewGame || info.hasSave;

            TextMeshProUGUI label =
                button.GetComponentInChildren<TextMeshProUGUI>();

            if (label != null)
            {
                if (info.hasSave)
                {
                    label.text =
                        $"СЛОТ {info.slotNumber}  |  {info.saveDate}\n" +
                        $"{info.gameHour:00}:{info.gameMinute:00}  |  " +
                        $"{info.balance:N0} ₽";
                }
                else
                {
                    label.text = $"СЛОТ {info.slotNumber}  |  ПУСТО";
                }
            }

            slotIndex++;
        }
    }

    private void SelectSlot(int slot)
    {
        selectedSlot = slot;

        if (!selectingNewGame)
        {
            if (!SaveSystem.HasSave(slot))
            {
                statusText.text = "В этом слоте нет сохранения.";
                return;
            }

            StartLoading(slot);
            return;
        }

        if (SaveSystem.HasSave(slot))
        {
            HideAllPanels();
            confirmPanel.SetActive(true);
        }
        else
        {
            StartNewGame(slot);
        }
    }

    private void StartSelectedNewGame()
    {
        StartNewGame(selectedSlot);
    }

    private void StartNewGame(int slot)
    {
        PlayerPrefs.SetInt(LastSaveKey, slot);
        PlayerPrefs.Save();

        pendingLoad = false;
        pendingSlot = slot;

        LoadMainScene();
    }

    private void ContinueGame()
    {
        int slot = PlayerPrefs.GetInt(LastSaveKey, 0);

        if (slot >= 1 && slot <= SaveSystem.MaxSlots &&
            SaveSystem.HasSave(slot))
        {
            StartLoading(slot);
            return;
        }

        int newestSlot = FindNewestSave();

        if (newestSlot == 0)
        {
            OpenSlots(false);
            return;
        }

        StartLoading(newestSlot);
    }

    private int FindNewestSave()
    {
        int result = 0;
        DateTime newestDate = DateTime.MinValue;

        for (int i = 1; i <= SaveSystem.MaxSlots; i++)
        {
            SaveSlotInfo info = SaveSystem.GetSlotInfo(i);

            if (!info.hasSave)
                continue;

            if (DateTime.TryParseExact(
                info.saveDate,
                "dd.MM.yyyy HH:mm",
                null,
                System.Globalization.DateTimeStyles.None,
                out DateTime date))
            {
                if (date > newestDate)
                {
                    newestDate = date;
                    result = i;
                }
            }
        }

        return result;
    }

    private void StartLoading(int slot)
    {
        pendingLoad = true;
        pendingSlot = slot;

        PlayerPrefs.SetInt(LastSaveKey, slot);
        PlayerPrefs.Save();

        LoadMainScene();
    }

    private void LoadMainScene()
    {
        Time.timeScale = 1f;

        canvas.gameObject.SetActive(false);
        SceneManager.LoadScene(MainSceneName);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == MainMenuSceneName)
        {
            Time.timeScale = 1f;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            canvas.gameObject.SetActive(true);
            ShowMainPanel();

            return;
        }

        if (scene.name != MainSceneName)
            return;

        StartCoroutine(FinishLoading());
    }

    private IEnumerator FinishLoading()
    {
        yield return null;
        yield return new WaitForEndOfFrame();

        SaveManager saveManager =
            FindAnyObjectByType<SaveManager>();

        if (saveManager == null)
        {
            Debug.LogError(
                "MainMenuController: в MainScene не найден SaveManager."
            );

            yield break;
        }

        saveManager.selectedSlot = pendingSlot;

        if (pendingLoad)
        {
            bool success = saveManager.LoadCoreState(pendingSlot);

            if (!success)
            {
                Debug.LogError(
                    $"Не удалось загрузить слот {pendingSlot}."
                );
            }
        }

        pendingLoad = false;
    }

    private void ShowSettings()
    {
        HideAllPanels();
        settingsPanel.SetActive(true);
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SceneManager.LoadScene(MainMenuSceneName);
    }

    private void ExitGame()
    {
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}


using TMPro;
using UnityEngine;

public class VerityTutorial : MonoBehaviour
{
    private enum Step
    {
        PickUpContainer,
        EmptyContainer,
        UnpackAllContainers,
        ScanFirstProduct,
        ServeCustomer,
        ReturnAllBoxes
    }

    [Header("References")]
    [SerializeField] private ShiftCounterManager shiftCounterManager;
    [SerializeField] private SaveManager saveManager;
    [SerializeField] private PlayerInteractor playerInteractor;
    [SerializeField] private ProductScanningManager scanningManager;
    [SerializeField] private DeliveryTruckManager deliveryTruckManager;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private RectTransform hintPanel;
    [SerializeField] private TextMeshProUGUI hintText;

    [Header("Position above Verity")]
    [SerializeField]
    private Vector3 worldOffset =
        new Vector3(0f, 1.65f, 0f);

    [Header("First day messages")]
    [TextArea(2, 4)]
    [SerializeField]
    private string[] dayMessages =
    {
        "Подойди к тарнику и нажми E, чтобы взять его.",
        "Держишь тарник. Нажми U, чтобы высыпать товары.",
        "Продолжай разбирать поставку, пока не опустеют все тарники.",
        "Наведи прицел на товар и нажми ЛКМ, чтобы отсканировать его.",
        "Клиент ждёт товар. Возьми нужный товар и нажми G, глядя на клиента.",
        "Пустые тарники нужно вернуть в кузов. Перенеси все коробки обратно."
    };

    [Header("First night messages")]
    [TextArea(2, 4)]
    [SerializeField]
    private string[] nightMessages =
    {
        "Ночная смена началась. Подойди к тарнику и нажми E, чтобы взять его.",
        "Нажми U, чтобы высыпать товары из тарника.",
        "Разгрузи все тарники, пока поставка не закончилась.",
        "Наведи прицел на товар и нажми ЛКМ, чтобы отсканировать его.",
        "Возьми отсканированный товар и нажми G, глядя на ожидающего клиента.",
        "Верни все пустые коробки обратно в кузов."
    };

    private readonly Step[] steps =
    {
        Step.PickUpContainer,
        Step.EmptyContainer,
        Step.UnpackAllContainers,
        Step.ScanFirstProduct,
        Step.ServeCustomer,
        Step.ReturnAllBoxes
    };

    private bool dayCompleted;
    private bool nightCompleted;
    private bool dayStarted;
    private bool nightStarted;

    private bool active;
    private bool nightTutorial;
    private bool actionReceived;
    private bool boxesReturned;

    private int dayStep;
    private int nightStep;

    private bool subscribed;

    private int CurrentStep
    {
        get => nightTutorial ? nightStep : dayStep;
        set
        {
            if (nightTutorial)
                nightStep = value;
            else
                dayStep = value;
        }
    }

    private string[] CurrentMessages =>
        nightTutorial ? nightMessages : dayMessages;

    private void Awake()
    {
        if (hintPanel != null)
            hintPanel.gameObject.SetActive(false);
    }

    private void Start()
    {
        if (!ValidateReferences())
        {
            enabled = false;
            return;
        }

        Subscribe();
        ResumeCurrentShiftIfNeeded();
    }

    private void OnDestroy()
    {
        Unsubscribe();
    }

    private void Update()
    {
        if (!active)
            return;

        UpdateHintPosition();

        if (CurrentStep >= steps.Length)
        {
            FinishTutorial();
            return;
        }

        if (IsCurrentStepComplete())
            AdvanceStep();
    }

    private bool ValidateReferences()
    {
        if (shiftCounterManager == null ||
            saveManager == null ||
            playerInteractor == null ||
            scanningManager == null ||
            deliveryTruckManager == null ||
            playerCamera == null ||
            hintPanel == null ||
            hintText == null)
        {
            Debug.LogError(
                "VerityTutorial: назначь ShiftCounterManager, " +
                "SaveManager, PlayerInteractor, ProductScanningManager, " +
                "DeliveryTruckManager, Player Camera, Hint Panel и Hint Text."
            );

            return false;
        }

        return true;
    }

    private void Subscribe()
    {
        if (subscribed)
            return;

        shiftCounterManager.OnShiftStarted += OnShiftStarted;

        playerInteractor.OnItemPickedUp += OnItemPickedUp;
        playerInteractor.OnContainerSpilled += OnContainerSpilled;
        playerInteractor.OnCustomerServed += OnCustomerServed;

        scanningManager.OnFirstProductScanned += OnFirstProductScanned;

        TruckDeliveryItem.OnAnyItemReturned += OnAnyItemReturned;

        subscribed = true;
    }

    private void Unsubscribe()
    {
        if (!subscribed)
            return;

        if (shiftCounterManager != null)
            shiftCounterManager.OnShiftStarted -= OnShiftStarted;

        if (playerInteractor != null)
        {
            playerInteractor.OnItemPickedUp -= OnItemPickedUp;
            playerInteractor.OnContainerSpilled -= OnContainerSpilled;
            playerInteractor.OnCustomerServed -= OnCustomerServed;
        }

        if (scanningManager != null)
            scanningManager.OnFirstProductScanned -= OnFirstProductScanned;

        TruckDeliveryItem.OnAnyItemReturned -= OnAnyItemReturned;

        subscribed = false;
    }

    private void OnShiftStarted(bool night)
    {
        if (night)
        {
            if (shiftCounterManager.NightShiftCount == 1 &&
                !nightCompleted)
            {
                StartTutorial(true);
            }
        }
        else if (shiftCounterManager.DayShiftCount == 1 &&
                 !dayCompleted)
        {
            StartTutorial(false);
        }
    }

    private void ResumeCurrentShiftIfNeeded()
    {
        if (shiftCounterManager.IsNightShift &&
            shiftCounterManager.NightShiftCount == 1 &&
            nightStarted &&
            !nightCompleted)
        {
            StartTutorial(true);
        }
        else if (!shiftCounterManager.IsNightShift &&
                 shiftCounterManager.DayShiftCount == 1 &&
                 dayStarted &&
                 !dayCompleted)
        {
            StartTutorial(false);
        }
    }

    private void StartTutorial(bool night)
    {
        nightTutorial = night;
        active = true;

        actionReceived = false;
        boxesReturned = false;

        if (night)
            nightStarted = true;
        else
            dayStarted = true;

        CurrentStep = Mathf.Clamp(
            CurrentStep,
            0,
            steps.Length
        );

        hintPanel.gameObject.SetActive(true);

        ShowCurrentMessage();

        Debug.Log(night
            ? "Верити: обучение первой ночной смены запущено."
            : "Верити: обучение первой дневной смены запущено.");
    }

    private void ShowCurrentMessage()
    {
        if (CurrentStep >= steps.Length)
        {
            FinishTutorial();
            return;
        }

        hintText.text = CurrentStep < CurrentMessages.Length
            ? CurrentMessages[CurrentStep]
            : "Выполни действие, показанное в подсказке.";
    }

    private bool IsCurrentStepComplete()
    {
        switch (steps[CurrentStep])
        {
            case Step.PickUpContainer:
                return actionReceived ||
                    (playerInteractor.HeldItem != null &&
                     playerInteractor.HeldItem.GetComponent<ContainerContents>() != null);

            case Step.EmptyContainer:
                if (actionReceived)
                    return true;

                ContainerContents container =
                    playerInteractor.HeldItem != null
                        ? playerInteractor.HeldItem.GetComponent<ContainerContents>()
                        : null;

                return container != null && container.IsEmpty;

            case Step.UnpackAllContainers:
                return deliveryTruckManager.DeliveryActive &&
                    deliveryTruckManager.TotalItems > 0 &&
                    deliveryTruckManager.UnpackedCount >=
                    deliveryTruckManager.TotalItems;

            case Step.ScanFirstProduct:
                return actionReceived ||
                    scanningManager.HasScannedAnyProduct;

            case Step.ServeCustomer:
                return actionReceived;

            case Step.ReturnAllBoxes:
                return boxesReturned;
        }

        return false;
    }

    private void OnItemPickedUp()
    {
        if (active &&
            CurrentStep < steps.Length &&
            steps[CurrentStep] == Step.PickUpContainer)
        {
            actionReceived = true;
        }
    }

    private void OnContainerSpilled()
    {
        if (active &&
            CurrentStep < steps.Length &&
            steps[CurrentStep] == Step.EmptyContainer)
        {
            actionReceived = true;
        }
    }

    private void OnFirstProductScanned()
    {
        if (active &&
            CurrentStep < steps.Length &&
            steps[CurrentStep] == Step.ScanFirstProduct)
        {
            actionReceived = true;
        }
    }

    private void OnCustomerServed()
    {
        if (active &&
            CurrentStep < steps.Length &&
            steps[CurrentStep] == Step.ServeCustomer)
        {
            actionReceived = true;
        }
    }

    private void OnAnyItemReturned()
    {
        if (active &&
            deliveryTruckManager.TotalItems > 0 &&
            deliveryTruckManager.ReturnedCount >=
            deliveryTruckManager.TotalItems)
        {
            boxesReturned = true;
        }
    }

    private void AdvanceStep()
    {
        CurrentStep++;

        actionReceived = false;

        if (CurrentStep >= steps.Length)
        {
            FinishTutorial();
            return;
        }

        ShowCurrentMessage();
    }

    private void FinishTutorial()
    {
        active = false;
        actionReceived = false;

        if (nightTutorial)
            nightCompleted = true;
        else
            dayCompleted = true;

        if (hintPanel != null)
            hintPanel.gameObject.SetActive(false);

        Debug.Log(nightTutorial
            ? "Обучение первой ночной смены завершено."
            : "Обучение первой дневной смены завершено.");
    }

    private void UpdateHintPosition()
    {
        Vector3 screenPosition =
            playerCamera.WorldToScreenPoint(
                transform.position + worldOffset
            );

        bool inFrontOfCamera = screenPosition.z > 0f;

        if (hintPanel.gameObject.activeSelf != inFrontOfCamera)
            hintPanel.gameObject.SetActive(inFrontOfCamera);

        if (inFrontOfCamera)
            hintPanel.position = screenPosition;
    }

    public void CaptureSaveData(SaveData data)
    {
        if (data == null)
            return;

        data.firstDayTutorialCompleted = dayCompleted;
        data.firstNightTutorialCompleted = nightCompleted;

        data.firstDayTutorialStarted = dayStarted;
        data.firstNightTutorialStarted = nightStarted;

        data.firstDayTutorialStep = dayStep;
        data.firstNightTutorialStep = nightStep;
    }

    public void RestoreSaveData(SaveData data)
    {
        if (data == null)
            return;

        dayCompleted = data.firstDayTutorialCompleted;
        nightCompleted = data.firstNightTutorialCompleted;

        dayStarted = data.firstDayTutorialStarted;
        nightStarted = data.firstNightTutorialStarted;

        dayStep = Mathf.Clamp(
            data.firstDayTutorialStep,
            0,
            steps.Length
        );

        nightStep = Mathf.Clamp(
            data.firstNightTutorialStep,
            0,
            steps.Length
        );

        active = false;

        if (hintPanel != null)
            hintPanel.gameObject.SetActive(false);

        ResumeCurrentShiftIfNeeded();
    }
}

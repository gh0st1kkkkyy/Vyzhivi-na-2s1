
using UnityEngine;
using UnityEngine.AI;

public class CustomerManager : MonoBehaviour
{
    [Header("References")]
    public GameClock gameClock;
    public ProductScanningManager scanningManager;
    public ShiftCounterManager shiftCounterManager;
    public EconomyManager economyManager;

    public Transform customerSpawnPoint;
    public Transform customerCounterPoint;

    [Header("Spawn Settings")]
    public int minSpawnInterval = 5;
    public int maxSpawnInterval = 20;
    public float navMeshSearchRadius = 3f;

    [Header("Customer Settings")]
    public int customerWaitMinutes = 5;

    [Header("Customer Money Settings")]
    [Range(0, 100)]
    public int tipChancePercent = 10;

    public int tipAmount = 100;
    public int unservedCustomerPenalty = 500;

    private int minutesUntilSpawn;

    private bool waitingForFirstScan = true;
    private bool spawnTimerActive;
    private bool isNightShift;

    private CustomerMovement activeCustomer;
    private int activeCustomerType;

    private int customerAgentTypeID = -1;

    private void Start()
    {
        if (gameClock == null ||
            scanningManager == null ||
            shiftCounterManager == null ||
            economyManager == null ||
            customerSpawnPoint == null ||
            customerCounterPoint == null)
        {
            Debug.LogError(
                "CustomerManager: не назначены все ссылки в Inspector!"
            );

            enabled = false;
            return;
        }

        FindCustomerAgentType();

        if (customerAgentTypeID == -1)
        {
            Debug.LogError(
                "CustomerManager: не найден тип NavMesh Agent Customer!"
            );

            enabled = false;
            return;
        }

        gameClock.OnMinuteChanged += OnGameMinuteChanged;
        scanningManager.OnFirstProductScanned += OnFirstProductScanned;
        shiftCounterManager.OnShiftStarted += OnShiftStarted;

        isNightShift = shiftCounterManager.IsNightShift;

        waitingForFirstScan = true;
        spawnTimerActive = false;

        Debug.Log(
            "CustomerManager: ожидание первого сканирования."
        );
    }

    private void FindCustomerAgentType()
    {
        customerAgentTypeID = -1;

        for (int i = 0; i < NavMesh.GetSettingsCount(); i++)
        {
            NavMeshBuildSettings settings =
                NavMesh.GetSettingsByIndex(i);

            if (NavMesh.GetSettingsNameFromID(
                settings.agentTypeID) == "Customer")
            {
                customerAgentTypeID = settings.agentTypeID;
                break;
            }
        }
    }

    private void OnDestroy()
    {
        if (gameClock != null)
            gameClock.OnMinuteChanged -= OnGameMinuteChanged;

        if (scanningManager != null)
            scanningManager.OnFirstProductScanned -= OnFirstProductScanned;

        if (shiftCounterManager != null)
            shiftCounterManager.OnShiftStarted -= OnShiftStarted;
    }

    private void OnShiftStarted(bool night)
    {
        isNightShift = night;

        spawnTimerActive = false;
        waitingForFirstScan = true;
        minutesUntilSpawn = 0;

        if (scanningManager != null)
            scanningManager.ResetFirstScanForNewShift();

        if (activeCustomer != null)
            activeCustomer.BeginReturn();

        Debug.Log(
            night
                ? "Новая ночная смена. Ожидание первого сканирования."
                : "Новая дневная смена. Ожидание первого сканирования."
        );
    }

    private void OnFirstProductScanned()
    {
        if (!waitingForFirstScan)
            return;

        waitingForFirstScan = false;

        ScheduleNextCustomer();

        Debug.Log(
            $"Первый клиент появится через {minutesUntilSpawn} игровых минут."
        );
    }

    private void OnGameMinuteChanged(int hour, int minute)
    {
        if (waitingForFirstScan || !spawnTimerActive)
            return;

        if (minutesUntilSpawn > 0)
            minutesUntilSpawn--;

        if (minutesUntilSpawn > 0)
            return;

        if (activeCustomer != null)
        {
            minutesUntilSpawn = 1;
            return;
        }

        Debug.Log(
            "CustomerManager: время появления клиента наступило."
        );

        SpawnCustomer();
    }

    private void ScheduleNextCustomer()
    {
        int min = Mathf.Max(1, minSpawnInterval);
        int max = Mathf.Max(min, maxSpawnInterval);

        minutesUntilSpawn = Random.Range(min, max + 1);
        spawnTimerActive = true;

        Debug.Log(
            $"CustomerManager: следующий клиент через {minutesUntilSpawn} минут."
        );
    }

    private void SpawnCustomer()
    {
        if (activeCustomer != null)
            return;

        if (!scanningManager.TryGetRandomAvailableSlot(
            out int requestedSlot))
        {
            Debug.LogWarning(
                "CustomerManager: нет доступных отсканированных товаров."
            );

            minutesUntilSpawn = 1;
            spawnTimerActive = true;
            return;
        }

        if (!NavMesh.SamplePosition(
            customerSpawnPoint.position,
            out NavMeshHit spawnHit,
            navMeshSearchRadius,
            NavMesh.AllAreas))
        {
            Debug.LogWarning(
                "CustomerManager: не найдена NavMesh-точка рядом со спавном."
            );

            minutesUntilSpawn = 1;
            spawnTimerActive = true;
            return;
        }

        GameObject customer = new GameObject("Customer");

        customer.SetActive(false);

        customer.transform.position = spawnHit.position;
        customer.transform.rotation = customerSpawnPoint.rotation;

        NavMeshAgent agent =
            customer.AddComponent<NavMeshAgent>();

        agent.agentTypeID = customerAgentTypeID;

        CustomerGenerator generator =
            customer.AddComponent<CustomerGenerator>();

        int type = Random.Range(0, 10);
        activeCustomerType = type;

        generator.Generate(type, isNightShift);

        CustomerMovement movement =
            customer.AddComponent<CustomerMovement>();

        customer.SetActive(true);

        movement.Initialize(
            this,
            gameClock,
            customerSpawnPoint,
            customerCounterPoint,
            generator.VisualRoot,
            customerWaitMinutes,
            requestedSlot
        );

        if (!movement.IsInitialized)
        {
            Debug.LogError(
                "CustomerManager: не удалось инициализировать клиента."
            );

            Destroy(customer);

            minutesUntilSpawn = 1;
            spawnTimerActive = true;
            return;
        }

        activeCustomer = movement;
        spawnTimerActive = false;

        Debug.Log(
            $"Появился {(isNightShift ? "ночной" : "дневной")} " +
            $"клиент: {CustomerGenerator.GetCustomerName(type)}. " +
            $"Требует товар №{requestedSlot}."
        );
    }

    public SavedCustomer CaptureState()
    {
        SavedCustomer saved = new SavedCustomer
        {
            exists = activeCustomer != null,
            minutesUntilSpawn = minutesUntilSpawn,
            customerType = activeCustomerType,
            isNightShift = isNightShift,
            waitingForFirstScan = waitingForFirstScan,
            spawnTimerActive = spawnTimerActive
        };

        if (activeCustomer != null)
            activeCustomer.CaptureState(saved);

        return saved;
    }

    public bool RestoreState(SavedCustomer saved)
    {
        if (saved == null)
            return false;

        if (activeCustomer != null)
        {
            Destroy(activeCustomer.gameObject);
            activeCustomer = null;
        }

        minutesUntilSpawn = Mathf.Max(
            0,
            saved.minutesUntilSpawn
        );

        waitingForFirstScan = saved.waitingForFirstScan;
        spawnTimerActive = saved.spawnTimerActive;
        isNightShift = saved.isNightShift;

        activeCustomerType = Mathf.Clamp(
            saved.customerType,
            0,
            9
        );

        if (!saved.exists)
            return true;

        if (saved.position == null ||
            saved.position.Length < 3 ||
            saved.rotation == null ||
            saved.rotation.Length < 4)
        {
            Debug.LogError(
                "CustomerManager: повреждены координаты сохранённого клиента."
            );

            return false;
        }

        Vector3 savedPosition = new Vector3(
            saved.position[0],
            saved.position[1],
            saved.position[2]
        );

        if (!NavMesh.SamplePosition(
            savedPosition,
            out NavMeshHit hit,
            navMeshSearchRadius,
            NavMesh.AllAreas))
        {
            Debug.LogError(
                "CustomerManager: рядом с сохранённой позицией клиента нет NavMesh."
            );

            return false;
        }

        GameObject customer =
            new GameObject("Customer_Restored");

        customer.SetActive(false);

        customer.transform.SetPositionAndRotation(
            hit.position,
            new Quaternion(
                saved.rotation[0],
                saved.rotation[1],
                saved.rotation[2],
                saved.rotation[3]
            )
        );

        NavMeshAgent agent =
            customer.AddComponent<NavMeshAgent>();

        agent.agentTypeID = customerAgentTypeID;

        CustomerGenerator generator =
            customer.AddComponent<CustomerGenerator>();

        generator.Generate(
            activeCustomerType,
            isNightShift
        );

        CustomerMovement movement =
            customer.AddComponent<CustomerMovement>();

        customer.SetActive(true);

        movement.Initialize(
            this,
            gameClock,
            customerSpawnPoint,
            customerCounterPoint,
            generator.VisualRoot,
            customerWaitMinutes,
            saved.requestedSlotNumber
        );

        if (!movement.IsInitialized)
        {
            Destroy(customer);
            return false;
        }

        movement.RestoreState(saved);

        activeCustomer = movement;
        spawnTimerActive = false;

        Debug.Log(
            $"CustomerManager: восстановлен клиент " +
            $"{CustomerGenerator.GetCustomerName(activeCustomerType)}."
        );

        return true;
    }

    public bool TryCompleteOrder(
        int requestedSlot,
        ProductLabel product)
    {
        if (product == null || !product.IsLabeled)
            return false;

        if (product.SlotNumber != requestedSlot)
        {
            Debug.Log(
                $"Неверный товар! Клиент ожидает №{requestedSlot}, " +
                $"а у тебя №{product.SlotNumber}."
            );

            return false;
        }

        bool orderCompleted =
            scanningManager.ConsumeAvailableSlot(requestedSlot);

        if (!orderCompleted)
            return false;

        GiveTipIfLucky();

        return true;
    }

    private void GiveTipIfLucky()
    {
        int chance = Mathf.Clamp(tipChancePercent, 0, 100);

        if (Random.Range(0, 100) >= chance)
            return;

        if (tipAmount <= 0)
            return;

        economyManager.AddMoney(
            tipAmount,
            "Чаевые от клиента"
        );

        Debug.Log(
            $"Клиент оставил чаевые: +{tipAmount} ₽!"
        );
    }

    public void RegisterUnservedCustomer()
    {
        if (unservedCustomerPenalty <= 0)
            return;

        economyManager.RemoveMoney(
            unservedCustomerPenalty,
            "Клиент не дождался обслуживания"
        );

        Debug.Log(
            $"Клиент не обслужен. Штраф: {unservedCustomerPenalty} ₽."
        );
    }

    public void ReleaseCustomer(CustomerMovement customer)
    {
        if (customer == null || customer != activeCustomer)
            return;

        activeCustomer = null;

        if (!waitingForFirstScan)
            ScheduleNextCustomer();

        Debug.Log(
            "CustomerManager: клиент вернулся на точку появления."
        );
    }
}

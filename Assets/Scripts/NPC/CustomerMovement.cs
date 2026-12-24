
using UnityEngine;
using UnityEngine.AI;
using TMPro;

[RequireComponent(typeof(NavMeshAgent))]
public class CustomerMovement : MonoBehaviour
{
    public enum CustomerState
    {
        GoingToCounter,
        Waiting,
        Returning
    }

    [Header("Movement")]
    public float stoppingDistance = 0.65f;
    public float rotationSpeed = 8f;

    [Header("Animation")]
    public float bobHeight = 0.06f;
    public float bobSpeed = 5f;
    public float walkTilt = 5f;

    [Header("Order Label")]
    public float labelHeight = 2.0f;
    public float labelFontSize = 4f;

    private NavMeshAgent agent;
    private CustomerState state;

    private Transform spawnPoint;
    private Transform counterPoint;
    private Transform visualRoot;

    private CustomerManager manager;
    private GameClock gameClock;

    private TextMeshPro orderLabel;

    private int requestedSlotNumber;
    private int waitMinutes = 5;
    private int waitStartHour;
    private int waitStartMinute;

    private float bobTimer;
    private float baseY;

    private bool initialized;
    private bool returned;

    public CustomerState State => state;
    public int RequestedSlotNumber => requestedSlotNumber;
    public bool IsInitialized => initialized;
    public int WaitStartHour => waitStartHour;
    public int WaitStartMinute => waitStartMinute;

    public void Initialize(
        CustomerManager customerManager,
        GameClock clock,
        Transform spawn,
        Transform counter,
        Transform visual,
        int waitingTime,
        int requestedSlot)
    {
        manager = customerManager;
        gameClock = clock;
        spawnPoint = spawn;
        counterPoint = counter;
        visualRoot = visual;
        waitMinutes = waitingTime;
        requestedSlotNumber = requestedSlot;

        agent = GetComponent<NavMeshAgent>();

        agent.speed = 1.7f;
        agent.acceleration = 5f;
        agent.angularSpeed = 360f;
        agent.stoppingDistance = stoppingDistance;
        agent.autoBraking = true;
        agent.obstacleAvoidanceType =
            ObstacleAvoidanceType.HighQualityObstacleAvoidance;

        agent.radius = 0.3f;
        agent.height = 1.5f;

        if (visualRoot != null)
            baseY = visualRoot.localPosition.y;

        if (!agent.isOnNavMesh)
        {
            Debug.LogError("Клиент появился вне NavMesh!");
            return;
        }

        CreateOrderLabel();

        state = CustomerState.GoingToCounter;
        agent.SetDestination(counterPoint.position);

        initialized = true;
    }

    private void CreateOrderLabel()
    {
        GameObject labelObject =
            new GameObject("CustomerOrderLabel");

        labelObject.transform.SetParent(transform, false);
        labelObject.transform.localPosition =
            new Vector3(0f, labelHeight, 0f);

        orderLabel = labelObject.AddComponent<TextMeshPro>();

        orderLabel.text = $"№{requestedSlotNumber}";
        orderLabel.fontSize = labelFontSize;
        orderLabel.alignment = TextAlignmentOptions.Center;
        orderLabel.color = Color.black;
        orderLabel.fontStyle = FontStyles.Bold;
        orderLabel.enableAutoSizing = false;
        orderLabel.textWrappingMode = TextWrappingModes.NoWrap;

        orderLabel.outlineWidth = 0.15f;
        orderLabel.outlineColor = Color.white;
    }

    private void Update()
    {
        if (!initialized || returned)
            return;

        UpdateMovementAnimation();
        UpdateOrderLabel();

        switch (state)
        {
            case CustomerState.GoingToCounter:
                UpdateGoingToCounter();
                break;

            case CustomerState.Waiting:
                UpdateWaiting();
                break;

            case CustomerState.Returning:
                UpdateReturning();
                break;
        }
    }

    private void UpdateOrderLabel()
    {
        if (orderLabel == null)
            return;

        Camera playerCamera = Camera.main;

        if (playerCamera == null)
            return;

        Vector3 direction =
            orderLabel.transform.position -
            playerCamera.transform.position;

        if (direction.sqrMagnitude > 0.001f)
        {
            orderLabel.transform.rotation =
                Quaternion.LookRotation(direction);
        }
    }

    private void UpdateGoingToCounter()
    {
        if (agent.pathPending)
            return;

        if (agent.pathStatus == NavMeshPathStatus.PathInvalid)
        {
            Debug.LogWarning(
                "Клиент не может найти путь к стойке!"
            );

            BeginReturn();
            return;
        }

        if (agent.remainingDistance <=
            agent.stoppingDistance + 0.05f)
        {
            agent.isStopped = true;
            state = CustomerState.Waiting;

            waitStartHour = gameClock.CurrentHour;
            waitStartMinute = gameClock.CurrentMinute;

            Debug.Log(
                $"Клиент подошёл к стойке. " +
                $"Ожидает товар №{requestedSlotNumber}."
            );
        }
    }

    private void UpdateWaiting()
    {
        RotateTowards(counterPoint.position);

        int elapsed = GetElapsedMinutes(
            waitStartHour,
            waitStartMinute,
            gameClock.CurrentHour,
            gameClock.CurrentMinute
        );

        if (elapsed >= waitMinutes)
        {
            Debug.Log(
                "Клиент не дождался обслуживания и уходит."
            );

            manager.RegisterUnservedCustomer();
            BeginReturn();
        }
    }

    private void UpdateReturning()
    {
        if (agent.pathPending)
            return;

        if (agent.pathStatus == NavMeshPathStatus.PathInvalid)
        {
            Debug.LogWarning(
                "Клиент не может вернуться к точке появления!"
            );

            return;
        }

        if (agent.remainingDistance <=
            agent.stoppingDistance + 0.05f)
        {
            returned = true;

            manager.ReleaseCustomer(this);
            Destroy(gameObject);
        }
    }

    public void RestoreState(SavedCustomer saved)
    {
        if (saved == null ||
            !initialized ||
            agent == null ||
            !agent.isOnNavMesh)
        {
            return;
        }

        requestedSlotNumber = saved.requestedSlotNumber;
        waitStartHour = saved.waitStartHour;
        waitStartMinute = saved.waitStartMinute;

        state = (CustomerState)Mathf.Clamp(
            saved.state,
            0,
            2
        );

        if (orderLabel != null)
        {
            orderLabel.text = $"№{requestedSlotNumber}";

            orderLabel.gameObject.SetActive(
                state != CustomerState.Returning
            );
        }

        agent.isStopped =
            state == CustomerState.Waiting;

        if (state == CustomerState.GoingToCounter)
        {
            agent.SetDestination(counterPoint.position);
        }
        else if (state == CustomerState.Returning)
        {
            agent.SetDestination(spawnPoint.position);
        }
        else
        {
            agent.ResetPath();
        }
    }

    public void CaptureState(SavedCustomer saved)
    {
        if (saved == null)
            return;

        saved.exists = true;
        saved.requestedSlotNumber = requestedSlotNumber;
        saved.state = (int)state;

        saved.waitStartHour = waitStartHour;
        saved.waitStartMinute = waitStartMinute;

        Vector3 position = transform.position;
        Quaternion rotation = transform.rotation;

        saved.position = new float[]
        {
            position.x,
            position.y,
            position.z
        };

        saved.rotation = new float[]
        {
            rotation.x,
            rotation.y,
            rotation.z,
            rotation.w
        };
    }

    public bool TryReceiveProduct(ProductLabel product)
    {
        if (state != CustomerState.Waiting)
            return false;

        if (product == null || !product.IsLabeled)
            return false;

        if (!manager.TryCompleteOrder(
            requestedSlotNumber,
            product))
        {
            return false;
        }

        Debug.Log(
            $"Клиент получил товар №{requestedSlotNumber}!"
        );

        Destroy(product.gameObject);

        BeginReturn();

        return true;
    }

    public void BeginReturn()
    {
        if (!initialized ||
            returned ||
            state == CustomerState.Returning)
        {
            return;
        }

        state = CustomerState.Returning;

        if (orderLabel != null)
            orderLabel.gameObject.SetActive(false);

        agent.isStopped = false;
        agent.SetDestination(spawnPoint.position);
    }

    private int GetElapsedMinutes(
        int startH,
        int startM,
        int currentH,
        int currentM)
    {
        int start = startH * 60 + startM;
        int current = currentH * 60 + currentM;

        int elapsed = current - start;

        if (elapsed < 0)
            elapsed += 24 * 60;

        return elapsed;
    }

    private void RotateTowards(Vector3 target)
    {
        Vector3 direction = target - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        Quaternion targetRotation =
            Quaternion.LookRotation(direction);

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
    }

    private void UpdateMovementAnimation()
    {
        if (visualRoot == null)
            return;

        bool moving = agent.velocity.sqrMagnitude > 0.05f;

        if (moving)
        {
            bobTimer += Time.deltaTime * bobSpeed;

            float bob =
                Mathf.Abs(Mathf.Sin(bobTimer)) * bobHeight;

            Vector3 position = visualRoot.localPosition;
            position.y = baseY + bob;

            visualRoot.localPosition = position;

            float tilt = Mathf.Sin(bobTimer) * walkTilt;

            visualRoot.localRotation =
                Quaternion.Euler(0f, 0f, tilt);
        }
        else
        {
            bobTimer += Time.deltaTime * 2f;

            Vector3 position = visualRoot.localPosition;

            position.y =
                baseY + Mathf.Sin(bobTimer) * 0.015f;

            visualRoot.localPosition = position;

            visualRoot.localRotation = Quaternion.Lerp(
                visualRoot.localRotation,
                Quaternion.identity,
                Time.deltaTime * 5f
            );
        }
    }
}


using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class JabuaWander : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BoxCollider walkArea;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 1.15f;
    [SerializeField] private float minWaitTime = 3f;
    [SerializeField] private float maxWaitTime = 8f;
    [SerializeField] private float destinationRadius = 0.5f;
    [SerializeField] private float sampleDistance = 1.5f;
    [SerializeField] private int maxAttempts = 30;

    [Header("Body animation")]
    [SerializeField] private float walkBobAmount = 0.035f;
    [SerializeField] private float walkBobSpeed = 7f;
    [SerializeField] private float bodyTilt = 3f;

    private NavMeshAgent agent;
    private Transform visual;
    private Vector3 visualStartPosition;
    private Quaternion visualStartRotation;

    private float waitTimer;
    private bool waiting;
    private float animationTime;

    private void Start()
    {
        agent = GetComponent<NavMeshAgent>();

        if (walkArea == null)
        {
            Debug.LogError("JabuaWander: Walk Area не назначена!", this);
            enabled = false;
            return;
        }

        if (!agent.isOnNavMesh)
        {
            Debug.LogError(
                "JabuaWander: Джабуа не находится на NavMesh. " +
                "Проверь положение объекта и Agent Type.",
                this);

            enabled = false;
            return;
        }

        agent.speed = moveSpeed;
        agent.angularSpeed = 180f;
        agent.acceleration = 5f;
        agent.stoppingDistance = destinationRadius;
        agent.autoBraking = true;

        visual = transform.Find("Visual_Model");

        if (visual != null)
        {
            visualStartPosition = visual.localPosition;
            visualStartRotation = visual.localRotation;
        }

        ChooseDestination();
    }

    private void Update()
    {
        if (agent == null || !agent.isOnNavMesh)
            return;

        UpdateMovement();
        UpdateBodyAnimation();
    }

    private void UpdateMovement()
    {
        if (waiting)
        {
            waitTimer -= Time.deltaTime;

            if (waitTimer <= 0f)
            {
                waiting = false;
                ChooseDestination();
            }

            return;
        }

        if (!agent.pathPending &&
            agent.remainingDistance <= agent.stoppingDistance + 0.1f)
        {
            waiting = true;
            waitTimer = Random.Range(minWaitTime, maxWaitTime);
            agent.isStopped = true;
        }
    }

    private void ChooseDestination()
    {
        if (walkArea == null)
            return;

        Bounds bounds = walkArea.bounds;

        for (int i = 0; i < maxAttempts; i++)
        {
            Vector3 candidate = new Vector3(
                Random.Range(bounds.min.x, bounds.max.x),
                transform.position.y,
                Random.Range(bounds.min.z, bounds.max.z)
            );

            if (!walkArea.bounds.Contains(candidate))
                continue;

            if (!NavMesh.SamplePosition(
                candidate,
                out NavMeshHit hit,
                sampleDistance,
                NavMesh.AllAreas))
                continue;

            // Запрещаем точки за пределами помещения.
            if (!bounds.Contains(hit.position))
                continue;

            NavMeshPath path = new NavMeshPath();

            if (!agent.CalculatePath(hit.position, path))
                continue;

            if (path.status != NavMeshPathStatus.PathComplete)
                continue;

            agent.isStopped = false;
            agent.SetDestination(hit.position);
            return;
        }

        waiting = true;
        waitTimer = 2f;

        Debug.LogWarning(
            "JabuaWander: Не удалось найти подходящую точку прогулки.",
            this);
    }

    private void UpdateBodyAnimation()
    {
        if (visual == null)
            return;

        bool isMoving = !waiting &&
                        agent.velocity.sqrMagnitude > 0.04f;

        if (isMoving)
        {
            animationTime += Time.deltaTime * walkBobSpeed;

            float bob = Mathf.Abs(
                Mathf.Sin(animationTime)
            ) * walkBobAmount;

            float tilt = Mathf.Sin(animationTime) * bodyTilt;

            visual.localPosition =
                visualStartPosition + Vector3.up * bob;

            visual.localRotation =
                visualStartRotation *
                Quaternion.Euler(0f, 0f, tilt);
        }
        else
        {
            visual.localPosition = Vector3.Lerp(
                visual.localPosition,
                visualStartPosition,
                Time.deltaTime * 5f
            );

            visual.localRotation = Quaternion.Slerp(
                visual.localRotation,
                visualStartRotation,
                Time.deltaTime * 5f
            );
        }
    }
}

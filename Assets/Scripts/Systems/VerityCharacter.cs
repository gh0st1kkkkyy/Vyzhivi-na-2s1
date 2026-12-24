
using UnityEngine;

public class VerityCharacter : MonoBehaviour
{
    [Header("Appearance")]
    [SerializeField] private float headRadius = 0.6f;
    [SerializeField] private float headHeight = 0.7f;

    [Range(0.1f, 1f)]
    [SerializeField] private float modelScale = 0.3333f;

    [SerializeField] private bool lookAtPlayer = true;

    [Header("References")]
    [SerializeField] private Transform player;

    private Transform modelRoot;
    private Material yellowMaterial;
    private Material blackMaterial;

    private void Awake()
    {
        CreateMaterials();
        CreateCharacter();
    }

    private void LateUpdate()
    {
        if (!lookAtPlayer || player == null || modelRoot == null)
            return;

        Vector3 direction = player.position - modelRoot.position;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.001f)
        {
            modelRoot.rotation = Quaternion.LookRotation(direction);
        }
    }

    private void CreateMaterials()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null)
            shader = Shader.Find("Standard");

        yellowMaterial = new Material(shader);
        yellowMaterial.color = new Color(1f, 0.85f, 0.02f);

        blackMaterial = new Material(shader);
        blackMaterial.color = new Color(0.015f, 0.012f, 0.005f);
    }

    private void CreateCharacter()
    {
        modelRoot = new GameObject("Verity_Model").transform;
        modelRoot.SetParent(transform, false);

        // Масштабируем всю модель целиком.
        modelRoot.localPosition = Vector3.zero;
        modelRoot.localRotation = Quaternion.identity;
        modelRoot.localScale = Vector3.one * Mathf.Clamp(modelScale, 0.1f, 1f);

        CreateSphere(
            "Head",
            new Vector3(0f, headHeight, 0f),
            Vector3.one * (headRadius * 2f),
            yellowMaterial
        );

        CreateSphere(
            "LeftEye",
            new Vector3(-0.17f, headHeight + 0.12f, 0.53f),
            new Vector3(0.09f, 0.2f, 0.055f),
            blackMaterial
        );

        CreateSphere(
            "RightEye",
            new Vector3(0.17f, headHeight + 0.12f, 0.53f),
            new Vector3(0.09f, 0.2f, 0.055f),
            blackMaterial
        );

        CreateSmile();
    }

    private void CreateSmile()
    {
        int segments = 15;

        for (int i = 0; i <= segments; i++)
        {
            float t = (float)i / segments;

            float x = Mathf.Lerp(-0.29f, 0.29f, t);
            float y = -0.13f - Mathf.Sin(t * Mathf.PI) * 0.12f;

            float z = Mathf.Sqrt(
                Mathf.Max(
                    0f,
                    headRadius * headRadius - x * x - y * y
                )
            );

            CreateSphere(
                "Smile_" + i,
                new Vector3(x, headHeight + y, z + 0.012f),
                Vector3.one * 0.035f,
                blackMaterial
            );
        }
    }

    private void CreateSphere(
        string objectName,
        Vector3 localPosition,
        Vector3 localScale,
        Material material)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Sphere);

        part.name = objectName;
        part.transform.SetParent(modelRoot, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = localScale;

        Collider partCollider = part.GetComponent<Collider>();

        if (partCollider != null)
            Destroy(partCollider);

        Renderer renderer = part.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
    }

    public void SetPlayer(Transform target)
    {
        player = target;
    }

    private void OnDestroy()
    {
        if (yellowMaterial != null)
            Destroy(yellowMaterial);

        if (blackMaterial != null)
            Destroy(blackMaterial);
    }
}

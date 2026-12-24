
using UnityEngine;

public class CustomerGenerator : MonoBehaviour
{
    private readonly Color[] colors =
    {
        new Color(0.10f, 0.48f, 0.95f),
        new Color(0.95f, 0.20f, 0.17f),
        new Color(0.18f, 0.72f, 0.30f),
        new Color(1f, 0.55f, 0.08f),
        new Color(0.60f, 0.25f, 0.90f),
        new Color(0.95f, 0.35f, 0.62f),
        new Color(0.08f, 0.72f, 0.75f),
        new Color(0.40f, 0.25f, 0.17f),
        new Color(0.95f, 0.82f, 0.12f),
        new Color(0.35f, 0.40f, 0.55f)
    };

    private Material bodyMaterial;
    private Material whiteMaterial;
    private Material blackMaterial;
    private Material accessoryMaterial;
    private Material cheekMaterial;
    private Material redEyeMaterial;

    private Transform visualRoot;

    public Transform VisualRoot => visualRoot;

    public static string GetCustomerName(int type)
    {
        string[] names =
        {
            "Синий", "Красный", "Зелёный", "Оранжевый",
            "Фиолетовый", "Розовый", "Бирюзовый",
            "Коричневый", "Жёлтый", "Серый"
        };

        return names[Mathf.Clamp(type, 0, 9)];
    }

    public void Generate(int type)
    {
        Generate(type, false);
    }

    public void Generate(int type, bool night)
    {
        type = Mathf.Clamp(type, 0, 9);

        CreateMaterials();

        visualRoot = new GameObject("VisualRoot").transform;
        visualRoot.SetParent(transform, false);

        CreateBody(colors[type], night);
        CreateFace(night);
        CreateAccessories(type);

        if (night)
            CreateDamageDetails();
    }

    private void CreateMaterials()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null)
            shader = Shader.Find("Standard");

        bodyMaterial = new Material(shader);
        whiteMaterial = new Material(shader);
        blackMaterial = new Material(shader);
        accessoryMaterial = new Material(shader);
        cheekMaterial = new Material(shader);
        redEyeMaterial = new Material(shader);

        SetColor(whiteMaterial, Color.white);
        SetColor(blackMaterial, new Color(0.02f, 0.02f, 0.025f));
        SetColor(accessoryMaterial, new Color(1f, 0.78f, 0.12f));
        SetColor(cheekMaterial, new Color(1f, 0.35f, 0.38f));
        SetColor(redEyeMaterial, new Color(1f, 0.015f, 0.015f));

        redEyeMaterial.EnableKeyword("_EMISSION");

        if (redEyeMaterial.HasProperty("_EmissionColor"))
        {
            redEyeMaterial.SetColor(
                "_EmissionColor",
                new Color(1f, 0f, 0f) * 3f
            );
        }
    }

    private void SetColor(Material material, Color color)
    {
        material.color = color;

        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", color);

        if (material.HasProperty("_Metallic"))
            material.SetFloat("_Metallic", 0f);

        if (material.HasProperty("_Smoothness"))
            material.SetFloat("_Smoothness", 0.42f);
    }

    private GameObject CreatePrimitive(
        PrimitiveType type,
        string objectName,
        Vector3 position,
        Vector3 scale,
        Material material)
    {
        GameObject obj = GameObject.CreatePrimitive(type);

        obj.name = objectName;
        obj.transform.SetParent(visualRoot, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = scale;

        Renderer renderer = obj.GetComponent<Renderer>();

        if (renderer != null)
            renderer.sharedMaterial = material;

        Collider collider = obj.GetComponent<Collider>();

        if (collider != null)
            Destroy(collider);

        return obj;
    }

    private void CreateBody(Color color, bool night)
    {
        GameObject body = new GameObject("DropBody");

        body.transform.SetParent(visualRoot, false);
        body.transform.localPosition = new Vector3(0f, 0.78f, 0f);

        MeshFilter filter = body.AddComponent<MeshFilter>();
        MeshRenderer renderer = body.AddComponent<MeshRenderer>();

        filter.sharedMesh = CreateDropMesh();

        if (night)
            color = Color.Lerp(color, new Color(0.10f, 0.035f, 0.07f), 0.65f);

        SetColor(bodyMaterial, color);

        renderer.sharedMaterial = bodyMaterial;

        SphereCollider collider = gameObject.AddComponent<SphereCollider>();
        collider.center = new Vector3(0f, 0.78f, 0f);
        collider.radius = 0.48f;
    }

    private Mesh CreateDropMesh()
    {
        Mesh mesh = new Mesh();
        mesh.name = "StylizedDrop";

        const int rings = 32;
        const int segments = 40;

        Vector3[] vertices =
            new Vector3[(rings + 1) * (segments + 1)];

        int[] triangles = new int[rings * segments * 6];

        for (int y = 0; y <= rings; y++)
        {
            float v = (float)y / rings;
            float angle = v * Mathf.PI;

            float radius = Mathf.Pow(
                Mathf.Max(0f, Mathf.Sin(angle)),
                0.85f
            );

            radius *= 1f - 0.42f * v;

            float height = Mathf.Cos(angle) * 0.78f;

            for (int x = 0; x <= segments; x++)
            {
                float around =
                    (float)x / segments * Mathf.PI * 2f;

                float px = Mathf.Cos(around) * radius * 0.48f;
                float pz = Mathf.Sin(around) * radius * 0.40f;

                vertices[y * (segments + 1) + x] =
                    new Vector3(px, height, pz);
            }
        }

        int index = 0;

        for (int y = 0; y < rings; y++)
        {
            for (int x = 0; x < segments; x++)
            {
                int current = y * (segments + 1) + x;
                int next = current + segments + 1;

                triangles[index++] = current;
                triangles[index++] = next;
                triangles[index++] = current + 1;

                triangles[index++] = current + 1;
                triangles[index++] = next;
                triangles[index++] = next + 1;
            }
        }

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        return mesh;
    }

    private void CreateFace(bool night)
    {
        Material eyeMaterial = night ? redEyeMaterial : blackMaterial;

        CreatePrimitive(
            PrimitiveType.Sphere, "LeftEye",
            new Vector3(-0.15f, 0.92f, 0.32f),
            new Vector3(0.14f, 0.18f, 0.09f),
            whiteMaterial
        );

        CreatePrimitive(
            PrimitiveType.Sphere, "RightEye",
            new Vector3(0.15f, 0.92f, 0.32f),
            new Vector3(0.14f, 0.18f, 0.09f),
            whiteMaterial
        );

        CreatePrimitive(
            PrimitiveType.Sphere, "LeftPupil",
            new Vector3(-0.13f, 0.92f, 0.402f),
            new Vector3(0.065f, 0.095f, 0.035f),
            eyeMaterial
        );

        CreatePrimitive(
            PrimitiveType.Sphere, "RightPupil",
            new Vector3(0.17f, 0.92f, 0.402f),
            new Vector3(0.065f, 0.095f, 0.035f),
            eyeMaterial
        );

        CreatePrimitive(
            PrimitiveType.Sphere, "LeftEyebrow",
            new Vector3(-0.15f, 1.13f, 0.33f),
            new Vector3(0.14f, 0.035f, 0.035f),
            blackMaterial
        );

        CreatePrimitive(
            PrimitiveType.Sphere, "RightEyebrow",
            new Vector3(0.15f, 1.13f, 0.33f),
            new Vector3(0.14f, 0.035f, 0.035f),
            blackMaterial
        );

        CreatePrimitive(
            PrimitiveType.Sphere, "Mouth",
            new Vector3(0f, 0.65f, 0.365f),
            new Vector3(0.12f, 0.055f, 0.035f),
            blackMaterial
        );

        if (!night)
        {
            CreatePrimitive(
                PrimitiveType.Sphere, "LeftCheek",
                new Vector3(-0.29f, 0.73f, 0.28f),
                new Vector3(0.09f, 0.055f, 0.025f),
                cheekMaterial
            );

            CreatePrimitive(
                PrimitiveType.Sphere, "RightCheek",
                new Vector3(0.29f, 0.73f, 0.28f),
                new Vector3(0.09f, 0.055f, 0.025f),
                cheekMaterial
            );
        }
    }

    private void CreateAccessories(int type)
    {
        switch (type)
        {
            case 0:
                CreatePrimitive(
                    PrimitiveType.Cylinder, "Hat",
                    new Vector3(0f, 1.50f, 0f),
                    new Vector3(0.32f, 0.07f, 0.32f),
                    accessoryMaterial
                );
                break;

            case 1:
                CreatePrimitive(
                    PrimitiveType.Cube, "Scarf",
                    new Vector3(0f, 0.32f, 0.36f),
                    new Vector3(0.5f, 0.12f, 0.08f),
                    accessoryMaterial
                );
                break;

            case 2:
                CreatePrimitive(
                    PrimitiveType.Sphere, "Badge",
                    new Vector3(0.25f, 0.45f, 0.34f),
                    new Vector3(0.13f, 0.13f, 0.06f),
                    accessoryMaterial
                );
                break;

            case 3:
                CreatePrimitive(
                    PrimitiveType.Cylinder, "Cap",
                    new Vector3(0f, 1.43f, 0f),
                    new Vector3(0.4f, 0.05f, 0.32f),
                    accessoryMaterial
                );
                break;

            case 4:
                CreatePrimitive(
                    PrimitiveType.Sphere, "Decoration",
                    new Vector3(0f, 1.55f, 0f),
                    new Vector3(0.16f, 0.16f, 0.16f),
                    accessoryMaterial
                );
                break;

            case 5:
                CreatePrimitive(
                    PrimitiveType.Cube, "Glasses",
                    new Vector3(0f, 0.93f, 0.40f),
                    new Vector3(0.48f, 0.055f, 0.045f),
                    blackMaterial
                );
                break;

            case 6:
                CreatePrimitive(
                    PrimitiveType.Sphere, "SideDecoration",
                    new Vector3(-0.38f, 1.1f, 0f),
                    new Vector3(0.13f, 0.13f, 0.13f),
                    accessoryMaterial
                );
                break;

            case 7:
                CreatePrimitive(
                    PrimitiveType.Cylinder, "BowlerHat",
                    new Vector3(0f, 1.43f, 0f),
                    new Vector3(0.28f, 0.12f, 0.28f),
                    blackMaterial
                );
                break;

            case 8:
                CreatePrimitive(
                    PrimitiveType.Sphere, "Pompon",
                    new Vector3(0f, 1.52f, 0f),
                    new Vector3(0.18f, 0.18f, 0.18f),
                    whiteMaterial
                );
                break;

            case 9:
                CreatePrimitive(
                    PrimitiveType.Cube, "Tie",
                    new Vector3(0f, 0.38f, 0.35f),
                    new Vector3(0.13f, 0.25f, 0.08f),
                    accessoryMaterial
                );
                break;
        }
    }

    private void CreateDamageDetails()
    {
        Material damageMaterial = blackMaterial;

        CreatePrimitive(
            PrimitiveType.Cube, "DamageMark_1",
            new Vector3(-0.30f, 0.48f, 0.24f),
            new Vector3(0.10f, 0.025f, 0.025f),
            damageMaterial
        );

        CreatePrimitive(
            PrimitiveType.Cube, "DamageMark_2",
            new Vector3(0.29f, 1.15f, 0.20f),
            new Vector3(0.08f, 0.025f, 0.025f),
            damageMaterial
        );

        CreatePrimitive(
            PrimitiveType.Cube, "DamageMark_3",
            new Vector3(0.20f, 0.40f, 0.25f),
            new Vector3(0.12f, 0.025f, 0.025f),
            damageMaterial
        );
    }

    private void OnDestroy()
    {
        if (bodyMaterial != null) Destroy(bodyMaterial);
        if (whiteMaterial != null) Destroy(whiteMaterial);
        if (blackMaterial != null) Destroy(blackMaterial);
        if (accessoryMaterial != null) Destroy(accessoryMaterial);
        if (cheekMaterial != null) Destroy(cheekMaterial);
        if (redEyeMaterial != null) Destroy(redEyeMaterial);
    }
}

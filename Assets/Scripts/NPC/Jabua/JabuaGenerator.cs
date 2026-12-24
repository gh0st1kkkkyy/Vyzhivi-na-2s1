
using UnityEngine;
using System.Collections.Generic;

[DisallowMultipleComponent]
public class JabuaGenerator : MonoBehaviour
{
    [Header("Generation")]
    [SerializeField] private bool generateOnStart = true;

    [Header("Character proportions")]
    [SerializeField] private float bodyWidth = 1.15f;
    [SerializeField] private float bodyHeight = 1.45f;
    [SerializeField] private float headWidth = 1.05f;
    [SerializeField] private float headHeight = 1f;
    [SerializeField] private float headDepth = 0.9f;

    [Header("Colors")]
    [SerializeField]
    private Color skinColor =
        new Color(0.82f, 0.64f, 0.53f);

    [SerializeField]
    private Color hairColor =
        new Color(0.075f, 0.045f, 0.035f);

    [SerializeField]
    private Color clothesColor =
        new Color(0.12f, 0.22f, 0.65f);

    [Header("Creeper")]
    [SerializeField] private bool createCreeper = true;
    [SerializeField] private float creeperScale = 0.43f;

    private Transform visualRoot;

    private Material skin;
    private Material hair;
    private Material clothes;
    private Material eyeWhite;
    private Material iris;
    private Material pupil;
    private Material dark;
    private Material lips;
    private Material mouthInside;
    private Material creeperGreen;
    private Material creeperDark;

    private float headY;

    private void Start()
    {
        if (generateOnStart)
            Generate();
    }

    [ContextMenu("Generate Jabua")]
    public void Generate()
    {
        ClearModel();
        CreateMaterials();

        visualRoot = new GameObject("Visual_Model").transform;
        visualRoot.SetParent(transform, false);

        // Лицо направлено вперёд относительно движения NavMeshAgent.
        visualRoot.localRotation = Quaternion.Euler(0f, 180f, 0f);

        headY = bodyHeight * 0.91f;

        CreateBody();
        CreateHead();
        CreateHair();
        CreateFace();

        if (createCreeper)
            CreateCreeper();
    }

    private void ClearModel()
    {
        Transform old = transform.Find("Visual_Model");

        if (old == null)
            return;

        if (Application.isPlaying)
            Destroy(old.gameObject);
        else
            DestroyImmediate(old.gameObject);
    }

    private Material MakeMaterial(string name, Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null)
            shader = Shader.Find("Standard");

        Material result = new Material(shader);
        result.name = name;
        result.color = color;
        return result;
    }

    private void CreateMaterials()
    {
        skin = MakeMaterial("Jabua_Skin", skinColor);
        hair = MakeMaterial("Jabua_Hair", hairColor);
        clothes = MakeMaterial("Jabua_Clothes", clothesColor);

        eyeWhite = MakeMaterial("Jabua_EyeWhite", Color.white);
        iris = MakeMaterial(
            "Jabua_Iris",
            new Color(0.39f, 0.20f, 0.075f));

        pupil = MakeMaterial(
            "Jabua_Pupil",
            new Color(0.035f, 0.02f, 0.015f));

        dark = MakeMaterial(
            "Jabua_Dark",
            new Color(0.10f, 0.055f, 0.04f));

        lips = MakeMaterial(
            "Jabua_Lips",
            new Color(0.57f, 0.28f, 0.27f));

        mouthInside = MakeMaterial(
            "Jabua_MouthInside",
            new Color(0.19f, 0.055f, 0.055f));

        creeperGreen = MakeMaterial(
            "Creeper_Green",
            new Color(0.15f, 0.72f, 0.18f));

        creeperDark = MakeMaterial(
            "Creeper_Face",
            new Color(0.025f, 0.12f, 0.035f));
    }

    private GameObject CreateMeshObject(
        string objectName,
        Transform parent,
        Vector3 position,
        Mesh mesh,
        Material material)
    {
        GameObject obj = new GameObject(objectName);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;

        MeshFilter filter = obj.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;

        MeshRenderer renderer = obj.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;

        return obj;
    }

    private Mesh CreateEllipsoid(
        float width,
        float height,
        float depth,
        int segments = 32,
        int rings = 20)
    {
        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();

        for (int y = 0; y <= rings; y++)
        {
            float v = (float)y / rings;
            float latitude = Mathf.PI * v;

            float vertical = Mathf.Cos(latitude);
            float horizontal = Mathf.Sin(latitude);

            for (int x = 0; x <= segments; x++)
            {
                float u = (float)x / segments;
                float angle = u * Mathf.PI * 2f;

                float px = Mathf.Cos(angle) * horizontal;
                float pz = Mathf.Sin(angle) * horizontal;

                vertices.Add(new Vector3(
                    px * width * 0.5f,
                    vertical * height * 0.5f,
                    pz * depth * 0.5f));
            }
        }

        for (int y = 0; y < rings; y++)
        {
            for (int x = 0; x < segments; x++)
            {
                int a = y * (segments + 1) + x;
                int b = a + segments + 1;

                triangles.Add(a);
                triangles.Add(a + 1);
                triangles.Add(b);

                triangles.Add(a + 1);
                triangles.Add(b + 1);
                triangles.Add(b);
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = "Jabua_Custom_Mesh";
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        return mesh;
    }

    private void Ellipsoid(
        string name,
        Transform parent,
        Vector3 position,
        Vector3 scale,
        Material material)
    {
        Mesh mesh = CreateEllipsoid(
            scale.x,
            scale.y,
            scale.z);

        CreateMeshObject(
            name,
            parent,
            position,
            mesh,
            material);
    }

    private void CreateBody()
    {
        Ellipsoid(
            "Torso",
            visualRoot,
            new Vector3(0f, bodyHeight * 0.44f, 0f),
            new Vector3(bodyWidth, bodyHeight, 0.98f),
            clothes);

        Ellipsoid(
            "Neck",
            visualRoot,
            new Vector3(0f, headY - 0.08f, 0f),
            new Vector3(0.39f, 0.35f, 0.39f),
            skin);
    }

    private void CreateHead()
    {
        Ellipsoid(
            "Head",
            visualRoot,
            new Vector3(0f, headY, 0f),
            new Vector3(headWidth, headHeight, headDepth),
            skin);
    }

    private void CreateHair()
    {
        Transform hairRoot =
            new GameObject("Hair_Model").transform;

        hairRoot.SetParent(visualRoot, false);
        hairRoot.localPosition = new Vector3(0f, headY, 0f);

        Mesh cap = CreateHairCap();

        CreateMeshObject(
            "Hair_Cap",
            hairRoot,
            Vector3.zero,
            cap,
            hair);

        // Боковые пряди: прежняя форма и размер,
        // но подняты выше.
        Ellipsoid(
            "Hair_Side_Left",
            hairRoot,
            new Vector3(-0.49f, 0.25f, 0.015f),
            new Vector3(0.075f, 0.24f, 0.28f),
            hair);

        Ellipsoid(
            "Hair_Side_Right",
            hairRoot,
            new Vector3(0.49f, 0.25f, 0.015f),
            new Vector3(0.075f, 0.24f, 0.28f),
            hair);

        // Прежняя чёлка без изменений.
        Ellipsoid(
            "Hair_Fringe_Left",
            hairRoot,
            new Vector3(-0.25f, 0.34f, -0.355f),
            new Vector3(0.38f, 0.14f, 0.12f),
            hair);

        Ellipsoid(
            "Hair_Fringe_Center",
            hairRoot,
            new Vector3(0.04f, 0.31f, -0.39f),
            new Vector3(0.34f, 0.15f, 0.12f),
            hair);

        Ellipsoid(
            "Hair_Fringe_Right",
            hairRoot,
            new Vector3(0.31f, 0.35f, -0.32f),
            new Vector3(0.27f, 0.13f, 0.12f),
            hair);
    }

    private Mesh CreateHairCap()
    {
        int segments = 40;
        int rings = 14;

        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();

        for (int ring = 0; ring <= rings; ring++)
        {
            float t = (float)ring / rings;
            float theta = t * 1.05f;

            for (int i = 0; i <= segments; i++)
            {
                float angle =
                    (float)i / segments * Mathf.PI * 2f;

                float x = Mathf.Sin(theta) * Mathf.Cos(angle);
                float z = Mathf.Sin(theta) * Mathf.Sin(angle);
                float y = Mathf.Cos(theta);

                float front = Mathf.Max(0f, -z);
                float limit = 0.10f + front * 0.24f;

                float px = x * headWidth * 0.515f;
                float py = y * headHeight * 0.52f;
                float pz = z * headDepth * 0.515f;

                if (y < limit && t > 0.1f)
                    py += 0.015f;

                vertices.Add(new Vector3(px, py, pz));
            }
        }

        for (int ring = 0; ring < rings; ring++)
        {
            for (int i = 0; i < segments; i++)
            {
                int a = ring * (segments + 1) + i;
                int b = a + segments + 1;

                triangles.Add(a);
                triangles.Add(a + 1);
                triangles.Add(b);

                triangles.Add(a + 1);
                triangles.Add(b + 1);
                triangles.Add(b);
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = "Jabua_Hair_Cap";
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        return mesh;
    }

    private void CreateEye(float x, string side)
    {
        float y = headY + 0.08f;
        float z = -0.405f;

        Ellipsoid(
            "Eye_White_" + side,
            visualRoot,
            new Vector3(x, y, z),
            new Vector3(0.175f, 0.19f, 0.065f),
            eyeWhite);

        Ellipsoid(
            "Eye_Iris_" + side,
            visualRoot,
            new Vector3(x, y - 0.005f, z - 0.055f),
            new Vector3(0.095f, 0.125f, 0.035f),
            iris);

        Ellipsoid(
            "Eye_Pupil_" + side,
            visualRoot,
            new Vector3(x, y - 0.005f, z - 0.082f),
            new Vector3(0.047f, 0.075f, 0.022f),
            pupil);

        Ellipsoid(
            "Eye_Glint_" + side,
            visualRoot,
            new Vector3(x - 0.022f, y + 0.035f, z - 0.10f),
            new Vector3(0.022f, 0.026f, 0.012f),
            eyeWhite);

        Ellipsoid(
            "Upper_Eyelid_" + side,
            visualRoot,
            new Vector3(x, y + 0.09f, z - 0.018f),
            new Vector3(0.19f, 0.065f, 0.075f),
            skin);
    }

    private void CreateFace()
    {
        // Глаза остаются на прежнем месте.
        CreateEye(-0.22f, "Left");
        CreateEye(0.22f, "Right");

        Ellipsoid(
            "Eyebrow_Left",
            visualRoot,
            new Vector3(-0.22f, headY + 0.30f, -0.405f),
            new Vector3(0.22f, 0.045f, 0.045f),
            hair);

        Ellipsoid(
            "Eyebrow_Right",
            visualRoot,
            new Vector3(0.22f, headY + 0.30f, -0.405f),
            new Vector3(0.22f, 0.045f, 0.045f),
            hair);

        Ellipsoid(
            "Nose_Bridge",
            visualRoot,
            new Vector3(0f, headY + 0.015f, -0.405f),
            new Vector3(0.105f, 0.19f, 0.10f),
            skin);

        Ellipsoid(
            "Nose_Tip",
            visualRoot,
            new Vector3(0f, headY - 0.09f, -0.465f),
            new Vector3(0.15f, 0.115f, 0.13f),
            skin);

        Ellipsoid(
            "Mouth_Opening",
            visualRoot,
            new Vector3(0f, headY - 0.22f, -0.415f),
            new Vector3(0.22f, 0.075f, 0.035f),
            mouthInside);

        Ellipsoid(
            "Upper_Lip",
            visualRoot,
            new Vector3(0f, headY - 0.185f, -0.435f),
            new Vector3(0.19f, 0.045f, 0.045f),
            lips);

        Ellipsoid(
            "Lower_Lip",
            visualRoot,
            new Vector3(0f, headY - 0.275f, -0.43f),
            new Vector3(0.18f, 0.045f, 0.045f),
            lips);
    }

    private void CreateCreeper()
    {
        Transform root =
            new GameObject("Creeper_On_Shoulder").transform;

        root.SetParent(visualRoot, false);

        root.localPosition = new Vector3(
            -0.64f,
            bodyHeight * 0.86f,
            -0.02f);

        root.localRotation =
            Quaternion.Euler(0f, -12f, -12f);

        root.localScale =
            Vector3.one * creeperScale;

        CreateCube(
            root,
            "Creeper_Body",
            new Vector3(0f, 0.55f, 0f),
            new Vector3(0.72f, 1.05f, 0.62f),
            creeperGreen);

        CreateCube(
            root,
            "Creeper_Head",
            new Vector3(0f, 1.25f, -0.015f),
            new Vector3(0.92f, 0.85f, 0.88f),
            creeperGreen);

        CreateCube(
            root,
            "Creeper_Eye_Left",
            new Vector3(-0.22f, 1.36f, -0.465f),
            new Vector3(0.20f, 0.20f, 0.035f),
            creeperDark);

        CreateCube(
            root,
            "Creeper_Eye_Right",
            new Vector3(0.22f, 1.36f, -0.465f),
            new Vector3(0.20f, 0.20f, 0.035f),
            creeperDark);

        CreateCube(
            root,
            "Creeper_Mouth_Top",
            new Vector3(0f, 1.10f, -0.47f),
            new Vector3(0.48f, 0.14f, 0.035f),
            creeperDark);

        CreateCube(
            root,
            "Creeper_Mouth_Left",
            new Vector3(-0.17f, 1.00f, -0.47f),
            new Vector3(0.15f, 0.22f, 0.035f),
            creeperDark);

        CreateCube(
            root,
            "Creeper_Mouth_Right",
            new Vector3(0.17f, 1.00f, -0.47f),
            new Vector3(0.15f, 0.22f, 0.035f),
            creeperDark);

        CreateCube(
            root,
            "Creeper_Mouth_Bottom",
            new Vector3(0f, 0.91f, -0.47f),
            new Vector3(0.28f, 0.12f, 0.035f),
            creeperDark);

        float[] xs = { -0.23f, 0.23f };
        float[] zs = { -0.17f, 0.17f };

        int index = 0;

        foreach (float x in xs)
        {
            foreach (float z in zs)
            {
                CreateCube(
                    root,
                    "Creeper_Leg_" + index,
                    new Vector3(x, 0.08f, z),
                    new Vector3(0.20f, 0.30f, 0.20f),
                    creeperGreen);

                index++;
            }
        }
    }

    private void CreateCube(
        Transform parent,
        string name,
        Vector3 position,
        Vector3 scale,
        Material material)
    {
        GameObject cube =
            GameObject.CreatePrimitive(PrimitiveType.Cube);

        cube.name = name;
        cube.transform.SetParent(parent, false);
        cube.transform.localPosition = position;
        cube.transform.localScale = scale;

        cube.GetComponent<MeshRenderer>().sharedMaterial =
            material;

        Collider collider = cube.GetComponent<Collider>();

        if (collider != null)
        {
            if (Application.isPlaying)
                Destroy(collider);
            else
                DestroyImmediate(collider);
        }
    }
}

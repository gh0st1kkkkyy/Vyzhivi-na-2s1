
using UnityEngine;
using TMPro;

public class ProductLabel : MonoBehaviour
{
    [Header("Label Settings")]
    public float labelHeight = 0.12f;
    public float labelThickness = 0.004f;
    public float edgePadding = 0.01f;

    [Header("Text Settings")]
    [Range(0.5f, 1f)]
    public float textAreaMultiplier = 0.9f;

    [Header("Number Settings")]
    public float numberFontSize = 100f;
    [Range(0.1f, 1f)]
    public float numberWidthMultiplier = 0.33f;

    private int slotNumber;
    private bool isCreated;

    private Material whiteLabelMaterial;

    public int SlotNumber => slotNumber;
    public bool IsLabeled => isCreated;

    public void SetNumber(int number)
    {
        if (isCreated || number <= 0)
            return;

        slotNumber = number;

        if (!CreateLabels())
        {
            Debug.LogWarning(
                $"Не удалось создать наклейки для {gameObject.name}"
            );
            return;
        }

        isCreated = true;

        Debug.Log(
            $"Товар {gameObject.name} получил ячейку №{slotNumber}"
        );
    }

    // Восстановление номера товара из сохранения
    public void RestoreNumber(int number)
    {
        if (number <= 0)
            return;

        // Если наклейки уже существуют, обновляем текст,
        // не создавая новые объекты.
        if (isCreated)
        {
            slotNumber = number;

            TextMeshPro[] texts =
                GetComponentsInChildren<TextMeshPro>(true);

            foreach (TextMeshPro text in texts)
            {
                if (text.transform.parent != null &&
                    text.transform.parent.name.StartsWith("Label_"))
                {
                    text.text = number.ToString();
                }
            }

            return;
        }

        SetNumber(number);
    }

    private bool CreateLabels()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();

        bool hasBounds = false;
        Bounds bounds = new Bounds();

        foreach (Renderer renderer in renderers)
        {
            if (renderer is ParticleSystemRenderer)
                continue;

            Bounds localBounds = renderer.localBounds;

            Vector3 min = localBounds.min;
            Vector3 max = localBounds.max;

            for (int x = 0; x < 2; x++)
            {
                for (int y = 0; y < 2; y++)
                {
                    for (int z = 0; z < 2; z++)
                    {
                        Vector3 corner = new Vector3(
                            x == 0 ? min.x : max.x,
                            y == 0 ? min.y : max.y,
                            z == 0 ? min.z : max.z
                        );

                        Vector3 worldPoint =
                            renderer.transform.TransformPoint(corner);

                        Vector3 rootPoint =
                            transform.InverseTransformPoint(worldPoint);

                        if (!hasBounds)
                        {
                            bounds = new Bounds(rootPoint, Vector3.zero);
                            hasBounds = true;
                        }
                        else
                        {
                            bounds.Encapsulate(rootPoint);
                        }
                    }
                }
            }
        }

        if (!hasBounds)
            return false;

        Vector3 size = bounds.size;
        Vector3 center = bounds.center;

        int createdLabels = 0;

        createdLabels += CreateLabel(
            Vector3.forward, Vector3.up,
            center, size.x, size.y, size.z) ? 1 : 0;

        createdLabels += CreateLabel(
            Vector3.back, Vector3.up,
            center, size.x, size.y, size.z) ? 1 : 0;

        createdLabels += CreateLabel(
            Vector3.right, Vector3.up,
            center, size.z, size.y, size.x) ? 1 : 0;

        createdLabels += CreateLabel(
            Vector3.left, Vector3.up,
            center, size.z, size.y, size.x) ? 1 : 0;

        createdLabels += CreateLabel(
            Vector3.up, Vector3.forward,
            center, size.x, size.z, size.y) ? 1 : 0;

        createdLabels += CreateLabel(
            Vector3.down, Vector3.forward,
            center, size.x, size.z, size.y) ? 1 : 0;

        return createdLabels > 0;
    }

    private bool CreateLabel(
        Vector3 normal,
        Vector3 up,
        Vector3 center,
        float faceWidth,
        float faceHeight,
        float depth)
    {
        float availableWidth = faceWidth - edgePadding * 2f;
        float availableHeight = faceHeight * 0.8f;

        float height = Mathf.Min(labelHeight, availableHeight);
        float width = height * 2.4f;

        if (width > availableWidth)
            width = availableWidth;

        if (width <= 0.005f || height <= 0.005f)
            return false;

        GameObject label = GameObject.CreatePrimitive(
            PrimitiveType.Cube
        );

        label.name = $"Label_{slotNumber}";
        label.transform.SetParent(transform, false);

        label.transform.localPosition =
            center + normal * (depth * 0.5f + labelThickness * 0.5f);

        label.transform.localRotation =
            Quaternion.LookRotation(normal, up);

        label.transform.localScale =
            new Vector3(width, height, labelThickness);

        Collider labelCollider = label.GetComponent<Collider>();

        if (labelCollider != null)
            Destroy(labelCollider);

        Renderer labelRenderer = label.GetComponent<Renderer>();

        if (labelRenderer != null)
        {
            labelRenderer.enabled = true;
            labelRenderer.sharedMaterial = GetWhiteMaterial();
        }

        GameObject numberObject = new GameObject("Number");

        numberObject.transform.SetParent(label.transform, false);

        numberObject.transform.localPosition =
            new Vector3(0f, 0f, 0.51f);

        numberObject.transform.localRotation =
            Quaternion.Euler(0f, 180f, 0f);

        numberObject.transform.localScale =
            new Vector3(numberWidthMultiplier, 1f, 1f);

        TextMeshPro text =
            numberObject.AddComponent<TextMeshPro>();

        text.text = slotNumber.ToString();
        text.color = Color.black;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;

        text.enableAutoSizing = false;
        text.fontSize = numberFontSize;
        text.characterWidthAdjustment = 0f;

        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.margin = Vector4.zero;

        text.rectTransform.sizeDelta = Vector2.one;

        return true;
    }

    private Material GetWhiteMaterial()
    {
        if (whiteLabelMaterial != null)
            return whiteLabelMaterial;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null)
            shader = Shader.Find("Universal Render Pipeline/Unlit");

        if (shader == null)
        {
            Debug.LogError(
                "Не найден подходящий шейдер для наклеек!"
            );
            return null;
        }

        whiteLabelMaterial = new Material(shader);
        whiteLabelMaterial.color = Color.white;

        if (whiteLabelMaterial.HasProperty("_BaseColor"))
        {
            whiteLabelMaterial.SetColor(
                "_BaseColor",
                Color.white
            );
        }

        return whiteLabelMaterial;
    }
}

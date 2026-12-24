using UnityEngine;

public class ContainerContents : MonoBehaviour
{
    [Header("Contents")]
    public int minItems = 5;
    public int maxItems = 17;

    [Header("Spawn Settings")]
    public float spreadRadius = 0.25f;
    public float dropOffset = 0.4f;

    private bool isEmpty;

    public bool IsEmpty => isEmpty;

    public void SpillContents()
    {
        if (isEmpty)
            return;

        isEmpty = true;

        int amount = Random.Range(minItems, maxItems + 1);

        for (int i = 0; i < amount; i++)
        {
            Vector3 offset = new Vector3(
                Random.Range(-spreadRadius, spreadRadius),
                -dropOffset,
                Random.Range(-spreadRadius, spreadRadius)
            );

            Vector3 spawnPosition = transform.position + offset;

            GameObject product = GameObject.CreatePrimitive(
                PrimitiveType.Cube
            );

            product.name = "Product_" + (i + 1);
            product.transform.position = spawnPosition;

            product.transform.localScale = new Vector3(
                Random.Range(0.25f, 0.45f) * 0.85f,
                Random.Range(0.2f, 0.35f) * 0.85f,
                Random.Range(0.25f, 0.45f) * 0.85f
            );

            Color productColor = Random.ColorHSV(
                0f, 1f,
                0.75f, 1f,
                0.8f, 1f
            );

            Renderer productRenderer =
                product.GetComponent<Renderer>();

            ApplyUrpProductMaterial(
                productRenderer,
                productColor
            );

            Rigidbody rb = product.AddComponent<Rigidbody>();
            rb.mass = 1f;
            rb.useGravity = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;

            product.AddComponent<PickupItem>();

            ProductSaveIdentity identity =
                product.AddComponent<ProductSaveIdentity>();

            identity.EnsureId();

            ProductLabel label =
                product.AddComponent<ProductLabel>();

            ProductScanningManager manager =
                FindAnyObjectByType<ProductScanningManager>();

            if (manager != null)
                manager.RegisterProduct(label);
        }

        TruckDeliveryItem deliveryItem =
            GetComponent<TruckDeliveryItem>();

        if (deliveryItem != null)
            deliveryItem.OnContentsUnpacked();

        Debug.Log("Высыпалось товаров: " + amount);
    }

    private static void ApplyUrpProductMaterial(
        Renderer productRenderer,
        Color color)
    {
        if (productRenderer == null)
            return;

        Shader shader = Shader.Find(
            "Universal Render Pipeline/Lit"
        );

        if (shader == null)
        {
            shader = Shader.Find(
                "Universal Render Pipeline/Simple Lit"
            );
        }

        if (shader == null)
        {
            Debug.LogError(
                "ContainerContents: не найден URP Lit/Simple Lit shader. " +
                "Товар не может получить корректный материал."
            );

            return;
        }

        Material material = productRenderer.material;
        material.shader = shader;

        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", color);

        if (material.HasProperty("_Color"))
            material.SetColor("_Color", color);

        material.color = color;
    }

    public void RestoreEmptyState(bool savedIsEmpty)
    {
        isEmpty = savedIsEmpty;
    }
}
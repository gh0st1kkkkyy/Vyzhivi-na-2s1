using System.Collections.Generic;
using UnityEngine;

public static class ProductSaveRestorer
{
    public static bool RestoreProducts(
        SaveData data,
        PlayerInteractor playerInteractor,
        out List<ProductLabel> restoredLabels)
    {
        restoredLabels = new List<ProductLabel>();

        if (data == null || data.products == null)
        {
            Debug.LogError(
                "ProductSaveRestorer: данные товаров отсутствуют!"
            );

            return false;
        }

        ProductSaveIdentity[] existingProducts =
            Object.FindObjectsByType<ProductSaveIdentity>();

        foreach (ProductSaveIdentity identity in existingProducts)
        {
            if (identity == null)
                continue;

            identity.gameObject.SetActive(false);
            Object.Destroy(identity.gameObject);
        }

        if (playerInteractor != null)
            playerInteractor.ClearHeldItemReference();

        Physics.SyncTransforms();

        Dictionary<string, PickupItem> restoredItems = new();

        foreach (SavedProduct saved in data.products)
        {
            if (saved == null ||
                string.IsNullOrEmpty(saved.objectId))
            {
                Debug.LogWarning(
                    "ProductSaveRestorer: пропущен товар с пустым ID."
                );

                continue;
            }

            if (restoredItems.ContainsKey(saved.objectId))
            {
                Debug.LogWarning(
                    $"ProductSaveRestorer: повторяющийся ID: {saved.objectId}"
                );

                continue;
            }

            if (!HasValidData(saved))
            {
                Debug.LogWarning(
                    $"ProductSaveRestorer: повреждены данные товара: " +
                    $"{saved.objectId}"
                );

                continue;
            }

            GameObject product = GameObject.CreatePrimitive(
                PrimitiveType.Cube
            );

            product.name = "Product_Restored";

            product.transform.SetPositionAndRotation(
                new Vector3(
                    saved.position[0],
                    saved.position[1],
                    saved.position[2]
                ),
                new Quaternion(
                    saved.rotation[0],
                    saved.rotation[1],
                    saved.rotation[2],
                    saved.rotation[3]
                )
            );

            product.transform.localScale = new Vector3(
                saved.scale[0],
                saved.scale[1],
                saved.scale[2]
            );

            Renderer renderer =
                product.GetComponent<Renderer>();

            if (renderer != null)
            {
                Color savedColor = new Color(
                    saved.color[0],
                    saved.color[1],
                    saved.color[2],
                    saved.color[3]
                );

                ApplyUrpProductMaterial(
                    renderer,
                    savedColor
                );
            }

            Rigidbody rb = product.AddComponent<Rigidbody>();
            rb.mass = 1f;

            PickupItem pickup =
                product.AddComponent<PickupItem>();

            ProductSaveIdentity identity =
                product.AddComponent<ProductSaveIdentity>();

            identity.RestoreId(saved.objectId);

            ProductLabel label =
                product.AddComponent<ProductLabel>();

            if (saved.isLabeled && saved.slotNumber > 0)
                label.RestoreNumber(saved.slotNumber);

            rb.useGravity = saved.useGravity;
            rb.isKinematic = saved.isKinematic;

            if (!saved.isKinematic)
            {
                rb.linearVelocity = new Vector3(
                    saved.linearVelocity[0],
                    saved.linearVelocity[1],
                    saved.linearVelocity[2]
                );

                rb.angularVelocity = new Vector3(
                    saved.angularVelocity[0],
                    saved.angularVelocity[1],
                    saved.angularVelocity[2]
                );
            }

            restoredItems.Add(saved.objectId, pickup);
            restoredLabels.Add(label);
        }

        if (data.player != null &&
            !string.IsNullOrEmpty(data.player.heldProductId))
        {
            if (restoredItems.TryGetValue(
                data.player.heldProductId,
                out PickupItem heldItem))
            {
                if (playerInteractor != null)
                {
                    if (!playerInteractor.RestoreHeldItem(heldItem))
                    {
                        Debug.LogWarning(
                            "ProductSaveRestorer: не удалось восстановить " +
                            "предмет в руках игрока."
                        );
                    }
                }
                else
                {
                    Debug.LogWarning(
                        "ProductSaveRestorer: PlayerInteractor не назначен."
                    );
                }
            }
            else
            {
                Debug.LogWarning(
                    "ProductSaveRestorer: не найден сохранённый предмет " +
                    "в руках игрока."
                );
            }
        }

        Physics.SyncTransforms();

        Debug.Log(
            $"ProductSaveRestorer: восстановлено товаров: " +
            $"{restoredItems.Count}, наклеек: {restoredLabels.Count}"
        );

        return true;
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
                "ProductSaveRestorer: не найден URP Lit/Simple Lit shader."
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

    private static bool HasValidData(SavedProduct saved)
    {
        if (saved.position == null || saved.position.Length < 3 ||
            saved.rotation == null || saved.rotation.Length < 4 ||
            saved.scale == null || saved.scale.Length < 3 ||
            saved.color == null || saved.color.Length < 4 ||
            saved.linearVelocity == null ||
            saved.linearVelocity.Length < 3 ||
            saved.angularVelocity == null ||
            saved.angularVelocity.Length < 3)
        {
            return false;
        }

        if (!AreFinite(saved.position) ||
            !AreFinite(saved.rotation) ||
            !AreFinite(saved.scale) ||
            !AreFinite(saved.color) ||
            !AreFinite(saved.linearVelocity) ||
            !AreFinite(saved.angularVelocity))
        {
            return false;
        }

        float rotationMagnitude =
            saved.rotation[0] * saved.rotation[0] +
            saved.rotation[1] * saved.rotation[1] +
            saved.rotation[2] * saved.rotation[2] +
            saved.rotation[3] * saved.rotation[3];

        return rotationMagnitude > 0.000001f;
    }

    private static bool AreFinite(float[] values)
    {
        foreach (float value in values)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                return false;
        }

        return true;
    }
}
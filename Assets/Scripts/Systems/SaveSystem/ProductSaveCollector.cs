
using System.Collections.Generic;
using UnityEngine;

public static class ProductSaveCollector
{
    public static List<SavedProduct> CaptureProducts()
    {
        List<SavedProduct> savedProducts = new();

        ProductSaveIdentity[] identities =
            Object.FindObjectsByType<ProductSaveIdentity>();

        foreach (ProductSaveIdentity identity in identities)
        {
            if (identity == null)
                continue;

            identity.EnsureId();

            GameObject product = identity.gameObject;

            SavedProduct saved = new SavedProduct
            {
                objectId = identity.ObjectId
            };

            // Положение, поворот и масштаб в мировых координатах.
            Vector3 position = product.transform.position;
            Quaternion rotation = product.transform.rotation;
            Vector3 scale = product.transform.lossyScale;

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

            saved.scale = new float[]
            {
                scale.x,
                scale.y,
                scale.z
            };

            // Цвет основного товара.
            Renderer productRenderer =
                product.GetComponent<Renderer>();

            Color color = Color.white;

            if (productRenderer != null &&
                productRenderer.sharedMaterial != null)
            {
                Material material = productRenderer.sharedMaterial;

                if (material.HasProperty("_BaseColor"))
                    color = material.GetColor("_BaseColor");
                else if (material.HasProperty("_Color"))
                    color = material.GetColor("_Color");
            }

            saved.color = new float[]
            {
                color.r,
                color.g,
                color.b,
                color.a
            };

            // Состояние наклейки.
            ProductLabel label =
                product.GetComponent<ProductLabel>();

            if (label != null)
            {
                saved.isLabeled = label.IsLabeled;
                saved.slotNumber = label.SlotNumber;
            }

            // Состояние подбора.
            PickupItem pickup =
                product.GetComponent<PickupItem>();

            saved.isHeld = pickup != null && pickup.IsHeld;

            // Физические параметры.
            Rigidbody rb = product.GetComponent<Rigidbody>();

            if (rb != null)
            {
                saved.linearVelocity = new float[]
                {
                    rb.linearVelocity.x,
                    rb.linearVelocity.y,
                    rb.linearVelocity.z
                };

                saved.angularVelocity = new float[]
                {
                    rb.angularVelocity.x,
                    rb.angularVelocity.y,
                    rb.angularVelocity.z
                };

                saved.isKinematic = rb.isKinematic;
                saved.useGravity = rb.useGravity;
            }

            savedProducts.Add(saved);
        }

        Debug.Log(
            $"ProductSaveCollector: собрано товаров: {savedProducts.Count}"
        );

        return savedProducts;
    }
}


using System;
using UnityEngine;

public class ProductSaveIdentity : MonoBehaviour
{
    [SerializeField]
    private string objectId;

    public string ObjectId => objectId;

    private void Awake()
    {
        EnsureId();
    }

    public void EnsureId()
    {
        if (string.IsNullOrEmpty(objectId))
        {
            GenerateNewId();
        }
    }

    public void GenerateNewId()
    {
        objectId = "product_" + Guid.NewGuid().ToString("N");
    }

    public void RestoreId(string savedId)
    {
        if (string.IsNullOrEmpty(savedId))
        {
            Debug.LogError(
                $"ProductSaveIdentity: пустой ID у {gameObject.name}"
            );
            return;
        }

        objectId = savedId;
    }
}

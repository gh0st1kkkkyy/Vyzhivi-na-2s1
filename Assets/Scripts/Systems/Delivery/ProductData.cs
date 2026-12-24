using System;

[Serializable]
public class ProductData
{
    public string productId;
    public string orderId;

    public ProductType productType;

    public int assignedCell;
    public bool isScanned;
    public bool isPlaced;

    public ProductData(string productId, string orderId, ProductType type)
    {
        this.productId = productId;
        this.orderId = orderId;
        productType = type;

        assignedCell = 0;
        isScanned = false;
        isPlaced = false;
    }
}

public enum ProductType
{
    SmallBox,
    MediumBox,
    LargeBox,
    Package,
    Oversized
}
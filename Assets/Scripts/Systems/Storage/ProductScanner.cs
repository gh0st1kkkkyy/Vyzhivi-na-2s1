
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(AudioSource))]
public class ProductScanner : MonoBehaviour
{
    [Header("References")]
    public Camera playerCamera;
    public StorageSlotManager slotManager;

    [Header("Scanner Settings")]
    public float scanDistance = 3f;

    [Header("Scan Sound")]
    [SerializeField] private AudioClip scanSound;
    [Range(0f, 1f)]
    [SerializeField] private float scanVolume = 0.7f;

    private AudioSource audioSource;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        audioSource.volume = 1f;
    }

    private void Update()
    {
        if (Mouse.current == null)
            return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
            TryScanProduct();
    }

    private void TryScanProduct()
    {
        if (playerCamera == null || slotManager == null)
            return;

        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        if (!Physics.Raycast(ray, out RaycastHit hit, scanDistance))
            return;

        ProductLabel product =
            hit.collider.GetComponentInParent<ProductLabel>();

        if (product == null)
            return;

        if (product.IsLabeled)
        {
            Debug.Log("Этот товар уже отсканирован!");
            return;
        }

        if (!slotManager.TryGetFreeSlot(out int slotNumber))
            return;

        product.SetNumber(slotNumber);

        if (product.IsLabeled)
        {
            ProductScanningManager manager =
                FindAnyObjectByType<ProductScanningManager>();

            if (manager != null)
                manager.RegisterScanned(product);

            // Звук только после успешного сканирования.
            if (scanSound != null)
                audioSource.PlayOneShot(scanSound, scanVolume);
        }
    }
}

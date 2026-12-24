
using UnityEngine;
using UnityEngine.InputSystem;
using System;

public class PlayerInteractor : MonoBehaviour
{
    [Header("Interaction Settings")]
    public float interactionDistance = 3f;

    [Header("References")]
    public Camera playerCamera;
    public Transform heldItemAnchor;

    [Header("Rotation Settings")]
    public float rotationSensitivity = 0.3f;

    [Header("Throw Settings")]
    public float throwForce = 7f;

    private PickupItem heldItem;

    public bool IsRotating { get; private set; }

    public event Action OnItemPickedUp;
    public event Action OnContainerSpilled;
    public event Action OnItemPlaced;
    public event Action OnCustomerServed;

    public PickupItem HeldItem => heldItem;

    private void Update()
    {
        if (Keyboard.current == null || Mouse.current == null)
            return;

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (heldItem != null)
                DropItem();
            else
                TryInteract();
        }

        if (Keyboard.current.qKey.wasPressedThisFrame)
            ThrowItem();

        if (Keyboard.current.fKey.wasPressedThisFrame)
            PlaceItem();

        if (Keyboard.current.rKey.wasPressedThisFrame && heldItem != null)
            IsRotating = !IsRotating;

        if (IsRotating && heldItem != null)
            RotateItem();

        if (Keyboard.current.uKey.wasPressedThisFrame && heldItem != null)
        {
            ContainerContents container =
                heldItem.GetComponent<ContainerContents>();

            if (container != null && !container.IsEmpty)
            {
                container.SpillContents();

                if (container.IsEmpty)
                    OnContainerSpilled?.Invoke();
            }
        }

        if (Keyboard.current.gKey.wasPressedThisFrame)
            TryGiveProductToCustomer();
    }

    private void TryGiveProductToCustomer()
    {
        if (heldItem == null)
        {
            Debug.Log("Сначала возьми товар в руки!");
            return;
        }

        ProductLabel product =
            heldItem.GetComponent<ProductLabel>();

        if (product == null || !product.IsLabeled)
        {
            Debug.Log("Этот товар ещё не отсканирован!");
            return;
        }

        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        if (!Physics.Raycast(
            ray,
            out RaycastHit hit,
            interactionDistance))
        {
            return;
        }

        CustomerMovement customer =
            hit.collider.GetComponentInParent<CustomerMovement>();

        if (customer == null)
            return;

        if (customer.TryReceiveProduct(product))
        {
            OnCustomerServed?.Invoke();

            heldItem = null;
            IsRotating = false;
        }
    }

    private void TryInteract()
    {
        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        RaycastHit[] hits = Physics.RaycastAll(
            ray,
            interactionDistance
        );

        System.Array.Sort(
            hits,
            (a, b) => a.distance.CompareTo(b.distance)
        );

        foreach (RaycastHit hit in hits)
        {
            PickupItem item =
                hit.collider.GetComponentInParent<PickupItem>();

            if (item != null)
            {
                heldItem = item;
                heldItem.PickUp(heldItemAnchor);

                if (heldItem.IsHeld &&
                    heldItem.GetComponent<ContainerContents>() != null)
                {
                    OnItemPickedUp?.Invoke();
                }

                return;
            }

            IInteractable interactable =
                hit.collider.GetComponentInParent<IInteractable>();

            if (interactable != null)
            {
                interactable.Interact();
                return;
            }
        }
    }

    private void RotateItem()
    {
        Vector2 mouseDelta = Mouse.current.delta.ReadValue();

        heldItem.transform.Rotate(
            Vector3.up,
            mouseDelta.x * rotationSensitivity,
            Space.World
        );

        heldItem.transform.Rotate(
            playerCamera.transform.right,
            -mouseDelta.y * rotationSensitivity,
            Space.World
        );
    }

    private void DropItem()
    {
        if (heldItem == null)
            return;

        IsRotating = false;
        heldItem.Drop();
        heldItem = null;
    }

    private void ThrowItem()
    {
        if (heldItem == null)
            return;

        IsRotating = false;

        heldItem.Throw(
            playerCamera.transform.forward,
            throwForce
        );

        heldItem = null;
    }

    private void PlaceItem()
    {
        if (heldItem == null)
            return;

        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            interactionDistance))
        {
            float offset =
                heldItem.GetPlacementOffset(hit.normal);

            Vector3 placementPosition =
                hit.point + hit.normal * offset;

            if (heldItem.TryPlace(
                placementPosition,
                heldItemAnchor))
            {
                heldItem = null;
                IsRotating = false;

                OnItemPlaced?.Invoke();
            }
            else
            {
                Debug.Log("Здесь недостаточно места для предмета!");
            }
        }
    }

    public bool RestoreHeldItem(PickupItem item)
    {
        if (item == null || heldItemAnchor == null)
            return false;

        if (heldItem != null)
        {
            Debug.LogWarning(
                "PlayerInteractor: в руках уже находится предмет!"
            );

            return false;
        }

        heldItem = item;
        heldItem.RestoreHeldState(heldItemAnchor);

        IsRotating = false;

        Debug.Log(
            $"Восстановлен предмет в руках: {item.gameObject.name}"
        );

        return true;
    }

    public void ClearHeldItemReference()
    {
        heldItem = null;
        IsRotating = false;
    }
}

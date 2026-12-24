
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PickupItem : MonoBehaviour
{
    private Rigidbody rb;
    private Collider[] itemColliders;
    private Renderer[] itemRenderers;

    private Transform originalParent;
    private Vector3 originalLocalScale;

    private bool isHeld;

    public bool IsHeld => isHeld;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        itemColliders = GetComponentsInChildren<Collider>();
        itemRenderers = GetComponentsInChildren<Renderer>();
    }

    public void PickUp(Transform holdAnchor)
    {
        if (isHeld || holdAnchor == null)
            return;

        originalParent = transform.parent;
        originalLocalScale = transform.localScale;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;
        rb.useGravity = false;

        foreach (Collider col in itemColliders)
            col.enabled = false;

        transform.SetParent(holdAnchor, false);

        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
        transform.localScale = originalLocalScale;

        isHeld = true;
    }

    // Восстановление предмета в руках после загрузки
    public void RestoreHeldState(Transform holdAnchor)
    {
        if (holdAnchor == null)
            return;

        originalParent = null;
        originalLocalScale = transform.localScale;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;
        rb.useGravity = false;

        foreach (Collider col in itemColliders)
            col.enabled = false;

        transform.SetParent(holdAnchor, false);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;

        isHeld = true;
    }

    private void RestoreParent()
    {
        Vector3 worldPosition = transform.position;
        Quaternion worldRotation = transform.rotation;

        transform.SetParent(originalParent, false);

        transform.position = worldPosition;
        transform.rotation = worldRotation;
        transform.localScale = originalLocalScale;

        isHeld = false;
        originalParent = null;
    }

    public void Drop()
    {
        if (!isHeld)
            return;

        RestoreParent();

        foreach (Collider col in itemColliders)
            col.enabled = true;

        rb.isKinematic = false;
        rb.useGravity = true;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
    }

    public void Place(Vector3 position)
    {
        Drop();
        transform.position = position;
    }

    public float GetPlacementOffset(Vector3 surfaceNormal)
    {
        Bounds bounds = GetItemBounds();
        Vector3 extents = bounds.extents;

        return Mathf.Abs(surfaceNormal.x) * extents.x +
               Mathf.Abs(surfaceNormal.y) * extents.y +
               Mathf.Abs(surfaceNormal.z) * extents.z;
    }

    public Bounds GetItemBounds()
    {
        Bounds bounds = new Bounds(transform.position, Vector3.zero);
        bool hasBounds = false;

        foreach (Renderer itemRenderer in itemRenderers)
        {
            if (!hasBounds)
            {
                bounds = itemRenderer.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(itemRenderer.bounds);
            }
        }

        return bounds;
    }

    public bool TryPlace(Vector3 position, Transform holdAnchor)
    {
        if (!isHeld)
            return false;

        Vector3 oldPosition = transform.position;
        Quaternion oldRotation = transform.rotation;

        transform.position = position;

        foreach (Collider col in itemColliders)
            col.enabled = true;

        Physics.SyncTransforms();

        bool blocked = false;

        foreach (Collider ownCollider in itemColliders)
        {
            if (!ownCollider.enabled || ownCollider.isTrigger)
                continue;

            Collider[] nearby = Physics.OverlapBox(
                ownCollider.bounds.center,
                ownCollider.bounds.extents,
                ownCollider.transform.rotation,
                Physics.AllLayers,
                QueryTriggerInteraction.Ignore
            );

            foreach (Collider other in nearby)
            {
                if (other == ownCollider ||
                    other.transform.IsChildOf(transform) ||
                    other.transform == transform)
                    continue;

                if (Physics.ComputePenetration(
                    ownCollider,
                    ownCollider.transform.position,
                    ownCollider.transform.rotation,
                    other,
                    other.transform.position,
                    other.transform.rotation,
                    out Vector3 direction,
                    out float distance))
                {
                    if (distance > 0.001f)
                    {
                        blocked = true;
                        break;
                    }
                }
            }

            if (blocked)
                break;
        }

        if (blocked)
        {
            transform.position = oldPosition;
            transform.rotation = oldRotation;

            foreach (Collider col in itemColliders)
                col.enabled = false;

            return false;
        }

        RestoreParent();

        rb.isKinematic = false;
        rb.useGravity = true;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        return true;
    }

    public void Throw(Vector3 direction, float force)
    {
        Drop();
        rb.AddForce(direction * force, ForceMode.Impulse);
    }
}

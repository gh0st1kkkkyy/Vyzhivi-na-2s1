
using UnityEngine;

public class CustomerIdleAnimation : MonoBehaviour
{
    [Header("Idle Animation")]
    public float bounceHeight = 0.045f;
    public float bounceSpeed = 2.5f;
    public float swayAngle = 4f;
    public float squashAmount = 0.045f;

    private Transform visualRoot;
    private Transform leftEye;
    private Transform rightEye;

    private Vector3 initialPosition;
    private Vector3 initialScale;

    private float randomOffset;
    private float blinkTimer;
    private float blinkDuration;
    private bool blinking;

    public void Initialize(
        Transform visual,
        Transform left,
        Transform right)
    {
        visualRoot = visual;
        leftEye = left;
        rightEye = right;

        initialPosition = visualRoot.localPosition;
        initialScale = visualRoot.localScale;

        randomOffset = Random.Range(0f, 10f);
        ScheduleBlink();
    }

    private void Update()
    {
        if (visualRoot == null)
            return;

        float time = Time.time + randomOffset;

        float wave = Mathf.Sin(time * bounceSpeed);

        float bounce = Mathf.Abs(wave) * bounceHeight;

        visualRoot.localPosition =
            initialPosition + Vector3.up * bounce;

        float sway = Mathf.Sin(time * bounceSpeed * 0.65f);

        visualRoot.localRotation =
            Quaternion.Euler(0f, sway * swayAngle, sway * 2f);

        float squash = Mathf.Abs(wave) * squashAmount;

        visualRoot.localScale = new Vector3(
            initialScale.x * (1f + squash),
            initialScale.y * (1f - squash),
            initialScale.z * (1f + squash)
        );

        UpdateBlink();
    }

    private void ScheduleBlink()
    {
        blinkTimer = Random.Range(2.5f, 5f);
        blinking = false;
    }

    private void UpdateBlink()
    {
        blinkTimer -= Time.deltaTime;

        if (blinkTimer <= 0f && !blinking)
        {
            blinking = true;
            blinkDuration = 0.13f;
        }

        if (!blinking)
            return;

        blinkDuration -= Time.deltaTime;

        float scaleY = blinkDuration > 0.06f ? 0.08f : 1f;

        if (leftEye != null)
            leftEye.localScale = new Vector3(0.14f, 0.18f * scaleY, 0.09f);

        if (rightEye != null)
            rightEye.localScale = new Vector3(0.14f, 0.18f * scaleY, 0.09f);

        if (blinkDuration <= 0f)
        {
            if (leftEye != null)
                leftEye.localScale = new Vector3(0.14f, 0.18f, 0.09f);

            if (rightEye != null)
                rightEye.localScale = new Vector3(0.14f, 0.18f, 0.09f);

            ScheduleBlink();
        }
    }
}

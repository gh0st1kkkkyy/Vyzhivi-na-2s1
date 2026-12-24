
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 4f;
    public float sprintSpeed = 6.5f;
    public float jumpHeight = 1.2f;
    public float gravity = -20f;

    [Header("Crouching")]
    public float standingHeight = 1.8f;
    public float crouchingHeight = 1.0f;
    public float crouchSpeed = 2.2f;
    public float crouchTransitionSpeed = 8f;

    [Header("Camera")]
    public Transform cameraHolder;
    public float standingCameraY = 1.6f;
    public float crouchingCameraY = 0.85f;

    private CharacterController controller;
    private Vector3 velocity;
    private float currentCameraY;

    private bool isCrouching;

    // Данные для системы сохранений
    public Vector3 Velocity => velocity;
    public bool IsCrouching => isCrouching;
    public float CurrentCameraY => currentCameraY;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        controller.height = standingHeight;
        controller.center = new Vector3(
            0f,
            standingHeight / 2f,
            0f
        );

        currentCameraY = standingCameraY;

        if (cameraHolder != null)
        {
            cameraHolder.localPosition = new Vector3(
                cameraHolder.localPosition.x,
                standingCameraY,
                cameraHolder.localPosition.z
            );
        }
    }

    private void Update()
    {
        Move();
    }

    private void Move()
    {
        if (Keyboard.current == null)
            return;

        bool grounded = controller.isGrounded;

        if (grounded && velocity.y < 0)
            velocity.y = -2f;

        // Приседание
        isCrouching = Keyboard.current.leftCtrlKey.isPressed;

        float targetHeight = isCrouching
            ? crouchingHeight
            : standingHeight;

        float targetCameraY = isCrouching
            ? crouchingCameraY
            : standingCameraY;

        controller.height = Mathf.Lerp(
            controller.height,
            targetHeight,
            crouchTransitionSpeed * Time.deltaTime
        );

        controller.center = new Vector3(
            0f,
            controller.height / 2f,
            0f
        );

        if (cameraHolder != null)
        {
            currentCameraY = Mathf.Lerp(
                currentCameraY,
                targetCameraY,
                crouchTransitionSpeed * Time.deltaTime
            );

            Vector3 cameraPosition = cameraHolder.localPosition;
            cameraPosition.y = currentCameraY;
            cameraHolder.localPosition = cameraPosition;
        }

        // Движение
        float x = 0f;
        float z = 0f;

        if (Keyboard.current.aKey.isPressed) x = -1f;
        if (Keyboard.current.dKey.isPressed) x = 1f;
        if (Keyboard.current.sKey.isPressed) z = -1f;
        if (Keyboard.current.wKey.isPressed) z = 1f;

        Vector3 direction =
            transform.right * x +
            transform.forward * z;

        direction = Vector3.ClampMagnitude(direction, 1f);

        // Скорость
        float speed;

        if (isCrouching)
        {
            speed = crouchSpeed;
        }
        else
        {
            speed = Keyboard.current.leftShiftKey.isPressed
                ? sprintSpeed
                : walkSpeed;
        }

        // Прыжок
        if (!isCrouching &&
            Keyboard.current.spaceKey.wasPressedThisFrame &&
            grounded)
        {
            velocity.y = Mathf.Sqrt(
                jumpHeight * -2f * gravity
            );
        }

        // Гравитация
        velocity.y += gravity * Time.deltaTime;

        Vector3 movement = direction * speed;
        movement.y = velocity.y;

        controller.Move(movement * Time.deltaTime);
    }

    // Восстановление состояния движения из сохранения
    public void RestoreMovementState(
        Vector3 savedVelocity,
        bool savedIsCrouching,
        float savedCameraY)
    {
        velocity = savedVelocity;
        isCrouching = savedIsCrouching;

        float targetHeight = savedIsCrouching
            ? crouchingHeight
            : standingHeight;

        controller.height = targetHeight;

        controller.center = new Vector3(
            0f,
            targetHeight / 2f,
            0f
        );

        currentCameraY = Mathf.Clamp(
            savedCameraY,
            crouchingCameraY,
            standingCameraY
        );

        if (cameraHolder != null)
        {
            Vector3 cameraPosition = cameraHolder.localPosition;
            cameraPosition.y = currentCameraY;
            cameraHolder.localPosition = cameraPosition;
        }
    }
}

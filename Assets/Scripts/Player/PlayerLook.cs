
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerLook : MonoBehaviour
{
    public float mouseSensitivity = 0.15f;
    public Transform playerBody;

    private float xRotation = 0f;
    private PlayerInteractor playerInteractor;
    private PauseMenuController pauseMenuController;

    public float XRotation => xRotation;

    private void Start()
    {
        playerInteractor = GetComponentInParent<PlayerInteractor>();
        pauseMenuController = FindAnyObjectByType<PauseMenuController>();

        if (pauseMenuController != null && pauseMenuController.IsPaused)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void Update()
    {
        // Не обрабатываем игровой ввод во время паузы.
        if (pauseMenuController != null && pauseMenuController.IsPaused)
            return;

        if (Mouse.current == null)
            return;

        // Возвращаем захват курсора только при клике вне паузы.
        if (Cursor.lockState != CursorLockMode.Locked &&
            Mouse.current.leftButton.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            return;
        }

        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        if (playerInteractor != null && playerInteractor.IsRotating)
            return;

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();

        float mouseX = mouseDelta.x * mouseSensitivity;
        float mouseY = mouseDelta.y * mouseSensitivity;

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -85f, 85f);

        transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);

        if (playerBody != null)
            playerBody.Rotate(Vector3.up * mouseX);
    }

    public void RestoreLook(float savedXRotation)
    {
        xRotation = Mathf.Clamp(savedXRotation, -85f, 85f);

        transform.localRotation =
            Quaternion.Euler(xRotation, 0f, 0f);
    }
}


using System.Collections.Generic;
using UnityEngine;

public class SaveManager : MonoBehaviour
{
    [Header("Save Settings")]
    [Range(1, 3)]
    public int selectedSlot = 1;

    [Header("Game Managers")]
    public GameClock gameClock;
    public EconomyManager economyManager;
    public ShiftCounterManager shiftCounterManager;
    public ShiftPerformanceManager performanceManager;
    public StorageSlotManager storageSlotManager;
    public ProductScanningManager productScanningManager;
    public DeliveryTruckManager deliveryTruckManager;
    public CustomerManager customerManager;
    public VerityTutorial verityTutorial;

    [Header("Player References")]
    public Transform playerTransform;
    public PlayerInteractor playerInteractor;
    public PlayerLook playerLook;
    public PlayerMovement playerMovement;

    public void SaveCurrentSlot()
    {
        SaveToSlot(selectedSlot);
    }

    public void SaveToSlot(int slot)
    {
        if (slot < 1 || slot > SaveSystem.MaxSlots)
        {
            Debug.LogError("Неверный номер слота!");
            return;
        }

        if (!ValidateReferences())
            return;

        SaveData data = new SaveData();

        data.slotNumber = slot;
        data.saveName = $"Сохранение {slot}";

        data.products = ProductSaveCollector.CaptureProducts();

        data.occupiedSlots = storageSlotManager.GetOccupiedSlots();

        data.gameHour = gameClock.CurrentHour;
        data.gameMinute = gameClock.CurrentMinute;
        data.gameClockTimer = gameClock.GetTimer();

        data.balance = economyManager.Balance;

        data.dayShiftCount = shiftCounterManager.DayShiftCount;
        data.nightShiftCount = shiftCounterManager.NightShiftCount;
        data.isNightShift = shiftCounterManager.IsNightShift;

        data.errorsThisWeek = performanceManager.ErrorsThisWeek;
        data.currentDay = performanceManager.CurrentDay;

        data.scanning = productScanningManager.CaptureState();

        data.delivery = deliveryTruckManager.CaptureState();

        data.customer = customerManager != null
            ? customerManager.CaptureState()
            : new SavedCustomer();

        if (verityTutorial != null)
            verityTutorial.CaptureSaveData(data);

        data.player = new SavedPlayer();

        Vector3 playerPosition = playerTransform.position;
        Quaternion playerRotation = playerTransform.rotation;

        data.player.position = new float[]
        {
            playerPosition.x,
            playerPosition.y,
            playerPosition.z
        };

        data.player.rotation = new float[]
        {
            playerRotation.x,
            playerRotation.y,
            playerRotation.z,
            playerRotation.w
        };

        data.player.cameraRotationX = playerLook.XRotation;
        data.player.isCrouching = playerMovement.IsCrouching;
        data.player.currentCameraY = playerMovement.CurrentCameraY;

        Vector3 velocity = playerMovement.Velocity;

        data.player.velocity = new float[]
        {
            velocity.x,
            velocity.y,
            velocity.z
        };

        ProductSaveIdentity heldIdentity = null;

        if (playerInteractor.HeldItem != null)
        {
            heldIdentity =
                playerInteractor.HeldItem.GetComponent<ProductSaveIdentity>();
        }

        data.player.heldProductId =
            heldIdentity != null ? heldIdentity.ObjectId : "";

        try
        {
            SaveSystem.Save(slot, data);

            selectedSlot = slot;

            Debug.Log(
                $"Игра сохранена в слот {slot}. " +
                $"Время: {data.gameHour:00}:{data.gameMinute:00}, " +
                $"Баланс: {data.balance} ₽, " +
                $"Товаров: {data.products.Count}, " +
                $"Занятых ячеек: {data.occupiedSlots.Count}, " +
                $"Поставка активна: {data.delivery.deliveryActive}."
            );
        }
        catch (System.Exception exception)
        {
            Debug.LogError(
                "Не удалось сохранить игру: " + exception.Message
            );
        }
    }

    public bool LoadCoreState(int slot)
    {
        if (slot < 1 || slot > SaveSystem.MaxSlots)
        {
            Debug.LogError("Неверный номер слота!");
            return false;
        }

        if (!ValidateReferences())
            return false;

        SaveData data = SaveSystem.Load(slot);

        if (data == null)
        {
            Debug.LogWarning(
                $"В слоте {slot} нет доступного сохранения."
            );

            return false;
        }

        if (data.player == null ||
            data.player.position == null ||
            data.player.position.Length < 3 ||
            data.player.rotation == null ||
            data.player.rotation.Length < 4)
        {
            Debug.LogError("Повреждены данные игрока в сохранении.");
            return false;
        }

        gameClock.RestoreTime(
            data.gameHour,
            data.gameMinute,
            data.gameClockTimer
        );

        economyManager.RestoreBalance(data.balance);

        shiftCounterManager.RestoreState(
            data.dayShiftCount,
            data.nightShiftCount,
            data.isNightShift
        );

        performanceManager.RestoreState(
            data.errorsThisWeek,
            data.currentDay
        );

        playerTransform.SetPositionAndRotation(
            new Vector3(
                data.player.position[0],
                data.player.position[1],
                data.player.position[2]
            ),
            new Quaternion(
                data.player.rotation[0],
                data.player.rotation[1],
                data.player.rotation[2],
                data.player.rotation[3]
            )
        );

        playerLook.RestoreLook(data.player.cameraRotationX);

        Vector3 savedVelocity = Vector3.zero;

        if (data.player.velocity != null &&
            data.player.velocity.Length >= 3)
        {
            savedVelocity = new Vector3(
                data.player.velocity[0],
                data.player.velocity[1],
                data.player.velocity[2]
            );
        }

        playerMovement.RestoreMovementState(
            savedVelocity,
            data.player.isCrouching,
            data.player.currentCameraY
        );

        Physics.SyncTransforms();

        storageSlotManager.ClearOccupiedSlots();

        if (data.occupiedSlots != null)
        {
            storageSlotManager.RestoreOccupiedSlots(
                data.occupiedSlots
            );
        }

        if (data.delivery != null)
        {
            if (!deliveryTruckManager.RestoreState(data.delivery))
            {
                Debug.LogError(
                    "Не удалось восстановить состояние поставки."
                );

                return false;
            }
        }

        if (!ProductSaveRestorer.RestoreProducts(
            data,
            playerInteractor,
            out List<ProductLabel> restoredLabels))
        {
            Debug.LogError(
                "Не удалось восстановить товары."
            );

            return false;
        }

        if (customerManager != null && data.customer != null)
        {
            if (!customerManager.RestoreState(data.customer))
            {
                Debug.LogError(
                    "Не удалось восстановить состояние клиента."
                );

                return false;
            }
        }

        if (data.scanning != null)
        {
            productScanningManager.RestoreState(
                data.scanning,
                restoredLabels
            );
        }
        else
        {
            productScanningManager.ClearScanningState();
        }

        if (verityTutorial != null)
            verityTutorial.RestoreSaveData(data);

        selectedSlot = slot;

        Debug.Log(
            $"Сохранение из слота {slot} восстановлено. " +
            $"Время: {data.gameHour:00}:{data.gameMinute:00}. " +
            $"Товаров: {restoredLabels.Count}."
        );

        return true;
    }

    public void DeleteSlot(int slot)
    {
        if (slot < 1 || slot > SaveSystem.MaxSlots)
        {
            Debug.LogError("Неверный номер слота!");
            return;
        }

        SaveSystem.Delete(slot);
    }

    public SaveSlotInfo GetSlotInfo(int slot)
    {
        return SaveSystem.GetSlotInfo(slot);
    }

    private bool ValidateReferences()
    {
        if (gameClock == null ||
            economyManager == null ||
            shiftCounterManager == null ||
            performanceManager == null ||
            storageSlotManager == null ||
            productScanningManager == null ||
            deliveryTruckManager == null ||
            playerTransform == null ||
            playerInteractor == null ||
            playerLook == null ||
            playerMovement == null)
        {
            Debug.LogError(
                "SaveManager: назначены не все игровые менеджеры " +
                "или ссылки на игрока!"
            );

            return false;
        }

        return true;
    }
}

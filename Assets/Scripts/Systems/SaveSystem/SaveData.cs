
using System;
using System.Collections.Generic;

[Serializable]
public class SaveData
{
    public int saveVersion = 1;
    public int slotNumber;

    public string saveName;
    public string saveDate;

    public int gameHour;
    public int gameMinute;
    public float gameClockTimer;

    public int balance;

    public int dayShiftCount;
    public int nightShiftCount;
    public bool isNightShift;

    public int errorsThisWeek;
    public int currentDay;

    public List<int> occupiedSlots = new();

    public List<SavedProduct> products = new();

    public SavedDelivery delivery = new();

    public SavedCustomer customer = new();

    public SavedPlayer player = new();

    public SavedScanning scanning = new();

    public bool firstDayTutorialCompleted;
    public bool firstNightTutorialCompleted;

    public bool firstDayTutorialStarted;
    public bool firstNightTutorialStarted;

    public int firstDayTutorialStep;
    public int firstNightTutorialStep;
}

[Serializable]
public class SavedProduct
{
    public string objectId;

    public int slotNumber;
    public bool isLabeled;
    public bool isHeld;

    public float[] position = new float[3];
    public float[] rotation = new float[4];
    public float[] scale = new float[3];
    public float[] color = new float[4];

    public float[] linearVelocity = new float[3];
    public float[] angularVelocity = new float[3];

    public bool isKinematic;
    public bool useGravity;
}

[Serializable]
public class SavedDelivery
{
    public bool deliveryActive;
    public bool returningBoxes;

    public int totalItems;
    public int remainingGameMinutes;

    public int lastDeliveryDay;
    public int lastDeliveryHour;

    public List<SavedTruckItem> items = new();
}

[Serializable]
public class SavedTruckItem
{
    public bool isUnpacked;
    public bool hasLeftCargoZone;
    public bool isReturned;
    public bool contentsEmpty;
}

[Serializable]
public class SavedCustomer
{
    public bool exists;

    public int requestedSlotNumber;
    public int state;

    public int waitStartHour;
    public int waitStartMinute;

    public int minutesUntilSpawn;

    public int customerType;
    public bool isNightShift;
    public bool waitingForFirstScan;
    public bool spawnTimerActive;

    public float[] position = new float[3];
    public float[] rotation = new float[4];
}

[Serializable]
public class SavedPlayer
{
    public float[] position = new float[3];
    public float[] rotation = new float[4];

    public float cameraRotationX;
    public float currentCameraY;

    public float[] velocity = new float[3];

    public bool isCrouching;

    public string heldProductId;
}

[Serializable]
public class SavedScanning
{
    public bool timerActive;
    public int remainingGameMinutes;

    public int startHour;
    public int startMinute;

    public bool hasScannedAnyProduct;

    public List<int> availableScannedSlots = new();
}

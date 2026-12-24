
using UnityEngine;
using UnityEditor;

public class OzonTruckHierarchyGenerator : Editor
{
    [MenuItem("Tools/Ozon Truck/Create Full Hierarchy")]
    public static void CreateHierarchy()
    {
        GameObject truck = GameObject.Find("Ozon_Truck");

        if (truck == null)
            truck = new GameObject("Ozon_Truck");

        // Шасси
        Add(truck, "Chassis", PrimitiveType.Cube);

        // Кабина
        GameObject cabin = AddEmpty(truck, "Cabin");

        Add(cabin, "Cabin_Body", PrimitiveType.Cube);
        Add(cabin, "Windshield", PrimitiveType.Cube);
        Add(cabin, "Window_Left", PrimitiveType.Cube);
        Add(cabin, "Window_Right", PrimitiveType.Cube);
        Add(cabin, "Headlight_Left", PrimitiveType.Cube);
        Add(cabin, "Headlight_Right", PrimitiveType.Cube);
        Add(cabin, "Grille", PrimitiveType.Cube);
        Add(cabin, "Bumper", PrimitiveType.Cube);

        GameObject mirrors = AddEmpty(cabin, "Mirrors");
        Add(mirrors, "Mirror_Left", PrimitiveType.Cube);
        Add(mirrors, "Mirror_Right", PrimitiveType.Cube);

        // Грузовой кузов
        GameObject cargo = AddEmpty(truck, "Cargo_Body");

        Add(cargo, "Cargo_Floor", PrimitiveType.Cube);
        Add(cargo, "Cargo_Roof", PrimitiveType.Cube);
        Add(cargo, "Cargo_Left", PrimitiveType.Cube);
        Add(cargo, "Cargo_Right", PrimitiveType.Cube);
        Add(cargo, "Cargo_Front", PrimitiveType.Cube);

        GameObject frame = AddEmpty(cargo, "Cargo_Back_Frame");

        Add(frame, "Cargo_Back_Up", PrimitiveType.Cube);
        Add(frame, "Cargo_Back_Bottom", PrimitiveType.Cube);
        Add(frame, "Cargo_Back_Left", PrimitiveType.Cube);
        Add(frame, "Cargo_Back_Right", PrimitiveType.Cube);

        // Задние двери
        GameObject doors = AddEmpty(truck, "Rear_Doors");

        GameObject leftHinge = AddEmpty(doors, "DoorLeft_Hinge");
        Add(leftHinge, "Door_Left", PrimitiveType.Cube);

        GameObject rightHinge = AddEmpty(doors, "DoorRight_Hinge");
        Add(rightHinge, "Door_Right", PrimitiveType.Cube);

        // Колёса
        GameObject wheels = AddEmpty(truck, "Wheels");

        Add(wheels, "Wheel_Front_Left", PrimitiveType.Cylinder);
        Add(wheels, "Wheel_Front_Right", PrimitiveType.Cylinder);
        Add(wheels, "Wheel_Rear_Left", PrimitiveType.Cylinder);
        Add(wheels, "Wheel_Rear_Right", PrimitiveType.Cylinder);

        // Детали
        GameObject details = AddEmpty(truck, "Details");

        Add(details, "Ozon_Logo_Left", PrimitiveType.Quad);
        Add(details, "Ozon_Logo_Right", PrimitiveType.Quad);

        Add(details, "License_Plate_Front", PrimitiveType.Cube);
        Add(details, "License_Plate_Back", PrimitiveType.Cube);
        Add(details, "Rear_Step", PrimitiveType.Cube);

        Add(details, "Door_Handle_Left", PrimitiveType.Cube);
        Add(details, "Door_Handle_Right", PrimitiveType.Cube);

        Add(details, "Rear_Lights_Left", PrimitiveType.Cube);
        Add(details, "Rear_Lights_Right", PrimitiveType.Cube);

        Add(details, "Fuel_Cap", PrimitiveType.Cylinder);

        GameObject mudguards = AddEmpty(details, "Mudguards");

        AddEmpty(mudguards, "Mudguard_FL");
        AddEmpty(mudguards, "Mudguard_FR");
        AddEmpty(mudguards, "Mudguard_RL");
        AddEmpty(mudguards, "Mudguard_RR");

        // Внутренность кузова
        GameObject interior = AddEmpty(truck, "Cargo_Interior");

        Add(interior, "Interior_Floor", PrimitiveType.Cube);
        Add(interior, "Interior_Ceiling", PrimitiveType.Cube);
        Add(interior, "Interior_Left_Wall", PrimitiveType.Cube);
        Add(interior, "Interior_Right_Wall", PrimitiveType.Cube);

        AddEmpty(interior, "Products");

        EditorUtility.SetDirty(truck);

        Debug.Log("Иерархия Ozon Truck создана!");
        Selection.activeGameObject = truck;
    }

    private static GameObject AddEmpty(GameObject parent, string name)
    {
        GameObject obj = FindObject(name);

        if (obj == null)
            obj = new GameObject(name);

        if (obj.transform.parent != parent.transform)
            obj.transform.SetParent(parent.transform, true);

        return obj;
    }

    private static GameObject Add(
        GameObject parent,
        string name,
        PrimitiveType type)
    {
        GameObject obj = FindObject(name);

        if (obj == null)
        {
            obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            obj.transform.SetParent(parent.transform, false);
        }
        else if (obj.transform.parent != parent.transform)
        {
            obj.transform.SetParent(parent.transform, true);
        }

        return obj;
    }

    private static GameObject FindObject(string name)
    {
        GameObject[] objects =
            Object.FindObjectsByType<GameObject>();

        foreach (GameObject obj in objects)
        {
            if (obj.name == name &&
                obj.scene.IsValid() &&
                obj.scene.isLoaded)
            {
                return obj;
            }
        }

        return null;
    }
}

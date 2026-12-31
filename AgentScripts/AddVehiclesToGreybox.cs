using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Unity.Cinemachine;
using DoNumberi.Vehicles;

public static class AddVehiclesToGreybox
{
    private const string ScenePath = "Assets/_Project/Scenes/Greybox_Playground.unity";
    private const string VehiclesDataFolder = "Assets/_Project/Data/Vehicles";
    private const string MaterialsFolder = "Assets/_Project/Materials/Greybox";
    private const string PrefabsFolder = "Assets/_Project/Prefabs/Vehicles";

    public static string BuildAll()
    {
        EnsureFolder("Assets/_Project/Data");
        EnsureFolder(VehiclesDataFolder);
        EnsureFolder(MaterialsFolder);
        EnsureFolder(PrefabsFolder);

        // 1. Create VehicleSO assets
        VehicleSO scootySO = CreateOrUpdateVehicleSO(
            "veh_scooty", "Scooty", VehiclePhysicsClass.TwoWheeler, true, 70000, 10, 12000, 14f, 18f, 110f, false);
        VehicleSO erickshawSO = CreateOrUpdateVehicleSO(
            "veh_erickshaw", "E-Rickshaw", VehiclePhysicsClass.ThreeWheeler, false, 0, 16, 25000, 10f, 14f, 105f, false);
        VehicleSO hatchbackSO = CreateOrUpdateVehicleSO(
            "veh_hatchback", "Hatchback", VehiclePhysicsClass.FourWheeler, true, 650000, 24, 50000, 18f, 14f, 82f, true);

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // Clean previous vehicle test group if re-running
        GameObject oldGroup = GameObject.Find("--- VEHICLES ---");
        if (oldGroup != null) Object.DestroyImmediate(oldGroup);
        GameObject group = new GameObject("--- VEHICLES ---");

        // Materials
        Material matRoad = GetOrCreateMaterial("Mat_AsphaltRoad", new Color(0.20f, 0.21f, 0.23f), 0.16f);
        Material matScooty = GetOrCreateMaterial("Mat_Veh_Scooty", new Color(0.18f, 0.48f, 0.88f), 0.72f);
        Material matERickshaw = GetOrCreateMaterial("Mat_Veh_ERickshaw", new Color(0.12f, 0.62f, 0.56f), 0.58f);
        Material matHatch = GetOrCreateMaterial("Mat_Veh_Hatchback", new Color(0.76f, 0.79f, 0.82f), 0.75f);
        Material matTire = GetOrCreateMaterial("Mat_Veh_Tire", new Color(0.10f, 0.10f, 0.12f), 0.18f);
        Material matGlass = GetOrCreateMaterial("Mat_Veh_Glass", new Color(0.14f, 0.22f, 0.30f), 0.90f);
        Material matLight = GetOrCreateMaterial("Mat_Veh_Headlight", new Color(1.0f, 0.96f, 0.78f), 0.85f);

        // Wide asphalt test road behind spawn (Z = -12, 60m wide x 14m deep, flush with Y = 0)
        GameObject road = GameObject.CreatePrimitive(PrimitiveType.Cube);
        road.name = "Test_Road_Strip";
        road.transform.SetParent(group.transform, false);
        road.transform.position = new Vector3(0f, -0.495f, -12f);
        road.transform.localScale = new Vector3(60f, 1f, 14f);
        road.GetComponent<Renderer>().sharedMaterial = matRoad;
        road.isStatic = true;

        // Spawn all 3 vehicles side-by-side right behind spawn facing down the open road / alley!
        GameObject scooty = BuildScooty(group.transform, new Vector3(-4.2f, 0.05f, -8.5f), scootySO, matScooty, matTire, matLight);
        GameObject erickshaw = BuildERickshaw(group.transform, new Vector3(0f, 0.05f, -9.0f), erickshawSO, matERickshaw, matTire, matGlass, matLight);
        GameObject hatchback = BuildHatchback(group.transform, new Vector3(5.2f, 0.05f, -9.0f), hatchbackSO, matHatch, matTire, matGlass, matLight);

        // Save prefabs
        PrefabUtility.SaveAsPrefabAssetAndConnect(scooty, $"{PrefabsFolder}/Vehicle_Scooty.prefab", InteractionMode.AutomatedAction);
        PrefabUtility.SaveAsPrefabAssetAndConnect(erickshaw, $"{PrefabsFolder}/Vehicle_ERickshaw.prefab", InteractionMode.AutomatedAction);
        PrefabUtility.SaveAsPrefabAssetAndConnect(hatchback, $"{PrefabsFolder}/Vehicle_Hatchback.prefab", InteractionMode.AutomatedAction);

        // Widen prompt text so "[F] Drive E-Rickshaw   |   [E] Ride (Passenger)" fits cleanly
        Text promptTxt = GameObject.Find("Prompt_Text")?.GetComponent<Text>();
        if (promptTxt != null)
        {
            promptTxt.rectTransform.sizeDelta = new Vector2(820f, 44f);
        }

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        return "Built 3-class greybox vehicles (Scooty 2W, E-Rickshaw 3W, Hatchback 4W), VehicleSO assets, Third-Person CinemachineCameras, Driver [F] / Passenger [E] seats, and asphalt test road!";
    }

    private static GameObject BuildScooty(
        Transform parent, Vector3 pos, VehicleSO so, Material bodyMat, Material tireMat, Material lightMat)
    {
        GameObject root = new GameObject("Vehicle_Scooty");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;

        BoxCollider col = root.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.62f, 0f);
        col.size = new Vector3(0.75f, 1.24f, 1.85f);

        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = 140f;

        GameObject mesh = new GameObject("BodyMesh");
        mesh.transform.SetParent(root.transform, false);

        CreatePart("Chassis", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.48f, -0.05f), Vector3.zero, new Vector3(0.46f, 0.36f, 1.55f), bodyMat);
        CreatePart("FrontShield", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.78f, 0.56f), new Vector3(-12f, 0f, 0f), new Vector3(0.50f, 0.56f, 0.22f), bodyMat);
        CreatePart("Handlebar", PrimitiveType.Cylinder, mesh.transform, new Vector3(0f, 1.06f, 0.52f), new Vector3(0f, 0f, 90f), new Vector3(0.06f, 0.38f, 0.06f), tireMat);
        CreatePart("Seat", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.74f, -0.22f), Vector3.zero, new Vector3(0.38f, 0.14f, 0.76f), tireMat);
        CreatePart("Headlight", PrimitiveType.Sphere, mesh.transform, new Vector3(0f, 0.92f, 0.66f), Vector3.zero, new Vector3(0.18f, 0.14f, 0.12f), lightMat);
        CreatePart("Wheel_F", PrimitiveType.Cylinder, mesh.transform, new Vector3(0f, 0.26f, 0.62f), new Vector3(0f, 0f, 90f), new Vector3(0.52f, 0.09f, 0.52f), tireMat);
        CreatePart("Wheel_R", PrimitiveType.Cylinder, mesh.transform, new Vector3(0f, 0.26f, -0.58f), new Vector3(0f, 0f, 90f), new Vector3(0.52f, 0.09f, 0.52f), tireMat);

        Transform driverSeat = CreateMarker("SeatPoint", root.transform, new Vector3(0f, 0.02f, -0.02f));
        Transform passengerSeat = CreateMarker("PassengerSeatPoint", root.transform, new Vector3(0f, 0.04f, -0.45f));
        Transform exit = CreateMarker("ExitPoint", root.transform, new Vector3(-1.15f, 0.1f, 0f));
        CinemachineCamera cam = CreateVehicleCamera(root.transform, new Vector3(0f, 2.5f, -4.8f), new Vector3(14f, 0f, 0f));

        TwoWheelerController ctrl = root.AddComponent<TwoWheelerController>();
        ctrl.SetReferences(so, mesh.transform, driverSeat, passengerSeat, exit, cam);
        return root;
    }

    private static GameObject BuildERickshaw(
        Transform parent, Vector3 pos, VehicleSO so, Material bodyMat, Material tireMat, Material glassMat, Material lightMat)
    {
        GameObject root = new GameObject("Vehicle_ERickshaw");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;

        BoxCollider col = root.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.92f, 0f);
        col.size = new Vector3(1.25f, 1.84f, 2.75f);

        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = 340f;

        GameObject mesh = new GameObject("BodyMesh");
        mesh.transform.SetParent(root.transform, false);

        CreatePart("FloorDeck", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.34f, 0f), Vector3.zero, new Vector3(1.18f, 0.18f, 2.55f), bodyMat);
        CreatePart("FrontNose", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.72f, 1.05f), Vector3.zero, new Vector3(0.92f, 0.64f, 0.42f), bodyMat);
        CreatePart("Windshield", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 1.28f, 1.08f), new Vector3(-10f, 0f, 0f), new Vector3(1.06f, 0.56f, 0.08f), glassMat);
        CreatePart("CanopyRoof", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 1.76f, -0.05f), Vector3.zero, new Vector3(1.24f, 0.10f, 2.45f), bodyMat);
        CreatePart("DriverSeat", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.60f, 0.42f), Vector3.zero, new Vector3(0.55f, 0.24f, 0.45f), tireMat);
        CreatePart("RearBench", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.64f, -0.78f), Vector3.zero, new Vector3(1.08f, 0.28f, 0.52f), tireMat);
        CreatePart("Headlight", PrimitiveType.Sphere, mesh.transform, new Vector3(0f, 0.72f, 1.28f), Vector3.zero, new Vector3(0.22f, 0.18f, 0.12f), lightMat);
        CreatePart("Wheel_F", PrimitiveType.Cylinder, mesh.transform, new Vector3(0f, 0.24f, 1.05f), new Vector3(0f, 0f, 90f), new Vector3(0.48f, 0.09f, 0.48f), tireMat);
        CreatePart("Wheel_RL", PrimitiveType.Cylinder, mesh.transform, new Vector3(-0.56f, 0.24f, -0.92f), new Vector3(0f, 0f, 90f), new Vector3(0.48f, 0.09f, 0.48f), tireMat);
        CreatePart("Wheel_RR", PrimitiveType.Cylinder, mesh.transform, new Vector3(0.56f, 0.24f, -0.92f), new Vector3(0f, 0f, 90f), new Vector3(0.48f, 0.09f, 0.48f), tireMat);

        Transform driverSeat = CreateMarker("SeatPoint", root.transform, new Vector3(0f, -0.10f, 0.40f));
        Transform passengerSeat = CreateMarker("PassengerSeatPoint", root.transform, new Vector3(0f, -0.06f, -0.74f));
        Transform exit = CreateMarker("ExitPoint", root.transform, new Vector3(-1.55f, 0.1f, 0f));
        CinemachineCamera cam = CreateVehicleCamera(root.transform, new Vector3(0f, 3.1f, -5.8f), new Vector3(16f, 0f, 0f));

        ThreeWheelerController ctrl = root.AddComponent<ThreeWheelerController>();
        ctrl.SetReferences(so, mesh.transform, driverSeat, passengerSeat, exit, cam);
        return root;
    }

    private static GameObject BuildHatchback(
        Transform parent, Vector3 pos, VehicleSO so, Material bodyMat, Material tireMat, Material glassMat, Material lightMat)
    {
        GameObject root = new GameObject("Vehicle_Hatchback");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;

        BoxCollider col = root.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.78f, 0f);
        col.size = new Vector3(1.85f, 1.50f, 4.10f);

        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = 1150f;

        GameObject mesh = new GameObject("BodyMesh");
        mesh.transform.SetParent(root.transform, false);

        CreatePart("LowerBody", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.62f, 0f), Vector3.zero, new Vector3(1.80f, 0.66f, 4.0f), bodyMat);
        CreatePart("Cabin", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 1.18f, -0.25f), Vector3.zero, new Vector3(1.62f, 0.62f, 2.45f), bodyMat);
        CreatePart("Windshield", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 1.18f, 0.99f), new Vector3(-22f, 0f, 0f), new Vector3(1.48f, 0.56f, 0.08f), glassMat);
        CreatePart("RearGlass", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 1.18f, -1.49f), new Vector3(16f, 0f, 0f), new Vector3(1.46f, 0.52f, 0.08f), glassMat);
        CreatePart("Headlight_L", PrimitiveType.Cube, mesh.transform, new Vector3(-0.62f, 0.68f, 2.01f), Vector3.zero, new Vector3(0.32f, 0.16f, 0.06f), lightMat);
        CreatePart("Headlight_R", PrimitiveType.Cube, mesh.transform, new Vector3(0.62f, 0.68f, 2.01f), Vector3.zero, new Vector3(0.32f, 0.16f, 0.06f), lightMat);
        CreatePart("Wheel_FL", PrimitiveType.Cylinder, mesh.transform, new Vector3(-0.86f, 0.34f, 1.25f), new Vector3(0f, 0f, 90f), new Vector3(0.68f, 0.14f, 0.68f), tireMat);
        CreatePart("Wheel_FR", PrimitiveType.Cylinder, mesh.transform, new Vector3(0.86f, 0.34f, 1.25f), new Vector3(0f, 0f, 90f), new Vector3(0.68f, 0.14f, 0.68f), tireMat);
        CreatePart("Wheel_RL", PrimitiveType.Cylinder, mesh.transform, new Vector3(-0.86f, 0.34f, -1.25f), new Vector3(0f, 0f, 90f), new Vector3(0.68f, 0.14f, 0.68f), tireMat);
        CreatePart("Wheel_RR", PrimitiveType.Cylinder, mesh.transform, new Vector3(0.86f, 0.34f, -1.25f), new Vector3(0f, 0f, 90f), new Vector3(0.68f, 0.14f, 0.68f), tireMat);

        // Indian RHD: Driver on Right (+X), Passenger on Left (-X)
        Transform driverSeat = CreateMarker("SeatPoint", root.transform, new Vector3(0.42f, -0.05f, 0.25f));
        Transform passengerSeat = CreateMarker("PassengerSeatPoint", root.transform, new Vector3(-0.42f, -0.05f, 0.25f));
        Transform exit = CreateMarker("ExitPoint", root.transform, new Vector3(1.85f, 0.1f, 0.25f));
        CinemachineCamera cam = CreateVehicleCamera(root.transform, new Vector3(0f, 3.2f, -7.2f), new Vector3(14f, 0f, 0f));

        FourWheelerController ctrl = root.AddComponent<FourWheelerController>();
        ctrl.SetReferences(so, mesh.transform, driverSeat, passengerSeat, exit, cam);
        return root;
    }

    private static Transform CreateMarker(string name, Transform parent, Vector3 localPos)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        return obj.transform;
    }

    private static CinemachineCamera CreateVehicleCamera(Transform parent, Vector3 localPos, Vector3 localEuler)
    {
        GameObject camObj = new GameObject("Vehicle_TPCamera");
        camObj.transform.SetParent(parent, false);
        camObj.transform.localPosition = localPos;
        camObj.transform.localRotation = Quaternion.Euler(localEuler);

        CinemachineCamera cam = camObj.AddComponent<CinemachineCamera>();
        cam.Priority = 5;
        LensSettings lens = cam.Lens;
        lens.FieldOfView = 70f;
        lens.NearClipPlane = 0.05f;
        cam.Lens = lens;
        return cam;
    }

    private static void CreatePart(
        string name, PrimitiveType type, Transform parent,
        Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(localEuler);
        go.transform.localScale = localScale;
        go.GetComponent<Renderer>().sharedMaterial = mat;

        Collider col = go.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);
    }

    private static VehicleSO CreateOrUpdateVehicleSO(
        string id, string displayName, VehiclePhysicsClass cls, bool purchasable, long price,
        int trunkSlots, int trunkGrams, float maxSpeed, float accel, float turnSpeed, bool vidhayak)
    {
        string path = $"{VehiclesDataFolder}/{id}.asset";
        VehicleSO so = AssetDatabase.LoadAssetAtPath<VehicleSO>(path);
        if (so == null)
        {
            so = ScriptableObject.CreateInstance<VehicleSO>();
            AssetDatabase.CreateAsset(so, path);
        }

        so.vehicleId = id;
        so.displayName = displayName;
        so.physicsClass = cls;
        so.isPurchasable = purchasable;
        so.priceSafedINR = price;
        so.trunkSlots = trunkSlots;
        so.trunkWeightGrams = trunkGrams;
        so.maxSpeed = maxSpeed;
        so.accel = accel;
        so.turnSpeed = turnSpeed;
        so.supportsVidhayakSticker = vidhayak;
        EditorUtility.SetDirty(so);
        return so;
    }

    private static Material GetOrCreateMaterial(string name, Color color, float smoothness)
    {
        string path = $"{MaterialsFolder}/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path)?.Replace("\\", "/");
        string name = Path.GetFileName(path);
        if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(name))
        {
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}

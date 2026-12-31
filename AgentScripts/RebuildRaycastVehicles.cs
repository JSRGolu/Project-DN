using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DoNumberi.Vehicles;

public static class RebuildRaycastVehicles
{
    private const string ScenePath = "Assets/_Project/Scenes/Greybox_Playground.unity";
    private const string VehiclesDataFolder = "Assets/_Project/Data/Vehicles";
    private const string MaterialsFolder = "Assets/_Project/Materials/Greybox";
    private const string VehiclePrefabsFolder = "Assets/_Project/Prefabs/Vehicles";

    public static string BuildAll()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        GameObject vehGroup = GameObject.Find("--- VEHICLES ---");
        if (vehGroup == null) vehGroup = new GameObject("--- VEHICLES ---");

        DestroyChildIfExists(vehGroup.transform, "Vehicle_Scooty");
        DestroyChildIfExists(vehGroup.transform, "Vehicle_ERickshaw");
        DestroyChildIfExists(vehGroup.transform, "Vehicle_Hatchback");
        DestroyChildIfExists(vehGroup.transform, "SpeedBreaker_01");
        DestroyChildIfExists(vehGroup.transform, "SpeedBreaker_02");

        VehicleSO scootySO = AssetDatabase.LoadAssetAtPath<VehicleSO>($"{VehiclesDataFolder}/veh_scooty.asset");
        VehicleSO erickshawSO = AssetDatabase.LoadAssetAtPath<VehicleSO>($"{VehiclesDataFolder}/veh_erickshaw.asset");
        VehicleSO hatchbackSO = AssetDatabase.LoadAssetAtPath<VehicleSO>($"{VehiclesDataFolder}/veh_hatchback.asset");

        // Realistic weighty acceleration values (no more 1.4G supercar launches!)
        if (scootySO != null) { scootySO.accel = 7.5f; scootySO.maxSpeed = 13.5f; EditorUtility.SetDirty(scootySO); }
        if (erickshawSO != null) { erickshawSO.accel = 4.8f; erickshawSO.maxSpeed = 9.5f; EditorUtility.SetDirty(erickshawSO); }
        if (hatchbackSO != null) { hatchbackSO.accel = 6.5f; hatchbackSO.maxSpeed = 18.0f; EditorUtility.SetDirty(hatchbackSO); }

        Material matScooty = GetOrCreateMaterial("Mat_Veh_Scooty", new Color(0.16f, 0.48f, 0.86f), 0.72f);
        Material matScootyTrim = GetOrCreateMaterial("Mat_Veh_TrimDark", new Color(0.14f, 0.15f, 0.18f), 0.30f);
        Material matERick = GetOrCreateMaterial("Mat_Veh_ERickshaw", new Color(0.10f, 0.62f, 0.56f), 0.55f);
        Material matMetal = GetOrCreateMaterial("Mat_Veh_Metal", new Color(0.68f, 0.71f, 0.75f), 0.82f);
        Material matHatch = GetOrCreateMaterial("Mat_Veh_Hatchback", new Color(0.76f, 0.79f, 0.82f), 0.76f);
        Material matInterior = GetOrCreateMaterial("Mat_Veh_Interior", new Color(0.20f, 0.21f, 0.24f), 0.22f);
        Material matSeat = GetOrCreateMaterial("Mat_Veh_Seat", new Color(0.16f, 0.16f, 0.19f), 0.28f);
        Material matTire = GetOrCreateMaterial("Mat_Veh_Tire", new Color(0.09f, 0.09f, 0.11f), 0.18f);
        Material matHeadlight = GetOrCreateMaterial("Mat_Veh_Headlight", new Color(1.0f, 0.96f, 0.78f), 0.85f);
        Material matTaillight = GetOrCreateMaterial("Mat_Veh_Taillight", new Color(0.86f, 0.14f, 0.14f), 0.72f);
        Material matGlass = GetOrCreateGlassMaterial("Mat_Veh_ClearGlass", new Color(0.68f, 0.84f, 0.94f, 0.22f));
        Material matBump = GetOrCreateMaterial("Mat_Accent", new Color(0.86f, 0.58f, 0.18f), 0.25f);

        // Speed breakers on the asphalt road to test live suspension!
        CreateSpeedBreaker("SpeedBreaker_01", vehGroup.transform, new Vector3(-11f, 0.04f, -12f), matBump);
        CreateSpeedBreaker("SpeedBreaker_02", vehGroup.transform, new Vector3(13f, 0.04f, -12f), matBump);

        // Rebuild all 3 raycast-suspension vehicles
        GameObject scooty = BuildScooty(vehGroup.transform, new Vector3(-4.5f, 0.25f, -8.5f), scootySO,
            matScooty, matScootyTrim, matMetal, matTire, matHeadlight, matTaillight, matSeat);
        GameObject erick = BuildERickshaw(vehGroup.transform, new Vector3(0f, 0.25f, -9.0f), erickshawSO,
            matERick, matMetal, matSeat, matTire, matGlass, matHeadlight, matTaillight, matScootyTrim);
        GameObject hatch = BuildHatchback(vehGroup.transform, new Vector3(5.4f, 0.25f, -9.2f), hatchbackSO,
            matHatch, matInterior, matSeat, matMetal, matTire, matGlass, matHeadlight, matTaillight, matScootyTrim);

        PrefabUtility.SaveAsPrefabAssetAndConnect(scooty, $"{VehiclePrefabsFolder}/Vehicle_Scooty.prefab", InteractionMode.AutomatedAction);
        PrefabUtility.SaveAsPrefabAssetAndConnect(erick, $"{VehiclePrefabsFolder}/Vehicle_ERickshaw.prefab", InteractionMode.AutomatedAction);
        PrefabUtility.SaveAsPrefabAssetAndConnect(hatch, $"{VehiclePrefabsFolder}/Vehicle_Hatchback.prefab", InteractionMode.AutomatedAction);

        // Build clean bottom-right Speedometer HUD
        BuildSpeedometerHUD();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        return "Rebuilt Scooty (2-ray), E-Rickshaw (3-ray), and Hatchback (4-ray Ackermann) with Hooke's Law suspension, live steering/spin visuals, RHD steering wheel pivot, speed breakers, and speedometer HUD!";
    }

    private static GameObject BuildScooty(
        Transform parent, Vector3 pos, VehicleSO so,
        Material bodyMat, Material trimMat, Material metalMat, Material tireMat,
        Material headMat, Material tailMat, Material seatMat)
    {
        GameObject root = new GameObject("Vehicle_Scooty");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;

        // Raised BoxCollider so suspension rays handle 100% of ground contact!
        BoxCollider col = root.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.68f, 0f);
        col.size = new Vector3(0.70f, 0.78f, 1.76f);

        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = 115f;

        GameObject mesh = new GameObject("BodyMesh");
        mesh.transform.SetParent(root.transform, false);

        CreatePart("Floorboard", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.24f, 0.08f), Vector3.zero, new Vector3(0.46f, 0.08f, 0.72f), trimMat);
        CreatePart("FrontApron", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.62f, 0.56f), new Vector3(-14f, 0f, 0f), new Vector3(0.50f, 0.68f, 0.26f), bodyMat);
        CreatePart("RearBody", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.54f, -0.42f), Vector3.zero, new Vector3(0.52f, 0.36f, 0.88f), bodyMat);
        CreatePart("Seat", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.74f, -0.34f), Vector3.zero, new Vector3(0.36f, 0.11f, 0.72f), seatMat);
        CreatePart("GrabRail", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.80f, -0.78f), Vector3.zero, new Vector3(0.38f, 0.05f, 0.22f), metalMat);
        CreatePart("FrontMudguard", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.44f, 0.66f), new Vector3(12f, 0f, 0f), new Vector3(0.22f, 0.08f, 0.40f), bodyMat);
        CreatePart("Taillight", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.66f, -0.88f), Vector3.zero, new Vector3(0.22f, 0.09f, 0.05f), tailMat);

        // Live Steering Handlebar Pivot!
        GameObject steerPivot = new GameObject("Handlebar_Pivot");
        steerPivot.transform.SetParent(mesh.transform, false);
        steerPivot.transform.localPosition = new Vector3(0f, 1.02f, 0.44f);
        CreatePart("HandleColumn", PrimitiveType.Cylinder, steerPivot.transform, new Vector3(0f, -0.16f, 0.04f), new Vector3(-16f, 0f, 0f), new Vector3(0.10f, 0.22f, 0.10f), trimMat);
        CreatePart("SpeedometerPod", PrimitiveType.Cube, steerPivot.transform, new Vector3(0f, 0.02f, -0.01f), new Vector3(28f, 0f, 0f), new Vector3(0.26f, 0.12f, 0.16f), trimMat);
        CreatePart("HandleBar_L", PrimitiveType.Cylinder, steerPivot.transform, new Vector3(-0.26f, 0.02f, -0.02f), new Vector3(0f, 0f, 90f), new Vector3(0.045f, 0.16f, 0.045f), tireMat);
        CreatePart("HandleBar_R", PrimitiveType.Cylinder, steerPivot.transform, new Vector3(0.26f, 0.02f, -0.02f), new Vector3(0f, 0f, 90f), new Vector3(0.045f, 0.16f, 0.045f), tireMat);
        CreatePart("MirrorStem_L", PrimitiveType.Cylinder, steerPivot.transform, new Vector3(-0.24f, 0.13f, 0f), new Vector3(0f, 0f, 18f), new Vector3(0.018f, 0.10f, 0.018f), metalMat);
        CreatePart("Mirror_L", PrimitiveType.Cube, steerPivot.transform, new Vector3(-0.30f, 0.22f, 0f), Vector3.zero, new Vector3(0.12f, 0.08f, 0.03f), trimMat);
        CreatePart("MirrorStem_R", PrimitiveType.Cylinder, steerPivot.transform, new Vector3(0.24f, 0.13f, 0f), new Vector3(0f, 0f, -18f), new Vector3(0.018f, 0.10f, 0.018f), metalMat);
        CreatePart("Mirror_R", PrimitiveType.Cube, steerPivot.transform, new Vector3(0.30f, 0.22f, 0f), Vector3.zero, new Vector3(0.12f, 0.08f, 0.03f), trimMat);
        CreatePart("Headlight", PrimitiveType.Cube, steerPivot.transform, new Vector3(0f, 0.01f, 0.08f), Vector3.zero, new Vector3(0.20f, 0.11f, 0.06f), headMat);

        // 2 Raycast WheelSlots (mass 115kg — stiff critically damped springs!)
        var slots = new List<WheelSlot>
        {
            CreateWheelSlot("Wheel_F", root.transform, new Vector3(0f, 0.44f, 0.64f), 0.22f, 0.40f, 11500f, 1600f, true, false, false, 0.85f, 550f, tireMat, metalMat, 0.10f),
            CreateWheelSlot("Wheel_R", root.transform, new Vector3(0f, 0.44f, -0.60f), 0.22f, 0.40f, 11500f, 1600f, false, true, true, 0.88f, 580f, tireMat, metalMat, 0.11f)
        };

        Transform driverSeat = CreateMarker("SeatPoint", root.transform, new Vector3(0f, 0.76f, -0.14f));
        Transform passengerSeat = CreateMarker("PassengerSeatPoint", root.transform, new Vector3(0f, 0.78f, -0.52f));
        Transform exit = CreateMarker("ExitPoint", root.transform, new Vector3(-1.05f, 0.05f, 0f));

        TwoWheelerController ctrl = root.AddComponent<TwoWheelerController>();
        ctrl.SetReferences(so, mesh.transform, driverSeat, passengerSeat, exit,
            steerPivot.transform, Vector3.up, 26f, 0.72f, 0.74f, new Vector3(0f, -0.25f, 0f), slots);
        return root;
    }

    private static GameObject BuildERickshaw(
        Transform parent, Vector3 pos, VehicleSO so,
        Material bodyMat, Material metalMat, Material seatMat, Material tireMat,
        Material glassMat, Material headMat, Material tailMat, Material trimMat)
    {
        GameObject root = new GameObject("Vehicle_ERickshaw");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;

        BoxCollider col = root.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 1.05f, 0f);
        col.size = new Vector3(1.16f, 1.48f, 2.68f);

        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = 350f;

        GameObject mesh = new GameObject("BodyMesh");
        mesh.transform.SetParent(root.transform, false);

        CreatePart("FloorDeck", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.30f, -0.05f), Vector3.zero, new Vector3(1.06f, 0.12f, 2.40f), trimMat);
        CreatePart("FrontCowling", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.68f, 1.02f), Vector3.zero, new Vector3(0.86f, 0.68f, 0.42f), bodyMat);
        CreatePart("FrontBumper", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.36f, 1.32f), Vector3.zero, new Vector3(0.92f, 0.08f, 0.10f), metalMat);
        CreatePart("WindshieldGlass", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 1.34f, 0.98f), new Vector3(-8f, 0f, 0f), new Vector3(0.98f, 0.68f, 0.03f), glassMat);
        CreatePart("Pillar_FL", PrimitiveType.Cylinder, mesh.transform, new Vector3(-0.52f, 1.08f, 0.92f), Vector3.zero, new Vector3(0.045f, 0.72f, 0.045f), metalMat);
        CreatePart("Pillar_FR", PrimitiveType.Cylinder, mesh.transform, new Vector3(0.52f, 1.08f, 0.92f), Vector3.zero, new Vector3(0.045f, 0.72f, 0.045f), metalMat);
        CreatePart("Pillar_RL", PrimitiveType.Cylinder, mesh.transform, new Vector3(-0.52f, 1.08f, -1.16f), Vector3.zero, new Vector3(0.045f, 0.72f, 0.045f), metalMat);
        CreatePart("Pillar_RR", PrimitiveType.Cylinder, mesh.transform, new Vector3(0.52f, 1.08f, -1.16f), Vector3.zero, new Vector3(0.045f, 0.72f, 0.045f), metalMat);
        CreatePart("CanopyRoof", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 1.79f, -0.10f), Vector3.zero, new Vector3(1.16f, 0.08f, 2.38f), bodyMat);
        CreatePart("DriverSeat", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.64f, 0.34f), Vector3.zero, new Vector3(0.54f, 0.12f, 0.44f), seatMat);
        CreatePart("DriverBackrest", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.92f, 0.14f), new Vector3(-8f, 0f, 0f), new Vector3(0.54f, 0.42f, 0.10f), seatMat);
        CreatePart("RearBench", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.62f, -0.78f), Vector3.zero, new Vector3(1.02f, 0.14f, 0.48f), seatMat);
        CreatePart("RearBackrest", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.94f, -1.04f), new Vector3(-6f, 0f, 0f), new Vector3(1.02f, 0.48f, 0.10f), seatMat);
        CreatePart("RearSidePanel_L", PrimitiveType.Cube, mesh.transform, new Vector3(-0.52f, 0.56f, -0.76f), Vector3.zero, new Vector3(0.05f, 0.42f, 0.76f), bodyMat);
        CreatePart("RearSidePanel_R", PrimitiveType.Cube, mesh.transform, new Vector3(0.52f, 0.56f, -0.76f), Vector3.zero, new Vector3(0.05f, 0.42f, 0.76f), bodyMat);
        CreatePart("Headlight", PrimitiveType.Sphere, mesh.transform, new Vector3(0f, 0.72f, 1.24f), Vector3.zero, new Vector3(0.20f, 0.18f, 0.12f), headMat);
        CreatePart("Taillight_L", PrimitiveType.Cube, mesh.transform, new Vector3(-0.40f, 0.54f, -1.24f), Vector3.zero, new Vector3(0.18f, 0.10f, 0.05f), tailMat);
        CreatePart("Taillight_R", PrimitiveType.Cube, mesh.transform, new Vector3(0.40f, 0.54f, -1.24f), Vector3.zero, new Vector3(0.18f, 0.10f, 0.05f), tailMat);

        // Live Handlebar Pivot
        GameObject steerPivot = new GameObject("Handlebar_Pivot");
        steerPivot.transform.SetParent(mesh.transform, false);
        steerPivot.transform.localPosition = new Vector3(0f, 1.08f, 0.78f);
        CreatePart("HandleColumn", PrimitiveType.Cylinder, steerPivot.transform, new Vector3(0f, -0.16f, 0.06f), new Vector3(-16f, 0f, 0f), new Vector3(0.08f, 0.24f, 0.08f), trimMat);
        CreatePart("Handlebar", PrimitiveType.Cylinder, steerPivot.transform, Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.045f, 0.34f, 0.045f), tireMat);

        // 3 Raycast WheelSlots (mass 350kg — stiff critically damped springs!)
        var slots = new List<WheelSlot>
        {
            CreateWheelSlot("Wheel_F", root.transform, new Vector3(0f, 0.48f, 1.06f), 0.23f, 0.42f, 24000f, 3400f, true, false, false, 0.82f, 1200f, tireMat, metalMat, 0.10f),
            CreateWheelSlot("Wheel_RL", root.transform, new Vector3(-0.52f, 0.48f, -0.84f), 0.23f, 0.42f, 24000f, 3400f, false, true, true, 0.85f, 1250f, tireMat, metalMat, 0.11f),
            CreateWheelSlot("Wheel_RR", root.transform, new Vector3(0.52f, 0.48f, -0.84f), 0.23f, 0.42f, 24000f, 3400f, false, true, true, 0.85f, 1250f, tireMat, metalMat, 0.11f)
        };

        Transform driverSeat = CreateMarker("SeatPoint", root.transform, new Vector3(0f, 0.68f, 0.34f));
        Transform passengerSeat = CreateMarker("PassengerSeatPoint", root.transform, new Vector3(0f, 0.66f, -0.76f));
        Transform exit = CreateMarker("ExitPoint", root.transform, new Vector3(-1.35f, 0.05f, 0f));

        ThreeWheelerController ctrl = root.AddComponent<ThreeWheelerController>();
        ctrl.SetReferences(so, mesh.transform, driverSeat, passengerSeat, exit,
            steerPivot.transform, Vector3.up, 32f, 0.74f, 0.74f, new Vector3(0f, -0.35f, -0.10f), slots);
        return root;
    }

    private static GameObject BuildHatchback(
        Transform parent, Vector3 pos, VehicleSO so,
        Material bodyMat, Material interiorMat, Material seatMat, Material metalMat,
        Material tireMat, Material glassMat, Material headMat, Material tailMat, Material trimMat)
    {
        GameObject root = new GameObject("Vehicle_Hatchback");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;

        // Raised BoxCollider (clears 0.28m so raycast springs absorb bumps & curbs cleanly!)
        BoxCollider col = root.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.90f, 0f);
        col.size = new Vector3(1.74f, 1.24f, 3.84f);

        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = 1050f;

        GameObject mesh = new GameObject("BodyMesh");
        mesh.transform.SetParent(root.transform, false);

        CreatePart("FloorPan", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.28f, 0f), Vector3.zero, new Vector3(1.68f, 0.12f, 3.62f), interiorMat);
        CreatePart("FrontBumper", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.38f, 1.84f), Vector3.zero, new Vector3(1.72f, 0.28f, 0.20f), bodyMat);
        CreatePart("RearBumper", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.40f, -1.84f), Vector3.zero, new Vector3(1.72f, 0.30f, 0.20f), bodyMat);
        CreatePart("EngineBay", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.58f, 1.38f), Vector3.zero, new Vector3(1.68f, 0.56f, 0.96f), bodyMat);
        CreatePart("Hood", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.88f, 1.34f), new Vector3(8f, 0f, 0f), new Vector3(1.66f, 0.08f, 0.98f), bodyMat);
        CreatePart("FrontGrille", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.58f, 1.87f), Vector3.zero, new Vector3(0.92f, 0.22f, 0.05f), trimMat);
        CreatePart("Door_Left", PrimitiveType.Cube, mesh.transform, new Vector3(-0.82f, 0.62f, -0.10f), Vector3.zero, new Vector3(0.10f, 0.62f, 2.25f), bodyMat);
        CreatePart("Door_Right", PrimitiveType.Cube, mesh.transform, new Vector3(0.82f, 0.62f, -0.10f), Vector3.zero, new Vector3(0.10f, 0.62f, 2.25f), bodyMat);
        CreatePart("RearHatchLower", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.64f, -1.68f), Vector3.zero, new Vector3(1.68f, 0.66f, 0.28f), bodyMat);
        CreatePart("Pillar_AL", PrimitiveType.Cube, mesh.transform, new Vector3(-0.77f, 1.20f, 0.68f), new Vector3(-32f, 0f, 6f), new Vector3(0.08f, 0.68f, 0.09f), bodyMat);
        CreatePart("Pillar_AR", PrimitiveType.Cube, mesh.transform, new Vector3(0.77f, 1.20f, 0.68f), new Vector3(-32f, 0f, -6f), new Vector3(0.08f, 0.68f, 0.09f), bodyMat);
        CreatePart("Pillar_BL", PrimitiveType.Cube, mesh.transform, new Vector3(-0.79f, 1.20f, -0.26f), Vector3.zero, new Vector3(0.08f, 0.58f, 0.12f), trimMat);
        CreatePart("Pillar_BR", PrimitiveType.Cube, mesh.transform, new Vector3(0.79f, 1.20f, -0.26f), Vector3.zero, new Vector3(0.08f, 0.58f, 0.12f), trimMat);
        CreatePart("Pillar_CL", PrimitiveType.Cube, mesh.transform, new Vector3(-0.77f, 1.20f, -1.32f), new Vector3(16f, 0f, 0f), new Vector3(0.12f, 0.62f, 0.22f), bodyMat);
        CreatePart("Pillar_CR", PrimitiveType.Cube, mesh.transform, new Vector3(0.77f, 1.20f, -1.32f), new Vector3(16f, 0f, 0f), new Vector3(0.12f, 0.62f, 0.22f), bodyMat);
        CreatePart("Roof", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 1.49f, -0.34f), Vector3.zero, new Vector3(1.52f, 0.08f, 2.02f), bodyMat);
        CreatePart("Windshield", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 1.20f, 0.72f), new Vector3(-32f, 0f, 0f), new Vector3(1.48f, 0.66f, 0.03f), glassMat);
        CreatePart("RearGlass", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 1.20f, -1.42f), new Vector3(16f, 0f, 0f), new Vector3(1.42f, 0.58f, 0.03f), glassMat);

        // Interior Cockpit
        CreatePart("Dashboard", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.84f, 0.72f), Vector3.zero, new Vector3(1.54f, 0.28f, 0.42f), interiorMat);
        CreatePart("CenterConsole", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.50f, 0.18f), Vector3.zero, new Vector3(0.24f, 0.34f, 0.96f), interiorMat);
        CreatePart("GearLever", PrimitiveType.Cylinder, mesh.transform, new Vector3(0f, 0.74f, 0.38f), new Vector3(8f, 0f, 0f), new Vector3(0.035f, 0.14f, 0.035f), metalMat);
        CreatePart("GearKnob", PrimitiveType.Sphere, mesh.transform, new Vector3(0f, 0.88f, 0.40f), Vector3.zero, new Vector3(0.07f, 0.07f, 0.07f), trimMat);
        CreatePart("GaugeBinnacle", PrimitiveType.Cube, mesh.transform, new Vector3(0.40f, 0.98f, 0.66f), Vector3.zero, new Vector3(0.36f, 0.14f, 0.18f), trimMat);
        CreatePart("SteeringColumn", PrimitiveType.Cylinder, mesh.transform, new Vector3(0.40f, 0.90f, 0.52f), new Vector3(68f, 0f, 0f), new Vector3(0.07f, 0.14f, 0.07f), trimMat);

        // Live Rotating RHD Steering Wheel Pivot!
        GameObject steerWheel = new GameObject("SteeringWheel_Pivot");
        steerWheel.transform.SetParent(mesh.transform, false);
        steerWheel.transform.localPosition = new Vector3(0.40f, 0.95f, 0.40f);
        steerWheel.transform.localRotation = Quaternion.Euler(-22f, 0f, 0f);
        CreatePart("Hub", PrimitiveType.Cylinder, steerWheel.transform, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0.14f, 0.025f, 0.14f), tireMat);
        CreatePart("RimTop", PrimitiveType.Cube, steerWheel.transform, new Vector3(0f, 0.16f, 0f), Vector3.zero, new Vector3(0.24f, 0.04f, 0.04f), tireMat);
        CreatePart("RimBottom", PrimitiveType.Cube, steerWheel.transform, new Vector3(0f, -0.16f, 0f), Vector3.zero, new Vector3(0.24f, 0.04f, 0.04f), tireMat);
        CreatePart("RimL", PrimitiveType.Cube, steerWheel.transform, new Vector3(-0.16f, 0f, 0f), Vector3.zero, new Vector3(0.04f, 0.28f, 0.04f), tireMat);
        CreatePart("RimR", PrimitiveType.Cube, steerWheel.transform, new Vector3(0.16f, 0f, 0f), Vector3.zero, new Vector3(0.04f, 0.28f, 0.04f), tireMat);
        CreatePart("SpokeL", PrimitiveType.Cube, steerWheel.transform, new Vector3(-0.08f, 0f, 0f), Vector3.zero, new Vector3(0.14f, 0.03f, 0.025f), metalMat);
        CreatePart("SpokeR", PrimitiveType.Cube, steerWheel.transform, new Vector3(0.08f, 0f, 0f), Vector3.zero, new Vector3(0.14f, 0.03f, 0.025f), metalMat);

        CreatePart("RearviewMirror", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 1.38f, 0.54f), Vector3.zero, new Vector3(0.24f, 0.07f, 0.04f), trimMat);
        CreatePart("WingMirror_L", PrimitiveType.Cube, mesh.transform, new Vector3(-0.96f, 0.96f, 0.68f), Vector3.zero, new Vector3(0.20f, 0.12f, 0.10f), bodyMat);
        CreatePart("WingMirror_R", PrimitiveType.Cube, mesh.transform, new Vector3(0.96f, 0.96f, 0.68f), Vector3.zero, new Vector3(0.20f, 0.12f, 0.10f), bodyMat);
        BuildCarSeat("DriverSeat", mesh.transform, new Vector3(0.40f, 0.48f, -0.02f), seatMat);
        BuildCarSeat("PassengerSeat", mesh.transform, new Vector3(-0.40f, 0.48f, -0.02f), seatMat);
        CreatePart("RearBench", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.52f, -0.96f), Vector3.zero, new Vector3(1.44f, 0.16f, 0.48f), seatMat);
        CreatePart("RearBackrest", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.86f, -1.24f), new Vector3(-10f, 0f, 0f), new Vector3(1.44f, 0.52f, 0.12f), seatMat);
        CreatePart("Headlight_L", PrimitiveType.Cube, mesh.transform, new Vector3(-0.60f, 0.66f, 1.87f), Vector3.zero, new Vector3(0.32f, 0.15f, 0.05f), headMat);
        CreatePart("Headlight_R", PrimitiveType.Cube, mesh.transform, new Vector3(0.60f, 0.66f, 1.87f), Vector3.zero, new Vector3(0.32f, 0.15f, 0.05f), headMat);
        CreatePart("Taillight_L", PrimitiveType.Cube, mesh.transform, new Vector3(-0.62f, 0.72f, -1.84f), Vector3.zero, new Vector3(0.28f, 0.20f, 0.05f), tailMat);
        CreatePart("Taillight_R", PrimitiveType.Cube, mesh.transform, new Vector3(0.62f, 0.72f, -1.84f), Vector3.zero, new Vector3(0.28f, 0.20f, 0.05f), tailMat);

        // 4 Raycast WheelSlots (mass 1050kg — stiff ~56k N/m street-car springs, ~1.08G max grip!)
        var slots = new List<WheelSlot>
        {
            CreateWheelSlot("Wheel_FL", root.transform, new Vector3(-0.82f, 0.60f, 1.225f), 0.31f, 0.44f, 56000f, 8200f, true, true, false, 0.86f, 2850f, tireMat, metalMat, 0.20f),
            CreateWheelSlot("Wheel_FR", root.transform, new Vector3(0.82f, 0.60f, 1.225f), 0.31f, 0.44f, 56000f, 8200f, true, true, false, 0.86f, 2850f, tireMat, metalMat, 0.20f),
            CreateWheelSlot("Wheel_RL", root.transform, new Vector3(-0.82f, 0.60f, -1.225f), 0.31f, 0.44f, 56000f, 8200f, false, false, true, 0.88f, 2900f, tireMat, metalMat, 0.20f),
            CreateWheelSlot("Wheel_RR", root.transform, new Vector3(0.82f, 0.60f, -1.225f), 0.31f, 0.44f, 56000f, 8200f, false, false, true, 0.88f, 2900f, tireMat, metalMat, 0.20f)
        };

        Transform driverSeat = CreateMarker("SeatPoint", root.transform, new Vector3(0.40f, 0.56f, 0.02f));
        Transform passengerSeat = CreateMarker("PassengerSeatPoint", root.transform, new Vector3(-0.40f, 0.56f, 0.02f));
        Transform exit = CreateMarker("ExitPoint", root.transform, new Vector3(1.80f, 0.05f, 0.02f));

        FourWheelerController ctrl = root.AddComponent<FourWheelerController>();
        ctrl.SetReferences(so, mesh.transform, driverSeat, passengerSeat, exit,
            steerWheel.transform, Vector3.forward, 115f, 0.68f, 0.68f, new Vector3(0f, -0.35f, 0.15f), slots);
        return root;
    }

    private static WheelSlot CreateWheelSlot(
        string name, Transform root, Vector3 anchorLocalPos, float radius, float restLength,
        float springStrength, float springDamper, bool steerable, bool driven, bool isRear,
        float lateralGrip, float maxGrip, Material tireMat, Material rimMat, float width)
    {
        GameObject anchorObj = new GameObject($"Anchor_{name}");
        anchorObj.transform.SetParent(root, false);
        anchorObj.transform.localPosition = anchorLocalPos;

        GameObject visualRoot = new GameObject($"Visual_{name}");
        visualRoot.transform.SetParent(root, false);
        visualRoot.transform.localPosition = anchorLocalPos - Vector3.up * (restLength * 0.65f);

        GameObject tire = CreatePart("Tire", PrimitiveType.Cylinder, visualRoot.transform, Vector3.zero,
            new Vector3(0f, 0f, 90f), new Vector3(radius * 2f, width * 0.5f, radius * 2f), tireMat);
        CreatePart("Rim", PrimitiveType.Cylinder, tire.transform, Vector3.zero, Vector3.zero,
            new Vector3(0.62f, 1.08f, 0.62f), rimMat);

        return new WheelSlot
        {
            name = name,
            anchor = anchorObj.transform,
            visualMesh = visualRoot.transform,
            isSteerable = steerable,
            isDriven = driven,
            isRear = isRear,
            wheelRadius = radius,
            restLength = restLength,
            springStrength = springStrength,
            springDamper = springDamper,
            lateralGripFactor = lateralGrip,
            maxGripForce = maxGrip
        };
    }

    private static void BuildSpeedometerHUD()
    {
        GameObject oldHud = GameObject.Find("HUD_Speedometer");
        if (oldHud != null) Object.DestroyImmediate(oldHud);

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        GameObject canvasObj = new GameObject("HUD_Speedometer");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject panel = new GameObject("Speedo_Panel");
        panel.transform.SetParent(canvasObj.transform, false);
        Image bg = panel.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.08f, 0.14f, 0.88f);
        RectTransform rt = bg.rectTransform;
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = new Vector2(28f, 64f);
        rt.sizeDelta = new Vector2(460f, 94f);

        Text speedText = CreateText("Speed_Text", panel.transform, font, 32, FontStyle.Bold,
            new Vector2(18f, -10f), new Vector2(200f, 44f), new Vector2(0f, 1f), "0 KM/H", new Color(0.96f, 0.62f, 0.14f));
        Text vehName = CreateText("Vehicle_Name", panel.transform, font, 14, FontStyle.Bold,
            new Vector2(18f, -52f), new Vector2(420f, 22f), new Vector2(0f, 1f), "HATCHBACK  •  DRIVER", Color.white);
        Text hint = CreateText("Vehicle_Hint", panel.transform, font, 12, FontStyle.Normal,
            new Vector2(18f, -72f), new Vector2(430f, 20f), new Vector2(0f, 1f), "W/S Gas/Brake  •  A/D Steer  •  Space Handbrake  •  F Exit", new Color(0.76f, 0.84f, 0.92f));

        panel.SetActive(false);

        VehicleSpeedometerHUD hud = canvasObj.AddComponent<VehicleSpeedometerHUD>();
        hud.SetReferences(panel, speedText, vehName, hint);
    }

    private static void CreateSpeedBreaker(string name, Transform parent, Vector3 pos, Material mat)
    {
        GameObject bump = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bump.name = name;
        bump.transform.SetParent(parent, false);
        bump.transform.position = pos;
        bump.transform.localScale = new Vector3(0.95f, 0.09f, 12f);
        bump.GetComponent<Renderer>().sharedMaterial = mat;
        bump.isStatic = true;
    }

    private static void BuildCarSeat(string name, Transform parent, Vector3 pos, Material seatMat)
    {
        GameObject seat = new GameObject(name);
        seat.transform.SetParent(parent, false);
        seat.transform.localPosition = pos;
        CreatePart("Cushion", PrimitiveType.Cube, seat.transform, Vector3.zero, Vector3.zero, new Vector3(0.48f, 0.12f, 0.48f), seatMat);
        CreatePart("Back", PrimitiveType.Cube, seat.transform, new Vector3(0f, 0.34f, -0.22f), new Vector3(-12f, 0f, 0f), new Vector3(0.46f, 0.56f, 0.10f), seatMat);
        CreatePart("Headrest", PrimitiveType.Cube, seat.transform, new Vector3(0f, 0.70f, -0.28f), new Vector3(-8f, 0f, 0f), new Vector3(0.24f, 0.16f, 0.10f), seatMat);
    }

    private static Transform CreateMarker(string name, Transform parent, Vector3 localPos)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        return obj.transform;
    }

    private static GameObject CreatePart(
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
        return go;
    }

    private static Text CreateText(
        string name, Transform parent, Font font, int size, FontStyle style,
        Vector2 pos, Vector2 sizeDelta, Vector2 anchor, string content, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        Text txt = obj.AddComponent<Text>();
        txt.font = font;
        txt.fontSize = size;
        txt.fontStyle = style;
        txt.text = content;
        txt.color = color;
        txt.alignment = TextAnchor.MiddleLeft;
        txt.raycastTarget = false;

        RectTransform rt = txt.rectTransform;
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = sizeDelta;
        return txt;
    }

    private static void DestroyChildIfExists(Transform parent, string name)
    {
        Transform t = parent.Find(name);
        if (t != null) Object.DestroyImmediate(t.gameObject);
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

    private static Material GetOrCreateGlassMaterial(string name, Color color)
    {
        string path = $"{MaterialsFolder}/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
        if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.92f);
        EditorUtility.SetDirty(mat);
        return mat;
    }
}

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DoNumberi.Inventory;
using DoNumberi.Phone;
using DoNumberi.Player;
using DoNumberi.Player.StateMachine;
using DoNumberi.Vehicles;

public static class UpgradeToPureFPAndRealVehicles
{
    private const string ScenePath = "Assets/_Project/Scenes/Greybox_Playground.unity";
    private const string VehiclesDataFolder = "Assets/_Project/Data/Vehicles";
    private const string MaterialsFolder = "Assets/_Project/Materials/Greybox";
    private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player_FPS.prefab";
    private const string VehiclePrefabsFolder = "Assets/_Project/Prefabs/Vehicles";

    public static string BuildAll()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // 1. Remove PlayerBody_Visual & TP_CinemachineCamera from Player_FPS (Pure First-Person!)
        GameObject player = GameObject.Find("Player_FPS");
        if (player == null) return "ERROR: Player_FPS not found.";

        if (PrefabUtility.IsAnyPrefabInstanceRoot(player))
        {
            PrefabUtility.UnpackPrefabInstance(player, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        }

        Transform oldBody = player.transform.Find("PlayerBody_Visual");
        if (oldBody != null) Object.DestroyImmediate(oldBody.gameObject);

        Transform camRoot = player.transform.Find("CameraRoot");
        if (camRoot != null)
        {
            Transform oldTpCam = camRoot.Find("TP_CinemachineCamera");
            if (oldTpCam != null) Object.DestroyImmediate(oldTpCam.gameObject);
        }

        PlayerBodyVisual bodyComp = player.GetComponent<PlayerBodyVisual>();
        if (bodyComp != null) Object.DestroyImmediate(bodyComp);

        // Re-wire FSM cleanly without bodyVisual
        PlayerStateMachine fsm = player.GetComponent<PlayerStateMachine>();
        PlayerFPSController fps = player.GetComponent<PlayerFPSController>();
        PlayerInteractor interactor = player.GetComponent<PlayerInteractor>();
        LightMeleeController melee = player.GetComponent<LightMeleeController>();
        PhoneController phone = Object.FindAnyObjectByType<PhoneController>();
        InventoryUI invUI = Object.FindAnyObjectByType<InventoryUI>();

        if (fsm != null)
        {
            fsm.SetReferences(fps, interactor, melee, phone, invUI);
        }

        PrefabUtility.SaveAsPrefabAssetAndConnect(player, PlayerPrefabPath, InteractionMode.AutomatedAction);
        if (fsm != null)
        {
            fsm.SetReferences(fps, interactor, melee, phone, invUI);
            EditorUtility.SetDirty(fsm);
        }

        // 2. Rebuild real-life scaled, hollow-interior vehicles
        GameObject vehGroup = GameObject.Find("--- VEHICLES ---");
        if (vehGroup == null) vehGroup = new GameObject("--- VEHICLES ---");

        DestroyChildIfExists(vehGroup.transform, "Vehicle_Scooty");
        DestroyChildIfExists(vehGroup.transform, "Vehicle_ERickshaw");
        DestroyChildIfExists(vehGroup.transform, "Vehicle_Hatchback");

        VehicleSO scootySO = AssetDatabase.LoadAssetAtPath<VehicleSO>($"{VehiclesDataFolder}/veh_scooty.asset");
        VehicleSO erickshawSO = AssetDatabase.LoadAssetAtPath<VehicleSO>($"{VehiclesDataFolder}/veh_erickshaw.asset");
        VehicleSO hatchbackSO = AssetDatabase.LoadAssetAtPath<VehicleSO>($"{VehiclesDataFolder}/veh_hatchback.asset");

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
        Material matGlass = GetOrCreateGlassMaterial("Mat_Veh_ClearGlass", new Color(0.68f, 0.84f, 0.94f, 0.24f));

        // Real-life scaled Scooty (Honda Activa: 1.83m L x 0.70m W x 1.15m H)
        GameObject scooty = BuildRealScooty(vehGroup.transform, new Vector3(-4.5f, 0.02f, -8.5f), scootySO,
            matScooty, matScootyTrim, matMetal, matTire, matHeadlight, matTaillight, matSeat);

        // Real-life scaled E-Rickshaw (Delhi E-Rickshaw: 2.78m L x 1.10m W x 1.82m H)
        GameObject erick = BuildRealERickshaw(vehGroup.transform, new Vector3(0f, 0.02f, -9.0f), erickshawSO,
            matERick, matMetal, matSeat, matTire, matGlass, matHeadlight, matTaillight, matScootyTrim);

        // Real-life scaled Hatchback (Swift/WagonR RHD: 3.85m L x 1.74m W x 1.53m H, HOLLOW interior!)
        GameObject hatch = BuildRealHatchback(vehGroup.transform, new Vector3(5.4f, 0.02f, -9.2f), hatchbackSO,
            matHatch, matInterior, matSeat, matMetal, matTire, matGlass, matHeadlight, matTaillight, matScootyTrim);

        PrefabUtility.SaveAsPrefabAssetAndConnect(scooty, $"{VehiclePrefabsFolder}/Vehicle_Scooty.prefab", InteractionMode.AutomatedAction);
        PrefabUtility.SaveAsPrefabAssetAndConnect(erick, $"{VehiclePrefabsFolder}/Vehicle_ERickshaw.prefab", InteractionMode.AutomatedAction);
        PrefabUtility.SaveAsPrefabAssetAndConnect(hatch, $"{VehiclePrefabsFolder}/Vehicle_Hatchback.prefab", InteractionMode.AutomatedAction);

        // Update HUD controls text (remove V View)
        Text controlsTxt = GameObject.Find("Controls_Text")?.GetComponent<Text>();
        if (controlsTxt != null)
        {
            controlsTxt.text = "WASD Move | Shift Sprint | C/Ctrl Crouch | Space Jump | E Grab/Ride | F Drive | G Drop | LMB Hit | I/Tab Bag | ↑ Phone | MMB Cursor";
        }

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        return "Removed PlayerBody_Visual (Pure First-Person prototype) and rebuilt real-life scaled Scooty (1.83m), E-Rickshaw (2.78m), and hollow-interior RHD Hatchback (3.85m)!";
    }

    private static GameObject BuildRealScooty(
        Transform parent, Vector3 pos, VehicleSO so,
        Material bodyMat, Material trimMat, Material metalMat, Material tireMat,
        Material headMat, Material tailMat, Material seatMat)
    {
        GameObject root = new GameObject("Vehicle_Scooty");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;

        BoxCollider col = root.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.56f, 0f);
        col.size = new Vector3(0.74f, 1.12f, 1.84f);

        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = 110f;

        GameObject mesh = new GameObject("BodyMesh");
        mesh.transform.SetParent(root.transform, false);

        // Floorboard step-through
        CreatePart("Floorboard", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.24f, 0.08f), Vector3.zero, new Vector3(0.46f, 0.08f, 0.72f), trimMat);
        // Sculpted front apron
        CreatePart("FrontApron", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.62f, 0.56f), new Vector3(-14f, 0f, 0f), new Vector3(0.50f, 0.68f, 0.26f), bodyMat);
        // Rear side body panels
        CreatePart("RearBody", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.54f, -0.42f), Vector3.zero, new Vector3(0.52f, 0.36f, 0.88f), bodyMat);
        // Contoured dual seat (real 0.76m seat height)
        CreatePart("Seat", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.74f, -0.34f), Vector3.zero, new Vector3(0.36f, 0.11f, 0.72f), seatMat);
        // Rear chrome grab rail
        CreatePart("GrabRail", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.80f, -0.78f), Vector3.zero, new Vector3(0.38f, 0.05f, 0.22f), metalMat);
        // Front fork & mudguard
        CreatePart("FrontMudguard", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.44f, 0.66f), new Vector3(12f, 0f, 0f), new Vector3(0.22f, 0.08f, 0.40f), bodyMat);
        // Steering column & handlebar cowl
        CreatePart("HandleColumn", PrimitiveType.Cylinder, mesh.transform, new Vector3(0f, 0.86f, 0.48f), new Vector3(-16f, 0f, 0f), new Vector3(0.11f, 0.24f, 0.11f), trimMat);
        CreatePart("SpeedometerPod", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 1.04f, 0.43f), new Vector3(28f, 0f, 0f), new Vector3(0.26f, 0.12f, 0.16f), trimMat);
        CreatePart("HandleBar_L", PrimitiveType.Cylinder, mesh.transform, new Vector3(-0.26f, 1.04f, 0.42f), new Vector3(0f, 0f, 90f), new Vector3(0.045f, 0.16f, 0.045f), tireMat);
        CreatePart("HandleBar_R", PrimitiveType.Cylinder, mesh.transform, new Vector3(0.26f, 1.04f, 0.42f), new Vector3(0f, 0f, 90f), new Vector3(0.045f, 0.16f, 0.045f), tireMat);
        // Side mirrors (clear FP cockpit anchors!)
        CreatePart("MirrorStem_L", PrimitiveType.Cylinder, mesh.transform, new Vector3(-0.24f, 1.15f, 0.44f), new Vector3(0f, 0f, 18f), new Vector3(0.018f, 0.10f, 0.018f), metalMat);
        CreatePart("Mirror_L", PrimitiveType.Cube, mesh.transform, new Vector3(-0.30f, 1.24f, 0.44f), Vector3.zero, new Vector3(0.12f, 0.08f, 0.03f), trimMat);
        CreatePart("MirrorStem_R", PrimitiveType.Cylinder, mesh.transform, new Vector3(0.24f, 1.15f, 0.44f), new Vector3(0f, 0f, -18f), new Vector3(0.018f, 0.10f, 0.018f), metalMat);
        CreatePart("Mirror_R", PrimitiveType.Cube, mesh.transform, new Vector3(0.30f, 1.24f, 0.44f), Vector3.zero, new Vector3(0.12f, 0.08f, 0.03f), trimMat);
        // Headlight & tail light
        CreatePart("Headlight", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 1.03f, 0.52f), Vector3.zero, new Vector3(0.20f, 0.11f, 0.06f), headMat);
        CreatePart("Taillight", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.66f, -0.88f), Vector3.zero, new Vector3(0.22f, 0.09f, 0.05f), tailMat);
        // Real 0.44m wheels
        CreateWheel("Wheel_F", mesh.transform, new Vector3(0f, 0.22f, 0.64f), 0.44f, 0.10f, tireMat, metalMat);
        CreateWheel("Wheel_R", mesh.transform, new Vector3(0f, 0.22f, -0.60f), 0.44f, 0.11f, tireMat, metalMat);

        // Real seated eye height ~1.48m (Driver) / ~1.50m (Pillion Passenger)
        Transform driverSeat = CreateMarker("SeatPoint", root.transform, new Vector3(0f, 0.76f, -0.14f));
        Transform passengerSeat = CreateMarker("PassengerSeatPoint", root.transform, new Vector3(0f, 0.78f, -0.52f));
        Transform exit = CreateMarker("ExitPoint", root.transform, new Vector3(-1.05f, 0.05f, 0f));

        TwoWheelerController ctrl = root.AddComponent<TwoWheelerController>();
        ctrl.SetReferences(so, mesh.transform, driverSeat, passengerSeat, exit, 0.72f, 0.74f, true);
        return root;
    }

    private static GameObject BuildRealERickshaw(
        Transform parent, Vector3 pos, VehicleSO so,
        Material bodyMat, Material metalMat, Material seatMat, Material tireMat,
        Material glassMat, Material headMat, Material tailMat, Material trimMat)
    {
        GameObject root = new GameObject("Vehicle_ERickshaw");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;

        BoxCollider col = root.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.91f, 0f);
        col.size = new Vector3(1.16f, 1.82f, 2.78f);

        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = 350f;

        GameObject mesh = new GameObject("BodyMesh");
        mesh.transform.SetParent(root.transform, false);

        // Chassis floor deck
        CreatePart("FloorDeck", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.30f, -0.05f), Vector3.zero, new Vector3(1.06f, 0.12f, 2.40f), trimMat);
        // Front cowling / nose + steel bumper
        CreatePart("FrontCowling", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.68f, 1.02f), Vector3.zero, new Vector3(0.86f, 0.68f, 0.42f), bodyMat);
        CreatePart("FrontBumper", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.36f, 1.32f), Vector3.zero, new Vector3(0.92f, 0.08f, 0.10f), metalMat);
        // Clear windshield with tubular side frame
        CreatePart("WindshieldGlass", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 1.34f, 0.98f), new Vector3(-8f, 0f, 0f), new Vector3(0.98f, 0.68f, 0.03f), glassMat);
        CreatePart("Pillar_FL", PrimitiveType.Cylinder, mesh.transform, new Vector3(-0.52f, 1.08f, 0.92f), Vector3.zero, new Vector3(0.045f, 0.72f, 0.045f), metalMat);
        CreatePart("Pillar_FR", PrimitiveType.Cylinder, mesh.transform, new Vector3(0.52f, 1.08f, 0.92f), Vector3.zero, new Vector3(0.045f, 0.72f, 0.045f), metalMat);
        CreatePart("Pillar_RL", PrimitiveType.Cylinder, mesh.transform, new Vector3(-0.52f, 1.08f, -1.16f), Vector3.zero, new Vector3(0.045f, 0.72f, 0.045f), metalMat);
        CreatePart("Pillar_RR", PrimitiveType.Cylinder, mesh.transform, new Vector3(0.52f, 1.08f, -1.16f), Vector3.zero, new Vector3(0.045f, 0.72f, 0.045f), metalMat);
        // Canopy roof
        CreatePart("CanopyRoof", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 1.79f, -0.10f), Vector3.zero, new Vector3(1.16f, 0.08f, 2.38f), bodyMat);
        // Handlebar & dash pod (visible in FP driver view!)
        CreatePart("HandleColumn", PrimitiveType.Cylinder, mesh.transform, new Vector3(0f, 0.92f, 0.84f), new Vector3(-16f, 0f, 0f), new Vector3(0.08f, 0.24f, 0.08f), trimMat);
        CreatePart("Handlebar", PrimitiveType.Cylinder, mesh.transform, new Vector3(0f, 1.08f, 0.78f), new Vector3(0f, 0f, 90f), new Vector3(0.045f, 0.34f, 0.045f), tireMat);
        // Driver seat + backrest
        CreatePart("DriverSeat", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.64f, 0.34f), Vector3.zero, new Vector3(0.54f, 0.12f, 0.44f), seatMat);
        CreatePart("DriverBackrest", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.92f, 0.14f), new Vector3(-8f, 0f, 0f), new Vector3(0.54f, 0.42f, 0.10f), seatMat);
        // Rear passenger bench + backrest + side rails
        CreatePart("RearBench", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.62f, -0.78f), Vector3.zero, new Vector3(1.02f, 0.14f, 0.48f), seatMat);
        CreatePart("RearBackrest", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.94f, -1.04f), new Vector3(-6f, 0f, 0f), new Vector3(1.02f, 0.48f, 0.10f), seatMat);
        CreatePart("RearSidePanel_L", PrimitiveType.Cube, mesh.transform, new Vector3(-0.52f, 0.56f, -0.76f), Vector3.zero, new Vector3(0.05f, 0.42f, 0.76f), bodyMat);
        CreatePart("RearSidePanel_R", PrimitiveType.Cube, mesh.transform, new Vector3(0.52f, 0.56f, -0.76f), Vector3.zero, new Vector3(0.05f, 0.42f, 0.76f), bodyMat);
        // Lights
        CreatePart("Headlight", PrimitiveType.Sphere, mesh.transform, new Vector3(0f, 0.72f, 1.24f), Vector3.zero, new Vector3(0.20f, 0.18f, 0.12f), headMat);
        CreatePart("Taillight_L", PrimitiveType.Cube, mesh.transform, new Vector3(-0.40f, 0.54f, -1.24f), Vector3.zero, new Vector3(0.18f, 0.10f, 0.05f), tailMat);
        CreatePart("Taillight_R", PrimitiveType.Cube, mesh.transform, new Vector3(0.40f, 0.54f, -1.24f), Vector3.zero, new Vector3(0.18f, 0.10f, 0.05f), tailMat);
        // 3 Wheels (0.46m Ø)
        CreateWheel("Wheel_F", mesh.transform, new Vector3(0f, 0.23f, 1.06f), 0.46f, 0.10f, tireMat, metalMat);
        CreateWheel("Wheel_RL", mesh.transform, new Vector3(-0.52f, 0.23f, -0.84f), 0.46f, 0.11f, tireMat, metalMat);
        CreateWheel("Wheel_RR", mesh.transform, new Vector3(0.52f, 0.23f, -0.84f), 0.46f, 0.11f, tireMat, metalMat);

        // Eye heights: Driver ~1.42m, Passenger ~1.40m
        Transform driverSeat = CreateMarker("SeatPoint", root.transform, new Vector3(0f, 0.68f, 0.34f));
        Transform passengerSeat = CreateMarker("PassengerSeatPoint", root.transform, new Vector3(0f, 0.66f, -0.76f));
        Transform exit = CreateMarker("ExitPoint", root.transform, new Vector3(-1.35f, 0.05f, 0f));

        ThreeWheelerController ctrl = root.AddComponent<ThreeWheelerController>();
        ctrl.SetReferences(so, mesh.transform, driverSeat, passengerSeat, exit, 0.74f, 0.74f, true);
        return root;
    }

    private static GameObject BuildRealHatchback(
        Transform parent, Vector3 pos, VehicleSO so,
        Material bodyMat, Material interiorMat, Material seatMat, Material metalMat,
        Material tireMat, Material glassMat, Material headMat, Material tailMat, Material trimMat)
    {
        // Real Swift/WagonR dimensions: 3.85m L x 1.74m W x 1.53m H, HOLLOW interior cabin!
        GameObject root = new GameObject("Vehicle_Hatchback");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;

        BoxCollider col = root.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.76f, 0f);
        col.size = new Vector3(1.76f, 1.52f, 3.86f);

        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = 1050f;

        GameObject mesh = new GameObject("BodyMesh");
        mesh.transform.SetParent(root.transform, false);

        // Floor pan & bumpers
        CreatePart("FloorPan", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.28f, 0f), Vector3.zero, new Vector3(1.68f, 0.12f, 3.62f), interiorMat);
        CreatePart("FrontBumper", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.38f, 1.84f), Vector3.zero, new Vector3(1.72f, 0.28f, 0.20f), bodyMat);
        CreatePart("RearBumper", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.40f, -1.84f), Vector3.zero, new Vector3(1.72f, 0.30f, 0.20f), bodyMat);
        // Front engine bay + sloped hood
        CreatePart("EngineBay", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.58f, 1.38f), Vector3.zero, new Vector3(1.68f, 0.56f, 0.96f), bodyMat);
        CreatePart("Hood", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.88f, 1.34f), new Vector3(8f, 0f, 0f), new Vector3(1.66f, 0.08f, 0.98f), bodyMat);
        CreatePart("FrontGrille", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.58f, 1.87f), Vector3.zero, new Vector3(0.92f, 0.22f, 0.05f), trimMat);
        // Hollow left/right lower door panels (real open interior!)
        CreatePart("Door_Left", PrimitiveType.Cube, mesh.transform, new Vector3(-0.82f, 0.62f, -0.10f), Vector3.zero, new Vector3(0.10f, 0.62f, 2.25f), bodyMat);
        CreatePart("Door_Right", PrimitiveType.Cube, mesh.transform, new Vector3(0.82f, 0.62f, -0.10f), Vector3.zero, new Vector3(0.10f, 0.62f, 2.25f), bodyMat);
        // Rear hatch / trunk lower wall
        CreatePart("RearHatchLower", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.64f, -1.68f), Vector3.zero, new Vector3(1.68f, 0.66f, 0.28f), bodyMat);

        // Pillars (thin so FP visibility is crisp & realistic!)
        CreatePart("Pillar_AL", PrimitiveType.Cube, mesh.transform, new Vector3(-0.77f, 1.20f, 0.68f), new Vector3(-32f, 0f, 6f), new Vector3(0.08f, 0.68f, 0.09f), bodyMat);
        CreatePart("Pillar_AR", PrimitiveType.Cube, mesh.transform, new Vector3(0.77f, 1.20f, 0.68f), new Vector3(-32f, 0f, -6f), new Vector3(0.08f, 0.68f, 0.09f), bodyMat);
        CreatePart("Pillar_BL", PrimitiveType.Cube, mesh.transform, new Vector3(-0.79f, 1.20f, -0.26f), Vector3.zero, new Vector3(0.08f, 0.58f, 0.12f), trimMat);
        CreatePart("Pillar_BR", PrimitiveType.Cube, mesh.transform, new Vector3(0.79f, 1.20f, -0.26f), Vector3.zero, new Vector3(0.08f, 0.58f, 0.12f), trimMat);
        CreatePart("Pillar_CL", PrimitiveType.Cube, mesh.transform, new Vector3(-0.77f, 1.20f, -1.32f), new Vector3(16f, 0f, 0f), new Vector3(0.12f, 0.62f, 0.22f), bodyMat);
        CreatePart("Pillar_CR", PrimitiveType.Cube, mesh.transform, new Vector3(0.77f, 1.20f, -1.32f), new Vector3(16f, 0f, 0f), new Vector3(0.12f, 0.62f, 0.22f), bodyMat);
        // Thin Roof (Y = 1.49m — generous headroom above 1.24m FP eye height!)
        CreatePart("Roof", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 1.49f, -0.34f), Vector3.zero, new Vector3(1.52f, 0.08f, 2.02f), bodyMat);

        // Clear tinted glass panes (windshield + rear glass)
        CreatePart("Windshield", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 1.20f, 0.72f), new Vector3(-32f, 0f, 0f), new Vector3(1.48f, 0.66f, 0.03f), glassMat);
        CreatePart("RearGlass", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 1.20f, -1.42f), new Vector3(16f, 0f, 0f), new Vector3(1.42f, 0.58f, 0.03f), glassMat);

        // === FULL RHD INTERIOR COCKPIT ===
        // Dashboard console
        CreatePart("Dashboard", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.84f, 0.72f), Vector3.zero, new Vector3(1.54f, 0.28f, 0.42f), interiorMat);
        CreatePart("CenterConsole", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.50f, 0.18f), Vector3.zero, new Vector3(0.24f, 0.34f, 0.96f), interiorMat);
        CreatePart("GearLever", PrimitiveType.Cylinder, mesh.transform, new Vector3(0f, 0.74f, 0.38f), new Vector3(8f, 0f, 0f), new Vector3(0.035f, 0.14f, 0.035f), metalMat);
        CreatePart("GearKnob", PrimitiveType.Sphere, mesh.transform, new Vector3(0f, 0.88f, 0.40f), Vector3.zero, new Vector3(0.07f, 0.07f, 0.07f), trimMat);
        // RHD Instrument Cluster + Steering Wheel (Right side: X = +0.40m!)
        CreatePart("GaugeBinnacle", PrimitiveType.Cube, mesh.transform, new Vector3(0.40f, 0.98f, 0.66f), Vector3.zero, new Vector3(0.36f, 0.14f, 0.18f), trimMat);
        CreatePart("SteeringColumn", PrimitiveType.Cylinder, mesh.transform, new Vector3(0.40f, 0.90f, 0.52f), new Vector3(68f, 0f, 0f), new Vector3(0.07f, 0.14f, 0.07f), trimMat);
        CreatePart("SteeringWheelHub", PrimitiveType.Cylinder, mesh.transform, new Vector3(0.40f, 0.95f, 0.40f), new Vector3(68f, 0f, 0f), new Vector3(0.14f, 0.03f, 0.14f), tireMat);
        CreatePart("SteeringRimTop", PrimitiveType.Cube, mesh.transform, new Vector3(0.40f, 1.11f, 0.46f), new Vector3(-22f, 0f, 0f), new Vector3(0.22f, 0.04f, 0.04f), tireMat);
        CreatePart("SteeringRimBottom", PrimitiveType.Cube, mesh.transform, new Vector3(0.40f, 0.79f, 0.34f), new Vector3(-22f, 0f, 0f), new Vector3(0.22f, 0.04f, 0.04f), tireMat);
        CreatePart("SteeringRimL", PrimitiveType.Cube, mesh.transform, new Vector3(0.24f, 0.95f, 0.40f), new Vector3(-22f, 0f, 0f), new Vector3(0.04f, 0.28f, 0.04f), tireMat);
        CreatePart("SteeringRimR", PrimitiveType.Cube, mesh.transform, new Vector3(0.56f, 0.95f, 0.40f), new Vector3(-22f, 0f, 0f), new Vector3(0.04f, 0.28f, 0.04f), tireMat);
        // Interior Rearview Mirror & Wing Mirrors
        CreatePart("RearviewMirror", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 1.38f, 0.54f), Vector3.zero, new Vector3(0.24f, 0.07f, 0.04f), trimMat);
        CreatePart("WingMirror_L", PrimitiveType.Cube, mesh.transform, new Vector3(-0.96f, 0.96f, 0.68f), Vector3.zero, new Vector3(0.20f, 0.12f, 0.10f), bodyMat);
        CreatePart("WingMirror_R", PrimitiveType.Cube, mesh.transform, new Vector3(0.96f, 0.96f, 0.68f), Vector3.zero, new Vector3(0.20f, 0.12f, 0.10f), bodyMat);

        // Front Driver Seat (Right, +0.40m) & Passenger Seat (Left, -0.40m) + Rear Bench
        BuildCarSeat("DriverSeat", mesh.transform, new Vector3(0.40f, 0.48f, -0.02f), seatMat);
        BuildCarSeat("PassengerSeat", mesh.transform, new Vector3(-0.40f, 0.48f, -0.02f), seatMat);
        CreatePart("RearBench", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.52f, -0.96f), Vector3.zero, new Vector3(1.44f, 0.16f, 0.48f), seatMat);
        CreatePart("RearBackrest", PrimitiveType.Cube, mesh.transform, new Vector3(0f, 0.86f, -1.24f), new Vector3(-10f, 0f, 0f), new Vector3(1.44f, 0.52f, 0.12f), seatMat);

        // Headlights & Taillights
        CreatePart("Headlight_L", PrimitiveType.Cube, mesh.transform, new Vector3(-0.60f, 0.66f, 1.87f), Vector3.zero, new Vector3(0.32f, 0.15f, 0.05f), headMat);
        CreatePart("Headlight_R", PrimitiveType.Cube, mesh.transform, new Vector3(0.60f, 0.66f, 1.87f), Vector3.zero, new Vector3(0.32f, 0.15f, 0.05f), headMat);
        CreatePart("Taillight_L", PrimitiveType.Cube, mesh.transform, new Vector3(-0.62f, 0.72f, -1.84f), Vector3.zero, new Vector3(0.28f, 0.20f, 0.05f), tailMat);
        CreatePart("Taillight_R", PrimitiveType.Cube, mesh.transform, new Vector3(0.62f, 0.72f, -1.84f), Vector3.zero, new Vector3(0.28f, 0.20f, 0.05f), tailMat);

        // 4 Real-size Wheels (0.62m Ø, 2.45m wheelbase)
        CreateWheel("Wheel_FL", mesh.transform, new Vector3(-0.82f, 0.31f, 1.225f), 0.62f, 0.20f, tireMat, metalMat);
        CreateWheel("Wheel_FR", mesh.transform, new Vector3(0.82f, 0.31f, 1.225f), 0.62f, 0.20f, tireMat, metalMat);
        CreateWheel("Wheel_RL", mesh.transform, new Vector3(-0.82f, 0.31f, -1.225f), 0.62f, 0.20f, tireMat, metalMat);
        CreateWheel("Wheel_RR", mesh.transform, new Vector3(0.82f, 0.31f, -1.225f), 0.62f, 0.20f, tireMat, metalMat);

        // RHD Seats: Driver eye Y = 0.56 + 0.68 = 1.24m (clear below 1.49m roof!)
        Transform driverSeat = CreateMarker("SeatPoint", root.transform, new Vector3(0.40f, 0.56f, 0.02f));
        Transform passengerSeat = CreateMarker("PassengerSeatPoint", root.transform, new Vector3(-0.40f, 0.56f, 0.02f));
        Transform exit = CreateMarker("ExitPoint", root.transform, new Vector3(1.80f, 0.05f, 0.02f));

        FourWheelerController ctrl = root.AddComponent<FourWheelerController>();
        ctrl.SetReferences(so, mesh.transform, driverSeat, passengerSeat, exit, 0.68f, 0.68f, true);
        return root;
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

    private static void CreateWheel(string name, Transform parent, Vector3 pos, float diameter, float width, Material tireMat, Material rimMat)
    {
        GameObject tire = CreatePart(name, PrimitiveType.Cylinder, parent, pos, new Vector3(0f, 0f, 90f),
            new Vector3(diameter, width * 0.5f, diameter), tireMat);
        CreatePart("Rim", PrimitiveType.Cylinder, tire.transform, Vector3.zero, Vector3.zero,
            new Vector3(0.62f, 1.06f, 0.62f), rimMat);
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

        // Configure URP Lit Transparent Glass so FP driver sees clearly outside!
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

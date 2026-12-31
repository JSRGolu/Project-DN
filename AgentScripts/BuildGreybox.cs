using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Unity.Cinemachine;
using DoNumberi.Player;

public static class BuildGreybox
{
    private const string ScenePath = "Assets/_Project/Scenes/Greybox_Playground.unity";
    private const string MaterialsFolder = "Assets/_Project/Materials/Greybox";
    private const string PrefabsFolder = "Assets/_Project/Prefabs";

    public static string BuildAll()
    {
        EnsureFolder("Assets/_Project");
        EnsureFolder("Assets/_Project/Scenes");
        EnsureFolder("Assets/_Project/Materials");
        EnsureFolder(MaterialsFolder);
        EnsureFolder(PrefabsFolder);

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // Materials (clean URP Lit palette for greybox clarity)
        Material matGround = GetOrCreateMaterial("Mat_Ground", new Color(0.32f, 0.34f, 0.37f), 0.12f);
        Material matWall = GetOrCreateMaterial("Mat_Wall", new Color(0.62f, 0.61f, 0.58f), 0.15f);
        Material matWallAlt = GetOrCreateMaterial("Mat_WallAlt", new Color(0.49f, 0.52f, 0.55f), 0.18f);
        Material matRoof = GetOrCreateMaterial("Mat_Roof", new Color(0.42f, 0.37f, 0.34f), 0.15f);
        Material matAccent = GetOrCreateMaterial("Mat_Accent", new Color(0.86f, 0.58f, 0.18f), 0.25f);
        Material matCrate = GetOrCreateMaterial("Mat_Crate", new Color(0.66f, 0.48f, 0.28f), 0.20f);
        Material matDummy = GetOrCreateMaterial("Mat_Dummy", new Color(0.78f, 0.56f, 0.34f), 0.25f);
        Material matBat = GetOrCreateMaterial("Mat_CricketBat", new Color(0.84f, 0.69f, 0.45f), 0.28f);
        Material matGrip = GetOrCreateMaterial("Mat_Grip", new Color(0.16f, 0.17f, 0.20f), 0.45f);
        Material matCrowbar = GetOrCreateMaterial("Mat_Crowbar", new Color(0.72f, 0.18f, 0.16f), 0.55f);

        // Lighting polish
        GameObject dirLightObj = GameObject.Find("Directional Light");
        if (dirLightObj != null)
        {
            dirLightObj.transform.rotation = Quaternion.Euler(48f, -38f, 0f);
            Light light = dirLightObj.GetComponent<Light>();
            if (light != null)
            {
                light.color = new Color(1.0f, 0.96f, 0.88f);
                light.intensity = 1.6f;
                light.shadows = LightShadows.Soft;
            }
        }

        // Root groups
        GameObject envRoot = new GameObject("--- ENVIRONMENT ---");
        GameObject propsRoot = new GameObject("--- PROPS & TARGETS ---");
        GameObject weaponsRoot = new GameObject("--- WEAPONS ---");

        // 1. Flat Ground Slab (60m x 1m x 60m, top at Y = 0)
        CreateBlock("Ground_Slab", envRoot.transform, new Vector3(0f, -0.5f, 10f), new Vector3(60f, 1f, 60f), matGround, true);

        // 2. Main Jamna-Paar Style Alley (4.4m wide, 28m long, from Z = -4 to Z = 24)
        float alleyHalfWidth = 2.2f;
        // Left alley walls (with gap at Z = 0..2 for Barsati doorway)
        CreateBlock("Alley_Left_Building_A", envRoot.transform, new Vector3(-alleyHalfWidth - 2.5f, 3.5f, -3f), new Vector3(5f, 7f, 8f), matWall, true);
        CreateBlock("Alley_Left_Building_B", envRoot.transform, new Vector3(-alleyHalfWidth - 2.5f, 4.25f, 14f), new Vector3(5f, 8.5f, 16f), matWallAlt, true);
        // Right alley walls (solid stepped skyline)
        CreateBlock("Alley_Right_Building_A", envRoot.transform, new Vector3(alleyHalfWidth + 2.5f, 3.5f, 2f), new Vector3(5f, 7f, 14f), matWallAlt, true);
        CreateBlock("Alley_Right_Building_B", envRoot.transform, new Vector3(alleyHalfWidth + 2.5f, 5.0f, 16.5f), new Vector3(5f, 10f, 15f), matWall, true);
        // Simple balcony overhangs for vertical scale feel
        CreateBlock("Alley_Left_Balcony", envRoot.transform, new Vector3(-alleyHalfWidth + 0.35f, 3.6f, 10f), new Vector3(0.7f, 0.25f, 8f), matRoof, true);
        CreateBlock("Alley_Right_Balcony", envRoot.transform, new Vector3(alleyHalfWidth - 0.35f, 3.6f, 14f), new Vector3(0.7f, 0.25f, 6f), matRoof, true);
        // Alley end backstop wall
        CreateBlock("Alley_End_Backstop", envRoot.transform, new Vector3(0f, 2.5f, 26f), new Vector3(16f, 5f, 1f), matWall, true);

        // 3. Starter Barsati Room (Enterable box off the left side of the alley at Z = 3.5)
        GameObject barsati = new GameObject("Barsati_Room");
        barsati.transform.SetParent(envRoot.transform, false);
        CreateBlock("Barsati_Floor", barsati.transform, new Vector3(-6.2f, 0.05f, 3.5f), new Vector3(6f, 0.1f, 5f), matRoof, true);
        CreateBlock("Barsati_Ceiling", barsati.transform, new Vector3(-6.2f, 3.3f, 3.5f), new Vector3(6f, 0.2f, 5f), matRoof, true);
        CreateBlock("Barsati_BackWall", barsati.transform, new Vector3(-9.1f, 1.65f, 3.5f), new Vector3(0.25f, 3.3f, 5f), matWall, true);
        CreateBlock("Barsati_NorthWall", barsati.transform, new Vector3(-6.2f, 1.65f, 5.9f), new Vector3(6f, 3.3f, 0.25f), matWall, true);
        CreateBlock("Barsati_SouthWall", barsati.transform, new Vector3(-6.2f, 1.65f, 1.1f), new Vector3(6f, 3.3f, 0.25f), matWall, true);
        // Doorway wall (1.4m wide x 2.3m high opening centered at Z = 3.5)
        CreateBlock("Barsati_DoorWall_S", barsati.transform, new Vector3(-3.3f, 1.65f, 1.95f), new Vector3(0.25f, 3.3f, 1.7f), matWallAlt, true);
        CreateBlock("Barsati_DoorWall_N", barsati.transform, new Vector3(-3.3f, 1.65f, 5.05f), new Vector3(0.25f, 3.3f, 1.7f), matWallAlt, true);
        CreateBlock("Barsati_DoorWall_Header", barsati.transform, new Vector3(-3.3f, 2.8f, 3.5f), new Vector3(0.25f, 1.0f, 1.4f), matAccent, true);

        // 4. Crouch Test Arch (1.35m clearance underneath -> must crouch!)
        GameObject crouchArch = new GameObject("Crouch_Test_Arch");
        crouchArch.transform.SetParent(envRoot.transform, false);
        CreateBlock("Crouch_Beam", crouchArch.transform, new Vector3(0f, 2.15f, 10.5f), new Vector3(4.4f, 1.6f, 1.4f), matAccent, true);
        CreateBlock("Crouch_Sign_Low", crouchArch.transform, new Vector3(0f, 1.38f, 9.75f), new Vector3(4.4f, 0.12f, 0.12f), matWall, true);

        // 5. Jump, Step-Up & Ramp Test Course (past the crouch arch, Z = 13..22)
        CreateBlock("Step_Curb_0.25m", envRoot.transform, new Vector3(-1.3f, 0.125f, 13.5f), new Vector3(1.6f, 0.25f, 1.6f), matAccent, true);
        CreateBlock("Jump_Box_0.65m", envRoot.transform, new Vector3(1.1f, 0.325f, 14.5f), new Vector3(1.5f, 0.65f, 1.5f), matAccent, true);
        CreateBlock("Jump_Box_1.1m", envRoot.transform, new Vector3(1.1f, 0.55f, 16.5f), new Vector3(1.5f, 1.1f, 1.5f), matWallAlt, true);
        GameObject ramp = CreateBlock("Test_Ramp", envRoot.transform, new Vector3(-1.2f, 0.45f, 18.0f), new Vector3(1.8f, 0.25f, 4.2f), matRoof, true);
        ramp.transform.rotation = Quaternion.Euler(-16f, 0f, 0f);
        CreateBlock("Ramp_Platform", envRoot.transform, new Vector3(-1.2f, 0.95f, 21.1f), new Vector3(2.2f, 0.3f, 2.2f), matWallAlt, true);

        // 6. Weapon Table right near spawn (clearly visible at spawn!)
        CreateBlock("Weapon_Table", propsRoot.transform, new Vector3(1.25f, 0.45f, 2.6f), new Vector3(1.4f, 0.9f, 0.8f), matRoof, true);

        // 7. Grabbable Weapons: Cricket Bat & Crowbar
        CreateCricketBat(weaponsRoot.transform, new Vector3(0.92f, 1.12f, 2.6f), matBat, matGrip);
        CreateCrowbar(weaponsRoot.transform, new Vector3(1.58f, 1.10f, 2.6f), matCrowbar);

        // 8. Melee Test Dummies (capsule targets to whack and knock back)
        CreateDummy("Melee_Dummy_01", propsRoot.transform, new Vector3(0f, 0f, 6.2f), matDummy);
        CreateDummy("Melee_Dummy_02", propsRoot.transform, new Vector3(0.6f, 0f, 12.6f), matDummy);

        // 9. Knockable Physics Crates
        CreatePhysicsCrate("Physics_Crate_01", propsRoot.transform, new Vector3(-1.2f, 0.35f, 5.2f), 0.7f, matCrate);
        CreatePhysicsCrate("Physics_Crate_02", propsRoot.transform, new Vector3(-1.2f, 1.05f, 5.2f), 0.6f, matCrate);
        CreatePhysicsCrate("Physics_Crate_03", propsRoot.transform, new Vector3(1.3f, 0.35f, 6.4f), 0.65f, matCrate);

        // 10. Player + Cinemachine FP Camera
        GameObject mainCamObj = GameObject.Find("Main Camera");
        if (mainCamObj == null)
        {
            mainCamObj = new GameObject("Main Camera");
            mainCamObj.tag = "MainCamera";
            mainCamObj.AddComponent<Camera>();
            mainCamObj.AddComponent<AudioListener>();
        }
        mainCamObj.transform.position = new Vector3(0f, 1.62f, 0f);
        mainCamObj.transform.rotation = Quaternion.identity;

        Camera mainCam = mainCamObj.GetComponent<Camera>();
        if (mainCam != null)
        {
            mainCam.nearClipPlane = 0.05f;
            mainCam.fieldOfView = 72f;
        }
        if (mainCamObj.GetComponent<CinemachineBrain>() == null)
        {
            mainCamObj.AddComponent<CinemachineBrain>();
        }

        GameObject player = CreatePlayer(new Vector3(0f, 0.05f, 0f));
        PlayerFPSController fps = player.GetComponent<PlayerFPSController>();
        PlayerInteractor interactor = player.GetComponent<PlayerInteractor>();
        LightMeleeController melee = player.GetComponent<LightMeleeController>();

        // 11. Minimal Crosshair + Prompt HUD (uGUI Canvas)
        CreateHUD(interactor, melee, fps);

        // Save Player Prefab
        PrefabUtility.SaveAsPrefabAssetAndConnect(player, $"{PrefabsFolder}/Player_FPS.prefab", InteractionMode.AutomatedAction);

        // Save Scene
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        return $"Built greybox scene at {ScenePath} with player prefab, alley, Barsati room, crouch arch, jump course, Cricket Bat, Crowbar, 2 melee dummies, and 3 physics crates.";
    }

    private static GameObject CreatePlayer(Vector3 spawnPosition)
    {
        GameObject player = new GameObject("Player_FPS");
        player.transform.position = spawnPosition;
        player.transform.rotation = Quaternion.identity;

        CharacterController cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.35f;
        cc.slopeLimit = 45f;

        GameObject cameraRoot = new GameObject("CameraRoot");
        cameraRoot.transform.SetParent(player.transform, false);
        cameraRoot.transform.localPosition = new Vector3(0f, 1.62f, 0f);
        cameraRoot.transform.localRotation = Quaternion.identity;

        GameObject cmCamObj = new GameObject("FP_CinemachineCamera");
        cmCamObj.transform.SetParent(cameraRoot.transform, false);
        cmCamObj.transform.localPosition = Vector3.zero;
        cmCamObj.transform.localRotation = Quaternion.identity;
        CinemachineCamera cmCam = cmCamObj.AddComponent<CinemachineCamera>();
        cmCam.Priority = 10;
        LensSettings lens = cmCam.Lens;
        lens.FieldOfView = 72f;
        lens.NearClipPlane = 0.05f;
        cmCam.Lens = lens;

        GameObject handSocket = new GameObject("FP_HandSocket");
        handSocket.transform.SetParent(cameraRoot.transform, false);
        handSocket.transform.localPosition = new Vector3(0.36f, -0.24f, 0.56f);
        handSocket.transform.localRotation = Quaternion.identity;

        PlayerFPSController fps = player.AddComponent<PlayerFPSController>();
        SerializedObject fpsSO = new SerializedObject(fps);
        fpsSO.FindProperty("cameraRoot").objectReferenceValue = cameraRoot.transform;
        fpsSO.ApplyModifiedPropertiesWithoutUndo();

        PlayerInteractor interactor = player.AddComponent<PlayerInteractor>();
        interactor.SetCameraTransform(cameraRoot.transform);
        SerializedObject interactorSO = new SerializedObject(interactor);
        interactorSO.FindProperty("camTransform").objectReferenceValue = cameraRoot.transform;
        interactorSO.ApplyModifiedPropertiesWithoutUndo();

        LightMeleeController melee = player.AddComponent<LightMeleeController>();
        melee.SetReferences(cameraRoot.transform, handSocket.transform, fps);
        SerializedObject meleeSO = new SerializedObject(melee);
        meleeSO.FindProperty("camTransform").objectReferenceValue = cameraRoot.transform;
        meleeSO.FindProperty("handSocket").objectReferenceValue = handSocket.transform;
        meleeSO.FindProperty("fpsController").objectReferenceValue = fps;
        meleeSO.ApplyModifiedPropertiesWithoutUndo();

        return player;
    }

    private static void CreateCricketBat(Transform parent, Vector3 pos, Material woodMat, Material gripMat)
    {
        GameObject bat = new GameObject("Weapon_CricketBat");
        bat.transform.SetParent(parent, false);
        bat.transform.position = pos;
        bat.transform.rotation = Quaternion.Euler(0f, 18f, 90f);

        GameObject blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
        blade.name = "Blade";
        blade.transform.SetParent(bat.transform, false);
        blade.transform.localPosition = new Vector3(0f, 0.28f, 0f);
        blade.transform.localScale = new Vector3(0.11f, 0.56f, 0.045f);
        blade.GetComponent<Renderer>().sharedMaterial = woodMat;

        GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        handle.name = "Handle";
        handle.transform.SetParent(bat.transform, false);
        handle.transform.localPosition = new Vector3(0f, -0.14f, 0f);
        handle.transform.localScale = new Vector3(0.036f, 0.16f, 0.036f);
        handle.GetComponent<Renderer>().sharedMaterial = gripMat;

        Rigidbody rb = bat.AddComponent<Rigidbody>();
        rb.mass = 1.2f;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        GrabbableWeapon gw = bat.AddComponent<GrabbableWeapon>();
        gw.Configure("Cricket Bat", 28f, 2.5f, 9.5f, new Vector3(0f, -0.04f, 0f), new Vector3(18f, -12f, -14f));
    }

    private static void CreateCrowbar(Transform parent, Vector3 pos, Material crowbarMat)
    {
        GameObject bar = new GameObject("Weapon_Crowbar");
        bar.transform.SetParent(parent, false);
        bar.transform.position = pos;
        bar.transform.rotation = Quaternion.Euler(0f, -15f, 90f);

        GameObject shaft = GameObject.CreatePrimitive(PrimitiveType.Cube);
        shaft.name = "Shaft";
        shaft.transform.SetParent(bar.transform, false);
        shaft.transform.localPosition = new Vector3(0f, 0.05f, 0f);
        shaft.transform.localScale = new Vector3(0.036f, 0.68f, 0.036f);
        shaft.GetComponent<Renderer>().sharedMaterial = crowbarMat;

        GameObject hook = GameObject.CreatePrimitive(PrimitiveType.Cube);
        hook.name = "Hook";
        hook.transform.SetParent(bar.transform, false);
        hook.transform.localPosition = new Vector3(0.06f, 0.37f, 0f);
        hook.transform.localRotation = Quaternion.Euler(0f, 0f, -25f);
        hook.transform.localScale = new Vector3(0.14f, 0.036f, 0.036f);
        hook.GetComponent<Renderer>().sharedMaterial = crowbarMat;

        Rigidbody rb = bar.AddComponent<Rigidbody>();
        rb.mass = 1.6f;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        GrabbableWeapon gw = bar.AddComponent<GrabbableWeapon>();
        gw.Configure("Crowbar", 35f, 2.35f, 7.5f, new Vector3(0f, -0.06f, 0f), new Vector3(16f, -6f, -10f));
    }

    private static void CreateDummy(string name, Transform parent, Vector3 basePos, Material mat)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = basePos;

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Body";
        body.transform.SetParent(root.transform, false);
        body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        body.transform.localScale = new Vector3(0.62f, 0.9f, 0.62f);
        body.GetComponent<Renderer>().sharedMaterial = mat;

        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "Head";
        head.transform.SetParent(root.transform, false);
        head.transform.localPosition = new Vector3(0f, 1.98f, 0f);
        head.transform.localScale = Vector3.one * 0.42f;
        head.GetComponent<Renderer>().sharedMaterial = mat;

        root.AddComponent<MeleeDummyTarget>();
    }

    private static void CreatePhysicsCrate(string name, Transform parent, Vector3 pos, float size, Material mat)
    {
        GameObject crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        crate.name = name;
        crate.transform.SetParent(parent, false);
        crate.transform.position = pos;
        crate.transform.localScale = Vector3.one * size;
        crate.GetComponent<Renderer>().sharedMaterial = mat;

        Rigidbody rb = crate.AddComponent<Rigidbody>();
        rb.mass = 2.5f;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
    }

    private static GameObject CreateBlock(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool isStatic)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        go.isStatic = isStatic;
        return go;
    }

    private static void CreateHUD(PlayerInteractor interactor, LightMeleeController melee, PlayerFPSController fps)
    {
        GameObject canvasObj = new GameObject("HUD_Minimal");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Center Crosshair Dot
        GameObject dotObj = new GameObject("Crosshair_Dot");
        dotObj.transform.SetParent(canvasObj.transform, false);
        Image dot = dotObj.AddComponent<Image>();
        dot.color = new Color(1f, 1f, 1f, 0.85f);
        RectTransform dotRt = dot.rectTransform;
        dotRt.anchorMin = new Vector2(0.5f, 0.5f);
        dotRt.anchorMax = new Vector2(0.5f, 0.5f);
        dotRt.sizeDelta = new Vector2(6f, 6f);

        // Interact Prompt below crosshair
        Text prompt = CreateHudText("Prompt_Text", canvasObj.transform, font, 24, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -52f), new Vector2(520f, 40f),
            new Color(1f, 0.88f, 0.35f, 1f));
        prompt.gameObject.SetActive(false);

        // Top-left status bar
        Text status = CreateHudText("Status_Text", canvasObj.transform, font, 20, TextAnchor.UpperLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -24f), new Vector2(760f, 36f),
            new Color(0.95f, 0.96f, 0.98f, 0.95f));
        status.rectTransform.pivot = new Vector2(0f, 1f);

        // Bottom-left controls hint
        Text controls = CreateHudText("Controls_Text", canvasObj.transform, font, 17, TextAnchor.LowerLeft,
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 22f), new Vector2(1200f, 32f),
            new Color(0.86f, 0.88f, 0.92f, 0.88f));
        controls.rectTransform.pivot = new Vector2(0f, 0f);

        MinimalCrosshairHUD hud = canvasObj.AddComponent<MinimalCrosshairHUD>();
        hud.SetReferences(interactor, melee, fps, prompt, status, controls);
    }

    private static Text CreateHudText(
        string name, Transform parent, Font font, int fontSize, TextAnchor alignment,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        Text txt = obj.AddComponent<Text>();
        txt.font = font;
        txt.fontSize = fontSize;
        txt.alignment = alignment;
        txt.color = color;
        txt.raycastTarget = false;
        Shadow shadow = obj.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.75f);
        shadow.effectDistance = new Vector2(1.5f, -1.5f);

        RectTransform rt = txt.rectTransform;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        return txt;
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

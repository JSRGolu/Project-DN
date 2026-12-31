using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DoNumberi.Crafting;
using DoNumberi.Dealing;
using DoNumberi.Inventory;
using DoNumberi.LawAndTurf;
using DoNumberi.UI;
using DoNumberi.WorldAI;

public static class AddModules234ToGreybox
{
    private const string ScenePath = "Assets/_Project/Scenes/Greybox_Playground.unity";
    private const string MaterialsFolder = "Assets/_Project/Materials/Greybox";

    public static string BuildAll()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // 1. Add HeatIzzatManager & RunnerGigManager to _Managers
        GameObject managers = GameObject.Find("_Managers");
        if (managers == null) managers = new GameObject("_Managers");

        if (managers.GetComponent<HeatIzzatManager>() == null) managers.AddComponent<HeatIzzatManager>();
        RunnerGigManager gigMgr = managers.GetComponent<RunnerGigManager>();
        if (gigMgr == null) gigMgr = managers.AddComponent<RunnerGigManager>();

        // 2. Rebuild top-right HUD_EconomyRank with Garmi & Izzat line
        RebuildEconomyRankHUD();

        // 3. Clean previous Module 2/3/4 test groups if re-running
        DestroyIfExists("--- MODULE 2 (LAW & MUSCLE) ---");
        DestroyIfExists("--- MODULE 3 (STARTER LOOP) ---");
        DestroyIfExists("--- MODULE 4 (TRAFFIC & COWS) ---");
        DestroyIfExists("HUD_Minigame");

        Material matKhaki = GetOrCreateMaterial("Mat_Thulla_Khaki", new Color(0.66f, 0.58f, 0.41f), 0.20f);
        Material matRival = GetOrCreateMaterial("Mat_Rival_Red", new Color(0.84f, 0.28f, 0.26f), 0.22f);
        Material matBench = GetOrCreateMaterial("Mat_Workbench", new Color(0.42f, 0.34f, 0.24f), 0.24f);
        Material matPickupGlow = GetOrCreateMaterial("Mat_Beacon_Gold", new Color(0.96f, 0.68f, 0.14f), 0.65f);
        Material matDropGlow = GetOrCreateMaterial("Mat_Beacon_Green", new Color(0.14f, 0.84f, 0.48f), 0.65f);
        Material matCow = GetOrCreateMaterial("Mat_StrayCow", new Color(0.92f, 0.90f, 0.84f), 0.18f);
        Material matCowSpot = GetOrCreateMaterial("Mat_CowSpot", new Color(0.48f, 0.34f, 0.22f), 0.18f);
        Material matTrafficAuto = GetOrCreateMaterial("Mat_Traffic_Auto", new Color(0.94f, 0.78f, 0.12f), 0.52f);
        Material matTrafficCar = GetOrCreateMaterial("Mat_Traffic_Car", new Color(0.62f, 0.66f, 0.72f), 0.60f);
        Material matTrafficTempo = GetOrCreateMaterial("Mat_Traffic_Tempo", new Color(0.18f, 0.50f, 0.42f), 0.45f);

        // === MODULE 2: BEAT THULLA & RIVAL NPC ===
        GameObject mod2 = new GameObject("--- MODULE 2 (LAW & MUSCLE) ---");

        GameObject thulla = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        thulla.name = "BeatThulla_NPC";
        thulla.transform.SetParent(mod2.transform, false);
        thulla.transform.position = new Vector3(1.1f, 0.95f, 4.0f);
        thulla.transform.localScale = new Vector3(0.68f, 0.95f, 0.68f);
        thulla.GetComponent<Renderer>().sharedMaterial = matKhaki;
        GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cap.name = "PoliceCap";
        cap.transform.SetParent(thulla.transform, false);
        cap.transform.localPosition = new Vector3(0f, 0.95f, 0f);
        cap.transform.localScale = new Vector3(0.85f, 0.16f, 0.85f);
        cap.GetComponent<Renderer>().sharedMaterial = matKhaki;
        Object.DestroyImmediate(cap.GetComponent<Collider>());
        BeatThullaAI thullaAI = thulla.AddComponent<BeatThullaAI>();
        thullaAI.SetPatrolPoints(new Vector3(1.1f, 0.95f, 2.5f), new Vector3(1.1f, 0.95f, 15.0f));

        GameObject rival = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        rival.name = "RivalGoon_NPC";
        rival.transform.SetParent(mod2.transform, false);
        rival.transform.position = new Vector3(-0.9f, 0.95f, 8.8f);
        rival.transform.localScale = new Vector3(0.70f, 0.95f, 0.70f);
        rival.GetComponent<Renderer>().sharedMaterial = matRival;
        rival.AddComponent<CivilianRivalNPC>();

        // === MODULE 3: 2-STEP WORKBENCH & RUNNER GIG ===
        GameObject mod3 = new GameObject("--- MODULE 3 (STARTER LOOP) ---");

        // Minigame Timing Bar UI
        BuildMinigameHUD(out GameObject miniPanel, out RectTransform marker, out Text stepLabel);

        GameObject bench = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bench.name = "Gaffar_2Step_Bench";
        bench.transform.SetParent(mod3.transform, false);
        bench.transform.position = new Vector3(-5.0f, 0.45f, 4.9f);
        bench.transform.localScale = new Vector3(1.6f, 0.9f, 0.85f);
        bench.GetComponent<Renderer>().sharedMaterial = matBench;
        bench.isStatic = true;

        PropertyStorageHub hub = Object.FindAnyObjectByType<PropertyStorageHub>();
        ItemSO elaichi = AssetDatabase.LoadAssetAtPath<ItemSO>("Assets/_Project/Data/Items/item_elaichi.asset");
        ItemSO aphone = AssetDatabase.LoadAssetAtPath<ItemSO>("Assets/_Project/Data/Items/item_aphone16.asset");
        TwoStepCounterfeitStation station = bench.AddComponent<TwoStepCounterfeitStation>();
        station.SetReferences(hub, elaichi, aphone, miniPanel, marker, stepLabel);

        // Runner Gig Pickup & Drop Beacons
        GameObject pickupObj = CreateGigBeacon("RunnerGig_Pickup", mod3.transform, new Vector3(-1.3f, 0.55f, 4.1f), matPickupGlow, false);
        GameObject dropObj = CreateGigBeacon("RunnerGig_Drop", mod3.transform, new Vector3(0.0f, 0.55f, 19.5f), matDropGlow, true);
        gigMgr.SetBeacons(pickupObj, dropObj);
        SerializedObject gigSO = new SerializedObject(gigMgr);
        gigSO.FindProperty("pickupBeacon").objectReferenceValue = pickupObj;
        gigSO.FindProperty("dropBeacon").objectReferenceValue = dropObj;
        gigSO.ApplyModifiedPropertiesWithoutUndo();

        // === MODULE 4: POOLED TRAFFIC LOOP & STRAY COWS ===
        GameObject mod4 = new GameObject("--- MODULE 4 (TRAFFIC & COWS) ---");

        // Closed 2-lane loop running cleanly past parked vehicles along Z = -16.6 (eastbound) & Z = -13.2 (westbound)
        GameObject laneObj = new GameObject("Traffic_LaneLoop");
        laneObj.transform.SetParent(mod4.transform, false);
        RoadLanePath lane = laneObj.AddComponent<RoadLanePath>();
        lane.SetWaypoints(new List<Vector3>
        {
            new Vector3(-24f, 0.05f, -16.6f),
            new Vector3(-8f, 0.05f, -16.6f),
            new Vector3(8f, 0.05f, -16.6f),
            new Vector3(24f, 0.05f, -16.6f),
            new Vector3(26.5f, 0.05f, -14.9f),
            new Vector3(24f, 0.05f, -13.2f),
            new Vector3(8f, 0.05f, -13.2f),
            new Vector3(-8f, 0.05f, -13.2f),
            new Vector3(-24f, 0.05f, -13.2f),
            new Vector3(-26.5f, 0.05f, -14.9f)
        });

        List<PooledTrafficVehicle> pooled = new();
        Material[] tMats = { matTrafficAuto, matTrafficCar, matTrafficTempo };
        Vector3[] tScales = { new Vector3(1.25f, 1.45f, 2.4f), new Vector3(1.7f, 1.3f, 3.6f), new Vector3(1.85f, 2.0f, 4.2f) };
        float[] tSpeeds = { 5.2f, 6.8f, 4.8f };

        for (int i = 0; i < 8; i++)
        {
            int kind = i % 3;
            GameObject vObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            vObj.name = $"Traffic_Car_{i:00}";
            vObj.transform.SetParent(mod4.transform, false);
            vObj.transform.localScale = tScales[kind];
            vObj.GetComponent<Renderer>().sharedMaterial = tMats[kind];

            PooledTrafficVehicle ptv = vObj.AddComponent<PooledTrafficVehicle>();
            ptv.AssignLane(lane, i / 8f, tSpeeds[kind]);
            pooled.Add(ptv);
        }

        SplineTrafficManager trafficMgr = mod4.AddComponent<SplineTrafficManager>();
        trafficMgr.SetVehicles(pooled);

        // 2 Stray Cows on the traffic road!
        CreateStrayCow("StrayCow_01", mod4.transform, new Vector3(-2.5f, 0.65f, -16.6f), matCow, matCowSpot);
        CreateStrayCow("StrayCow_02", mod4.transform, new Vector3(11.0f, 0.65f, -13.2f), matCow, matCowSpot);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        return "Wired Modules 2, 3, and 4: HeatIzzatManager, BeatThullaAI, CivilianRivalNPC, 2-Step Bench + HUD, Runner Gig beacons, 8 pooled traffic cars, and 2 Stray Cows!";
    }

    private static void CreateStrayCow(string name, Transform parent, Vector3 pos, Material bodyMat, Material spotMat)
    {
        GameObject cow = new GameObject(name);
        cow.transform.SetParent(parent, false);
        cow.transform.position = pos;

        BoxCollider col = cow.AddComponent<BoxCollider>();
        col.size = new Vector3(0.9f, 1.25f, 2.0f);
        Rigidbody rb = cow.AddComponent<Rigidbody>();
        rb.isKinematic = true;

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "Body";
        body.transform.SetParent(cow.transform, false);
        body.transform.localScale = new Vector3(0.82f, 0.78f, 1.65f);
        body.GetComponent<Renderer>().sharedMaterial = bodyMat;
        Object.DestroyImmediate(body.GetComponent<Collider>());

        GameObject hump = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        hump.name = "Hump";
        hump.transform.SetParent(cow.transform, false);
        hump.transform.localPosition = new Vector3(0f, 0.44f, 0.35f);
        hump.transform.localScale = new Vector3(0.45f, 0.32f, 0.45f);
        hump.GetComponent<Renderer>().sharedMaterial = spotMat;
        Object.DestroyImmediate(hump.GetComponent<Collider>());

        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Cube);
        head.name = "Head";
        head.transform.SetParent(cow.transform, false);
        head.transform.localPosition = new Vector3(0f, 0.25f, 1.02f);
        head.transform.localScale = new Vector3(0.42f, 0.42f, 0.52f);
        head.GetComponent<Renderer>().sharedMaterial = bodyMat;
        Object.DestroyImmediate(head.GetComponent<Collider>());

        cow.AddComponent<StrayCowActor>();
    }

    private static GameObject CreateGigBeacon(string name, Transform parent, Vector3 pos, Material mat, bool isDrop)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.position = pos;
        obj.transform.localScale = new Vector3(0.75f, 0.55f, 0.75f);
        obj.GetComponent<Renderer>().sharedMaterial = mat;

        RunnerGigInteractable interact = obj.AddComponent<RunnerGigInteractable>();
        interact.SetAsDropPoint(isDrop);
        return obj;
    }

    private static void RebuildEconomyRankHUD()
    {
        DestroyIfExists("HUD_EconomyRank");
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        GameObject canvasObj = new GameObject("HUD_EconomyRank");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject panel = new GameObject("TopRight_Panel");
        panel.transform.SetParent(canvasObj.transform, false);
        Image bg = panel.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.08f, 0.14f, 0.84f);
        RectTransform rt = bg.rectTransform;
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-28f, -24f);
        rt.sizeDelta = new Vector2(410f, 118f);

        Text kaala = CreateHudText("Kaala_Text", panel.transform, font, 18, FontStyle.Bold,
            new Vector2(-16f, -10f), new Vector2(378f, 24f), "₹ 2,500  KAALA", new Color(0.96f, 0.62f, 0.14f));
        Text safed = CreateHudText("Safed_Text", panel.transform, font, 15, FontStyle.Bold,
            new Vector2(-16f, -35f), new Vector2(378f, 22f), "₹ 47  SAFED", new Color(0.22f, 0.74f, 0.97f));
        Text rank = CreateHudText("Rank_Text", panel.transform, font, 13, FontStyle.Bold,
            new Vector2(-16f, -60f), new Vector2(378f, 20f), "R0 · Chirkut I  (0 / 1,000 XP)", new Color(0.90f, 0.94f, 0.98f));
        Text garmiIzzat = CreateHudText("GarmiIzzat_Text", panel.transform, font, 13, FontStyle.Bold,
            new Vector2(-16f, -84f), new Vector2(378f, 20f), "GARMI: 0 (Thanda)  •  IZZAT: 55% (Aam Aadmi)", new Color(0.32f, 0.88f, 0.60f));

        EconomyRankHUD hud = canvasObj.AddComponent<EconomyRankHUD>();
        hud.SetReferences(kaala, safed, rank, garmiIzzat);
    }

    private static void BuildMinigameHUD(out GameObject panel, out RectTransform marker, out Text label)
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        GameObject canvasObj = new GameObject("HUD_Minigame");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 25;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        panel = new GameObject("TimingBar_Panel");
        panel.transform.SetParent(canvasObj.transform, false);
        Image bg = panel.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.08f, 0.14f, 0.94f);
        RectTransform pRt = bg.rectTransform;
        pRt.anchorMin = new Vector2(0.5f, 0.5f);
        pRt.anchorMax = new Vector2(0.5f, 0.5f);
        pRt.sizeDelta = new Vector2(560f, 130f);

        GameObject lblObj = new GameObject("Step_Label");
        lblObj.transform.SetParent(panel.transform, false);
        label = lblObj.AddComponent<Text>();
        label.font = font;
        label.fontSize = 15;
        label.fontStyle = FontStyle.Bold;
        label.color = Color.white;
        label.alignment = TextAnchor.MiddleCenter;
        label.rectTransform.anchorMin = new Vector2(0.5f, 1f);
        label.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        label.rectTransform.anchoredPosition = new Vector2(0f, -28f);
        label.rectTransform.sizeDelta = new Vector2(520f, 32f);

        GameObject track = new GameObject("Track");
        track.transform.SetParent(panel.transform, false);
        Image tImg = track.AddComponent<Image>();
        tImg.color = new Color(0.16f, 0.22f, 0.32f, 1f);
        RectTransform tRt = tImg.rectTransform;
        tRt.anchorMin = new Vector2(0.5f, 0.5f);
        tRt.anchorMax = new Vector2(0.5f, 0.5f);
        tRt.anchoredPosition = new Vector2(0f, -14f);
        tRt.sizeDelta = new Vector2(460f, 28f);

        GameObject sweet = new GameObject("SweetSpot");
        sweet.transform.SetParent(track.transform, false);
        Image sImg = sweet.AddComponent<Image>();
        sImg.color = new Color(0.14f, 0.80f, 0.44f, 0.9f);
        RectTransform sRt = sImg.rectTransform;
        sRt.anchorMin = new Vector2(0.5f, 0.5f);
        sRt.anchorMax = new Vector2(0.5f, 0.5f);
        sRt.sizeDelta = new Vector2(88f, 28f);

        GameObject mObj = new GameObject("Cursor_Marker");
        mObj.transform.SetParent(track.transform, false);
        Image mImg = mObj.AddComponent<Image>();
        mImg.color = new Color(1.0f, 0.88f, 0.20f, 1f);
        marker = mImg.rectTransform;
        marker.anchorMin = new Vector2(0.5f, 0.5f);
        marker.anchorMax = new Vector2(0.5f, 0.5f);
        marker.sizeDelta = new Vector2(12f, 38f);

        panel.SetActive(false);
    }

    private static Text CreateHudText(
        string name, Transform parent, Font font, int size, FontStyle style,
        Vector2 pos, Vector2 sizeDelta, string content, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        Text txt = obj.AddComponent<Text>();
        txt.font = font;
        txt.fontSize = size;
        txt.fontStyle = style;
        txt.text = content;
        txt.color = color;
        txt.alignment = TextAnchor.MiddleRight;
        txt.raycastTarget = false;

        RectTransform rt = txt.rectTransform;
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = sizeDelta;
        return txt;
    }

    private static void DestroyIfExists(string name)
    {
        GameObject go = GameObject.Find(name);
        if (go != null) Object.DestroyImmediate(go);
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
}

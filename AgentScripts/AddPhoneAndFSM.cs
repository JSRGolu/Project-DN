using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DoNumberi.Inventory;
using DoNumberi.Phone;
using DoNumberi.Player;
using DoNumberi.Player.StateMachine;

public static class AddPhoneAndFSM
{
    private const string ScenePath = "Assets/_Project/Scenes/Greybox_Playground.unity";
    private const string PrefabPath = "Assets/_Project/Prefabs/Player_FPS.prefab";

    private static readonly string[] AppGlyphs = { "CK", "SJ", "₹", "NK", "RD", "RG", "DN", "CH", "ST" };
    private static readonly string[] AppShortNames = { "ChatKaro", "Sampark", "DesiPay", "Naksha", "Recipes", "Register", "News", "Chalo", "Settings" };
    private static readonly int[] AppBadges = { 1, 0, 0, 0, 0, 0, 1, 0, 0 };
    private static readonly Color[] AppColors =
    {
        new Color(0.09f, 0.64f, 0.29f),
        new Color(0.96f, 0.62f, 0.14f),
        new Color(0.22f, 0.74f, 0.97f),
        new Color(0.66f, 0.33f, 0.97f),
        new Color(0.94f, 0.48f, 0.20f),
        new Color(0.84f, 0.72f, 0.48f),
        new Color(0.92f, 0.26f, 0.28f),
        new Color(0.14f, 0.78f, 0.68f),
        new Color(0.58f, 0.64f, 0.72f)
    };

    public static string BuildAll()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        GameObject player = GameObject.Find("Player_FPS");
        if (player == null) return "ERROR: Player_FPS not found.";

        // Clean previous HUD_Phone if re-running
        GameObject oldPhoneCanvas = GameObject.Find("HUD_Phone");
        if (oldPhoneCanvas != null) Object.DestroyImmediate(oldPhoneCanvas);

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // === BUILD HUD_PHONE CANVAS ===
        GameObject canvasObj = new GameObject("HUD_Phone");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 15;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();

        // Phone outer bezel (bottom-right GTA 5 position)
        GameObject frameObj = CreateBox("Phone_Frame", canvasObj.transform,
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(-34f, -640f), new Vector2(316f, 548f),
            new Color(0.05f, 0.07f, 0.11f, 0.98f));
        Outline frameOutline = frameObj.AddComponent<Outline>();
        frameOutline.effectColor = new Color(0.28f, 0.34f, 0.44f, 1f);
        frameOutline.effectDistance = new Vector2(2f, -2f);
        RectTransform phoneFrame = frameObj.GetComponent<RectTransform>();

        // Inner screen area
        GameObject screenObj = CreateBox("Phone_Screen", frameObj.transform,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero, new Color(0.07f, 0.11f, 0.18f, 1f));
        RectTransform sRt = screenObj.GetComponent<RectTransform>();
        sRt.offsetMin = new Vector2(12f, 18f);
        sRt.offsetMax = new Vector2(-12f, -18f);

        // Top status bar
        CreateBox("Status_Bar", screenObj.transform,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            Vector2.zero, new Vector2(0f, 34f), new Color(0.04f, 0.06f, 0.10f, 0.95f));
        Text clockText = CreateText("Clock_Text", screenObj.transform, font, 14, FontStyle.Bold,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(14f, -7f), new Vector2(90f, 22f), "12:00", Color.white, TextAnchor.MiddleLeft);
        CreateText("Signal_Text", screenObj.transform, font, 12, FontStyle.Bold,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-14f, -7f), new Vector2(110f, 22f), "JIO 5G • 84%", new Color(0.76f, 0.84f, 0.92f), TextAnchor.MiddleRight);

        // === HOME SCREEN (3x3 App Grid) ===
        GameObject homePanel = new GameObject("Home_Screen");
        homePanel.transform.SetParent(screenObj.transform, false);
        Stretch(homePanel.AddComponent<RectTransform>(), 0f, 0f, 0f, -34f);

        CreateText("OS_Title", homePanel.transform, font, 16, FontStyle.Bold,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -14f), new Vector2(260f, 28f), "JUGAADOS v2.1", new Color(0.96f, 0.62f, 0.14f), TextAnchor.MiddleCenter);

        GameObject gridObj = new GameObject("App_Grid");
        gridObj.transform.SetParent(homePanel.transform, false);
        RectTransform gRt = gridObj.AddComponent<RectTransform>();
        gRt.anchorMin = new Vector2(0.5f, 1f);
        gRt.anchorMax = new Vector2(0.5f, 1f);
        gRt.pivot = new Vector2(0.5f, 1f);
        gRt.anchoredPosition = new Vector2(0f, -54f);
        gRt.sizeDelta = new Vector2(266f, 336f);

        GridLayoutGroup grid = gridObj.AddComponent<GridLayoutGroup>();
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 3;
        grid.cellSize = new Vector2(82f, 102f);
        grid.spacing = new Vector2(10f, 10f);

        Image[] tileBgs = new Image[9];
        Outline[] tileOutlines = new Outline[9];

        for (int i = 0; i < 9; i++)
        {
            GameObject tile = new GameObject($"AppTile_{AppShortNames[i]}");
            tile.transform.SetParent(gridObj.transform, false);
            Image bg = tile.AddComponent<Image>();
            bg.color = new Color(0.11f, 0.16f, 0.25f, 0.96f);
            Outline outline = tile.AddComponent<Outline>();
            outline.effectColor = new Color(0.96f, 0.62f, 0.14f, 1f);
            outline.effectDistance = new Vector2(2f, -2f);
            outline.enabled = (i == 0);

            tileBgs[i] = bg;
            tileOutlines[i] = outline;

            // Color icon badge
            GameObject icon = CreateBox("Icon", tile.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -12f), new Vector2(52f, 52f), AppColors[i]);
            CreateText("Glyph", icon.transform, font, 20, FontStyle.Bold,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, AppGlyphs[i], Color.white, TextAnchor.MiddleCenter);

            if (AppBadges[i] > 0)
            {
                GameObject badge = CreateBox("Badge", icon.transform,
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(5f, 5f), new Vector2(20f, 20f), new Color(0.92f, 0.20f, 0.22f));
                CreateText("Count", badge.transform, font, 11, FontStyle.Bold,
                    Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                    Vector2.zero, Vector2.zero, AppBadges[i].ToString(), Color.white, TextAnchor.MiddleCenter);
            }

            CreateText("Label", tile.transform, font, 12, FontStyle.Bold,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 8f), new Vector2(78f, 22f), AppShortNames[i], new Color(0.92f, 0.95f, 0.99f), TextAnchor.MiddleCenter);
        }

        // Bottom selected app name + controls footer
        Text selectedName = CreateText("Selected_AppName", homePanel.transform, font, 18, FontStyle.Bold,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 38f), new Vector2(260f, 30f), "ChatKaro", Color.white, TextAnchor.MiddleCenter);

        CreateText("Home_Footer", homePanel.transform, font, 11, FontStyle.Normal,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 12f), new Vector2(266f, 20f), "Arrows/Scroll  •  LMB Open  •  RMB Close", new Color(0.68f, 0.76f, 0.86f), TextAnchor.MiddleCenter);

        // === APP VIEW SCREEN ===
        GameObject appPanel = new GameObject("App_Screen");
        appPanel.transform.SetParent(screenObj.transform, false);
        Stretch(appPanel.AddComponent<RectTransform>(), 0f, 0f, 0f, -34f);

        GameObject headerObj = CreateBox("App_HeaderBar", appPanel.transform,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            Vector2.zero, new Vector2(0f, 44f), AppColors[0]);
        Image headerBar = headerObj.GetComponent<Image>();
        Text headerTitle = CreateText("App_HeaderTitle", headerObj.transform, font, 16, FontStyle.Bold,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero, "CHATKARO", Color.white, TextAnchor.MiddleCenter);

        Text bodyText = CreateText("App_BodyText", appPanel.transform, font, 14, FontStyle.Normal,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -64f), new Vector2(-30f, 340f), "", new Color(0.92f, 0.95f, 0.99f), TextAnchor.UpperLeft);

        Text footerHint = CreateText("App_FooterHint", appPanel.transform, font, 11, FontStyle.Bold,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 14f), new Vector2(266f, 24f), "RMB / BACKSPACE Back", new Color(0.76f, 0.82f, 0.90f), TextAnchor.MiddleCenter);
        appPanel.SetActive(false);

        PhoneController phoneCtrl = canvasObj.AddComponent<PhoneController>();
        phoneCtrl.SetReferences(phoneFrame, homePanel, appPanel, clockText, selectedName,
            tileBgs, tileOutlines, headerBar, headerTitle, bodyText, footerHint);

        // Toast Notification Banner
        GameObject toastObj = CreateBox("Notification_Toast", canvasObj.transform,
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(-34f, -120f), new Vector2(316f, 76f), new Color(0.06f, 0.10f, 0.17f, 0.96f));
        Outline toastOutline = toastObj.AddComponent<Outline>();
        toastOutline.effectColor = new Color(0.96f, 0.62f, 0.14f, 0.9f);
        toastOutline.effectDistance = new Vector2(1.5f, -1.5f);
        Text toastTitle = CreateText("Toast_Title", toastObj.transform, font, 13, FontStyle.Bold,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
            new Vector2(14f, -10f), new Vector2(-28f, 20f), "ChatKaro", new Color(0.96f, 0.62f, 0.14f), TextAnchor.MiddleLeft);
        Text toastBody = CreateText("Toast_Body", toastObj.transform, font, 12, FontStyle.Normal,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f),
            new Vector2(14f, 10f), new Vector2(-28f, 36f), "", Color.white, TextAnchor.UpperLeft);
        toastObj.SetActive(false);

        PhoneNotificationUI toastUI = canvasObj.AddComponent<PhoneNotificationUI>();
        toastUI.SetReferences(toastObj.GetComponent<RectTransform>(), toastTitle, toastBody);

        // === ATTACH & WIRE PLAYER STATE MACHINE ===
        PlayerStateMachine fsm = player.GetComponent<PlayerStateMachine>();
        if (fsm == null) fsm = player.AddComponent<PlayerStateMachine>();

        PlayerFPSController fps = player.GetComponent<PlayerFPSController>();
        PlayerInteractor interactor = player.GetComponent<PlayerInteractor>();
        LightMeleeController melee = player.GetComponent<LightMeleeController>();
        PlayerBodyVisual bodyVisual = player.GetComponent<PlayerBodyVisual>();
        InventoryUI invUI = Object.FindAnyObjectByType<InventoryUI>();

        fsm.SetReferences(fps, interactor, melee, bodyVisual, phoneCtrl, invUI);

        // Widen HUD_Minimal Status_Text & update Controls_Text
        Text statusTxt = GameObject.Find("Status_Text")?.GetComponent<Text>();
        if (statusTxt != null) statusTxt.rectTransform.sizeDelta = new Vector2(1280f, 36f);
        Text controlsTxt = GameObject.Find("Controls_Text")?.GetComponent<Text>();
        if (controlsTxt != null)
        {
            controlsTxt.text = "WASD Move | Shift Sprint | C/Ctrl Crouch | Space Jump | E Grab | G Drop | LMB Hit | I/Tab Bag | ↑ Phone | V View | MMB Cursor";
        }

        // Save Player Prefab with PlayerStateMachine attached (scene-object refs null cleanly in prefab; auto-resolved in Start())
        PrefabUtility.SaveAsPrefabAssetAndConnect(player, PrefabPath, InteractionMode.AutomatedAction);
        // Re-wire scene references after prefab save
        fsm.SetReferences(fps, interactor, melee, bodyVisual, phoneCtrl, invUI);
        EditorUtility.SetDirty(fsm);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        return "Wired PlayerStateMachine (Locomotion, Phone, Inventory, Vehicle) and built GTA 5 PC-style JugaadOS Phone UI (HUD_Phone) with 3x3 app grid & toast notifications!";
    }

    private static GameObject CreateBox(
        string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 pos, Vector2 size, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        Image img = obj.AddComponent<Image>();
        img.color = color;
        RectTransform rt = img.rectTransform;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return obj;
    }

    private static Text CreateText(
        string name, Transform parent, Font font, int size, FontStyle style,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 pos, Vector2 sizeDelta, string content, Color color, TextAnchor align)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        Text txt = obj.AddComponent<Text>();
        txt.font = font;
        txt.fontSize = size;
        txt.fontStyle = style;
        txt.text = content;
        txt.color = color;
        txt.alignment = align;
        txt.raycastTarget = false;

        RectTransform rt = txt.rectTransform;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = sizeDelta;
        return txt;
    }

    private static void Stretch(RectTransform rt, float left, float bottom, float right, float top)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(right, top);
    }
}

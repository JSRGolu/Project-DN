using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DoNumberi.Inventory;
using DoNumberi.Player;

public static class AddInventoryToGreybox
{
    private const string ScenePath = "Assets/_Project/Scenes/Greybox_Playground.unity";
    private const string ItemsFolder = "Assets/_Project/Data/Items";
    private const string GearFolder = "Assets/_Project/Data/Gear";
    private const string MaterialsFolder = "Assets/_Project/Materials/Greybox";
    private const string PrefabPath = "Assets/_Project/Prefabs/Player_FPS.prefab";

    public static string BuildAll()
    {
        EnsureFolder("Assets/_Project/Data");
        EnsureFolder(ItemsFolder);
        EnsureFolder(GearFolder);
        EnsureFolder(MaterialsFolder);

        // 1. Create ItemSO assets (Blueprint + Art & UI Bible Panel 04)
        ItemSO elaichi = CreateOrUpdateItem("item_elaichi", "Elaichi", 10, 20, 10, false, new Color(0.45f, 0.72f, 0.36f));
        ItemSO pudina = CreateOrUpdateItem("item_pudina", "Pudina", 10, 20, 6, false, new Color(0.24f, 0.78f, 0.56f));
        ItemSO kesar = CreateOrUpdateItem("item_kesar", "Kesar Tin", 50, 10, 120, false, new Color(0.96f, 0.62f, 0.16f));
        ItemSO santra = CreateOrUpdateItem("item_santra_gold", "Santra Gold", 250, 10, 70, true, new Color(0.90f, 0.36f, 0.18f));
        ItemSO aphone = CreateOrUpdateItem("item_aphone16", "aPhone 16 Copy", 220, 5, 3500, true, new Color(0.32f, 0.54f, 0.92f));

        // 2. Create WearableGearSO assets
        WearableGearSO collegeBag = CreateOrUpdateGear("gear_college_bag", "College Bag", GearSlot.Bag, 6, 1750, 0.10f);
        WearableGearSO cargoJacket = CreateOrUpdateGear("gear_cargo_jacket", "Cargo Jacket", GearSlot.Jacket, 2, 500, 0.0f);

        // 3. Open Greybox Playground scene
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // Ensure EventSystem with InputSystemUIInputModule so UI buttons work cleanly in Unity 6!
        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        // 4. Attach PlayerInventory to Player_FPS
        GameObject player = GameObject.Find("Player_FPS");
        if (player == null)
        {
            return "ERROR: Player_FPS not found in Greybox_Playground.unity";
        }

        PlayerInventory inv = player.GetComponent<PlayerInventory>();
        if (inv == null)
        {
            inv = player.AddComponent<PlayerInventory>();
        }
        PlayerFPSController fps = player.GetComponent<PlayerFPSController>();

        // 5. Remove previous inventory test objects if re-running
        GameObject oldInvGroup = GameObject.Find("--- INVENTORY TEST ---");
        if (oldInvGroup != null) Object.DestroyImmediate(oldInvGroup);
        GameObject oldCanvas = GameObject.Find("HUD_Inventory");
        if (oldCanvas != null) Object.DestroyImmediate(oldCanvas);

        GameObject invGroup = new GameObject("--- INVENTORY TEST ---");

        // 6. Barsati PropertyStorageHub + 2 Storage Crates
        GameObject hubObj = new GameObject("Barsati_PropertyStorageHub");
        hubObj.transform.SetParent(invGroup.transform, false);
        PropertyStorageHub hub = hubObj.AddComponent<PropertyStorageHub>();

        Material matCrateBlue = GetOrCreateMaterial("Mat_StashCrateBlue", new Color(0.16f, 0.42f, 0.78f), 0.25f);
        Material matCrateTeal = GetOrCreateMaterial("Mat_StashCrateTeal", new Color(0.14f, 0.52f, 0.50f), 0.25f);
        Material matBag = GetOrCreateMaterial("Mat_CollegeBag", new Color(0.20f, 0.36f, 0.72f), 0.30f);
        Material matJacket = GetOrCreateMaterial("Mat_CargoJacket", new Color(0.32f, 0.44f, 0.26f), 0.25f);

        StorageBoxInteractable crate1 = CreateStorageCrate(
            "Barsati_StashCrate_01",
            invGroup.transform,
            new Vector3(-7.4f, 0.45f, 4.6f),
            matCrateBlue,
            "Barsati Stash Crate #01",
            hub,
            new List<InitialStockEntry>
            {
                new InitialStockEntry { item = elaichi, quantity = 10, qualityStars = 3, packaging = PackagingType.ZipPouch },
                new InitialStockEntry { item = pudina, quantity = 10, qualityStars = 3, packaging = PackagingType.ZipPouch },
                new InitialStockEntry { item = kesar, quantity = 4, qualityStars = 4, packaging = PackagingType.SteelTiffin },
                new InitialStockEntry { item = santra, quantity = 3, qualityStars = 4, packaging = PackagingType.SteelTiffin }
            }
        );

        StorageBoxInteractable crate2 = CreateStorageCrate(
            "Barsati_StashCrate_02",
            invGroup.transform,
            new Vector3(-7.4f, 0.45f, 2.5f),
            matCrateTeal,
            "Barsati Stash Crate #02 (Empty)",
            hub,
            new List<InitialStockEntry>()
        );

        hub.SetBoxes("Jamna-Paar Barsati", new List<StorageBoxInteractable> { crate1, crate2 });

        // 7. World Pickups on a side table near spawn (left side of alley, opposite weapon table)
        Material matTable = GetOrCreateMaterial("Mat_Roof", new Color(0.42f, 0.37f, 0.34f), 0.15f);
        GameObject gearTable = GameObject.CreatePrimitive(PrimitiveType.Cube);
        gearTable.name = "Gear_And_Item_Table";
        gearTable.transform.SetParent(invGroup.transform, false);
        gearTable.transform.position = new Vector3(-1.35f, 0.45f, 2.6f);
        gearTable.transform.localScale = new Vector3(1.1f, 0.9f, 2.4f);
        gearTable.GetComponent<Renderer>().sharedMaterial = matTable;
        gearTable.isStatic = true;

        // Wearable gear pickups (test expanding from 4/250g -> 10/2000g -> 12/2500g!)
        CreateGearPickup("Pickup_CollegeBag", invGroup.transform, new Vector3(-1.35f, 1.12f, 1.85f), new Vector3(0.38f, 0.44f, 0.22f), matBag, collegeBag);
        CreateGearPickup("Pickup_CargoJacket", invGroup.transform, new Vector3(-1.35f, 1.04f, 2.38f), new Vector3(0.42f, 0.22f, 0.36f), matJacket, cargoJacket);

        // Item pickups (test hitting 250g base cap immediately with Santra Gold / aPhone!)
        CreateItemPickup("Pickup_Elaichi_x5", invGroup.transform, new Vector3(-1.25f, 1.00f, 2.90f), new Vector3(0.18f, 0.18f, 0.18f), elaichi, 5, 3);
        CreateItemPickup("Pickup_Pudina_x5", invGroup.transform, new Vector3(-1.50f, 1.00f, 2.90f), new Vector3(0.18f, 0.18f, 0.18f), pudina, 5, 3);
        CreateItemPickup("Pickup_SantraGold_x1", invGroup.transform, new Vector3(-1.25f, 1.04f, 3.28f), new Vector3(0.18f, 0.28f, 0.18f), santra, 1, 4, PackagingType.SteelTiffin);
        CreateItemPickup("Pickup_aPhone16_x1", invGroup.transform, new Vector3(-1.50f, 0.98f, 3.28f), new Vector3(0.16f, 0.08f, 0.26f), aphone, 1, 4, PackagingType.ZipPouch);

        // 8. Build Palworld-Style Inventory Split UI Canvas
        BuildInventoryCanvas(fps);

        // 9. Update Controls hint on HUD_Minimal
        MinimalCrosshairHUD hud = Object.FindAnyObjectByType<MinimalCrosshairHUD>();
        if (hud != null)
        {
            Text controlsTxt = GameObject.Find("Controls_Text")?.GetComponent<Text>();
            if (controlsTxt != null)
            {
                controlsTxt.text = "WASD Move  |  Shift Sprint  |  C/Ctrl Crouch  |  Space Jump  |  E Grab/Open  |  G Drop  |  LMB Hit  |  I/Tab Inventory  |  Esc Cursor";
            }
        }

        // Save Player Prefab with PlayerInventory attached
        PrefabUtility.SaveAsPrefabAssetAndConnect(player, PrefabPath, InteractionMode.AutomatedAction);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        return "Wired Palworld-style Inventory system, 5 ItemSO assets, 2 WearableGearSO assets, Barsati PropertyStorageHub + 2 crates, gear/item pickups, and split Inventory UI into Greybox_Playground.unity!";
    }

    private static void BuildInventoryCanvas(PlayerFPSController fps)
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        GameObject canvasObj = new GameObject("HUD_Inventory");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();

        // Fullscreen dimmed backdrop
        GameObject root = new GameObject("Inventory_Root");
        root.transform.SetParent(canvasObj.transform, false);
        Image rootImg = root.AddComponent<Image>();
        rootImg.color = new Color(0.04f, 0.06f, 0.11f, 0.80f);
        StretchFull(root.GetComponent<RectTransform>());

        // Main center container
        GameObject container = new GameObject("Split_Container");
        container.transform.SetParent(root.transform, false);
        RectTransform cRt = container.AddComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0.5f, 0.5f);
        cRt.anchorMax = new Vector2(0.5f, 0.5f);
        cRt.sizeDelta = new Vector2(1580f, 820f);

        // === LEFT PANEL: STORAGE BOX ===
        GameObject storagePanel = CreatePanel("Storage_Panel", container.transform,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(0f, 0f), new Vector2(760f, 820f), new Color(0.06f, 0.09f, 0.16f, 0.96f));

        Text stTitle = CreateText("Storage_Title", storagePanel.transform, font, 24, FontStyle.Bold,
            new Vector2(28f, -24f), new Vector2(460f, 34f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            "BARSATI STASH CRATE #01", new Color(0.97f, 0.98f, 1f));

        Text autoPullBadge = CreateText("AutoPull_Badge", storagePanel.transform, font, 14, FontStyle.Bold,
            new Vector2(-28f, -28f), new Vector2(280f, 28f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            "✓ PROPERTY AUTO-PULL ON", new Color(0.20f, 0.86f, 0.58f));
        autoPullBadge.alignment = TextAnchor.MiddleRight;

        Text stStats = CreateText("Storage_Stats", storagePanel.transform, font, 16, FontStyle.Normal,
            new Vector2(28f, -68f), new Vector2(704f, 28f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            "SLOTS: 0 / 24     |     WEIGHT: 0.00 / 50.0 kg", new Color(0.76f, 0.82f, 0.90f));

        RectTransform stGrid = CreateGrid("Storage_Grid", storagePanel.transform,
            new Vector2(28f, -112f), new Vector2(704f, 590f), 4, new Vector2(166f, 88f), new Vector2(10f, 10f));

        Button pullBtn = CreateButton("Btn_TestPull", storagePanel.transform, font,
            "TEST AUTO-PULL: 1× Elaichi (PropertyStorageHub)",
            new Vector2(28f, 24f), new Vector2(704f, 48f), new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Color(0.08f, 0.45f, 0.34f, 1f));

        // === RIGHT PANEL: PLAYER BACKPACK & GEAR ===
        GameObject bagPanel = CreatePanel("Backpack_Panel", container.transform,
            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(0f, 0f), new Vector2(790f, 820f), new Color(0.06f, 0.09f, 0.16f, 0.96f));

        CreateText("Backpack_Title", bagPanel.transform, font, 24, FontStyle.Bold,
            new Vector2(28f, -24f), new Vector2(520f, 34f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            "AARAV LOADOUT & COMPOSABLE BACKPACK", new Color(0.96f, 0.62f, 0.14f));

        Button closeBtn = CreateButton("Btn_Close", bagPanel.transform, font, "CLOSE [I / ESC]",
            new Vector2(-28f, -22f), new Vector2(168f, 38f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Color(0.24f, 0.28f, 0.36f, 1f));

        Text bpStats = CreateText("Backpack_Stats", bagPanel.transform, font, 16, FontStyle.Bold,
            new Vector2(28f, -68f), new Vector2(734f, 28f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            "SLOTS: 0 / 4     |     WEIGHT: 0 g / 250 g     |     SPEED: 100%", new Color(0.92f, 0.95f, 0.99f));

        Text gearSum = CreateText("Gear_Summary", bagPanel.transform, font, 14, FontStyle.Normal,
            new Vector2(28f, -98f), new Vector2(734f, 26f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            "BASE: 4 slots / 250g   •   BAG: Empty   •   JACKET: Empty", new Color(0.68f, 0.78f, 0.90f));

        Button bagBtn = CreateButton("Btn_UnequipBag", bagPanel.transform, font, "No Bag Equipped",
            new Vector2(28f, -132f), new Vector2(358f, 40f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Color(0.16f, 0.26f, 0.42f, 1f));
        Text bagLbl = bagBtn.GetComponentInChildren<Text>();

        Button jacketBtn = CreateButton("Btn_UnequipJacket", bagPanel.transform, font, "No Jacket Equipped",
            new Vector2(404f, -132f), new Vector2(358f, 40f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Color(0.18f, 0.30f, 0.22f, 1f));
        Text jacketLbl = jacketBtn.GetComponentInChildren<Text>();

        RectTransform bpGrid = CreateGrid("Backpack_Grid", bagPanel.transform,
            new Vector2(28f, -186f), new Vector2(734f, 490f), 4, new Vector2(174f, 108f), new Vector2(10f, 10f));

        Text xrayWarn = CreateText("XRay_Warning", bagPanel.transform, font, 14, FontStyle.Bold,
            new Vector2(28f, 68f), new Vector2(734f, 28f), new Vector2(0f, 0f), new Vector2(0f, 0f),
            "", new Color(0.98f, 0.42f, 0.46f));

        Text feedback = CreateText("Feedback_Text", bagPanel.transform, font, 15, FontStyle.Bold,
            new Vector2(28f, 26f), new Vector2(734f, 34f), new Vector2(0f, 0f), new Vector2(0f, 0f),
            "", new Color(1.0f, 0.86f, 0.34f));

        InventoryUI ui = canvasObj.AddComponent<InventoryUI>();
        ui.SetReferences(fps, root, storagePanel, stTitle, stStats, autoPullBadge, stGrid, pullBtn,
            bpStats, gearSum, bagBtn, bagLbl, jacketBtn, jacketLbl, xrayWarn, feedback, bpGrid, closeBtn);

        root.SetActive(false);
    }

    private static StorageBoxInteractable CreateStorageCrate(
        string objName, Transform parent, Vector3 pos, Material mat, string displayName,
        PropertyStorageHub hub, List<InitialStockEntry> stock)
    {
        GameObject crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        crate.name = objName;
        crate.transform.SetParent(parent, false);
        crate.transform.position = pos;
        crate.transform.localScale = new Vector3(1.1f, 0.85f, 0.8f);
        crate.GetComponent<Renderer>().sharedMaterial = mat;
        crate.isStatic = true;

        StorageBoxInteractable sbi = crate.AddComponent<StorageBoxInteractable>();
        sbi.Configure(displayName, 24, 50000, hub, stock);
        return sbi;
    }

    private static void CreateGearPickup(
        string objName, Transform parent, Vector3 pos, Vector3 scale, Material mat, WearableGearSO gear)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = objName;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;

        WearableGearPickup p = go.AddComponent<WearableGearPickup>();
        p.Configure(gear);
    }

    private static void CreateItemPickup(
        string objName, Transform parent, Vector3 pos, Vector3 scale, ItemSO item, int qty, int quality,
        PackagingType packaging = PackagingType.Pudiya)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = objName;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial($"Mat_Item_{item.itemId}", item.tintColor, 0.30f);

        WorldPickupItem p = go.AddComponent<WorldPickupItem>();
        p.Configure(item, qty, quality, packaging);
    }

    private static ItemSO CreateOrUpdateItem(string id, string displayName, int grams, int maxStack, int price, bool contraband, Color color)
    {
        string path = $"{ItemsFolder}/{id}.asset";
        ItemSO so = AssetDatabase.LoadAssetAtPath<ItemSO>(path);
        if (so == null)
        {
            so = ScriptableObject.CreateInstance<ItemSO>();
            AssetDatabase.CreateAsset(so, path);
        }
        so.itemId = id;
        so.displayName = displayName;
        so.unitWeightGrams = grams;
        so.maxStackSize = maxStack;
        so.basePriceINR = price;
        so.isContraband = contraband;
        so.tintColor = color;
        EditorUtility.SetDirty(so);
        return so;
    }

    private static WearableGearSO CreateOrUpdateGear(string id, string displayName, GearSlot slot, int bonusSlots, int bonusGrams, float frisk)
    {
        string path = $"{GearFolder}/{id}.asset";
        WearableGearSO so = AssetDatabase.LoadAssetAtPath<WearableGearSO>(path);
        if (so == null)
        {
            so = ScriptableObject.CreateInstance<WearableGearSO>();
            AssetDatabase.CreateAsset(so, path);
        }
        so.gearId = id;
        so.displayName = displayName;
        so.slot = slot;
        so.bonusSlots = bonusSlots;
        so.bonusWeightGrams = bonusGrams;
        so.friskSuspicionBonus = frisk;
        EditorUtility.SetDirty(so);
        return so;
    }

    private static GameObject CreatePanel(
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

    private static RectTransform CreateGrid(
        string name, Transform parent, Vector2 pos, Vector2 size, int columns, Vector2 cellSize, Vector2 spacing)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        GridLayoutGroup grid = obj.AddComponent<GridLayoutGroup>();
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = columns;
        grid.cellSize = cellSize;
        grid.spacing = spacing;
        return rt;
    }

    private static Text CreateText(
        string name, Transform parent, Font font, int size, FontStyle style,
        Vector2 pos, Vector2 sizeDelta, Vector2 anchor, Vector2 pivot, string content, Color color)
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
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = sizeDelta;
        return txt;
    }

    private static Button CreateButton(
        string name, Transform parent, Font font, string label,
        Vector2 pos, Vector2 sizeDelta, Vector2 anchor, Vector2 pivot, Color bgColor)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        Image img = obj.AddComponent<Image>();
        img.color = bgColor;
        Button btn = obj.AddComponent<Button>();

        RectTransform rt = img.rectTransform;
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = sizeDelta;

        Text txt = CreateText("Text", obj.transform, font, 14, FontStyle.Bold,
            Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            label, Color.white);
        txt.alignment = TextAnchor.MiddleCenter;
        StretchFull(txt.rectTransform);
        return btn;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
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

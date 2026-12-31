using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DoNumberi.Core;
using DoNumberi.Economy;
using DoNumberi.Progression;
using DoNumberi.UI;

public static class AddModule1ToGreybox
{
    private const string ScenePath = "Assets/_Project/Scenes/Greybox_Playground.unity";
    private const string ProgressionFolder = "Assets/_Project/Data/Progression";
    private const string ContactsFolder = "Assets/_Project/Data/Contacts";

    public static string BuildAll()
    {
        EnsureFolder("Assets/_Project/Data");
        EnsureFolder(ProgressionFolder);
        EnsureFolder(ContactsFolder);

        // 1. RankTableSO asset (exact Fibonacci x100 curve)
        string rankTablePath = $"{ProgressionFolder}/RankTable_Fibonacci.asset";
        RankTableSO rankTable = AssetDatabase.LoadAssetAtPath<RankTableSO>(rankTablePath);
        if (rankTable == null)
        {
            rankTable = ScriptableObject.CreateInstance<RankTableSO>();
            AssetDatabase.CreateAsset(rankTable, rankTablePath);
        }
        EditorUtility.SetDirty(rankTable);

        // 2. ContactNodeSO assets (Sampark Jaal starter hub + 3 branches!)
        ContactNodeSO bunty = CreateOrUpdateContact(
            "bunty_bhaiya", "Bunty Bhaiya", "Starter Hub", "Jamna-Paar Runner Gigs & Drops",
            0, 0, 0, 0, true, new string[0], new Vector2(0f, 0f));
        ContactNodeSO pappu = CreateOrUpdateContact(
            "pappu_bhattiwala", "Pappu Bhattiwala", "Liquor & Border", "Desi Daru & Gutka Stations",
            500, 1000, 0, 200, false, new[] { "bunty_bhaiya" }, new Vector2(-360f, -180f));
        ContactNodeSO sonu = CreateOrUpdateContact(
            "sonu_gaffar", "Sonu Gaffar", "Counterfeits", "First-Copy Electronics & Luxury",
            600, 1200, 0, 200, false, new[] { "bunty_bhaiya" }, new Vector2(0f, -220f));
        ContactNodeSO rocky = CreateOrUpdateContact(
            "rocky_pg_dealer", "Rocky PG Dealer", "Party Mixes", "Colony Street Buyer Network",
            800, 1500, 0, 250, false, new[] { "bunty_bhaiya" }, new Vector2(360f, -180f));

        // 3. Open scene and rebuild _Managers cleanly
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        GameObject oldManagers = GameObject.Find("_Managers");
        if (oldManagers != null) Object.DestroyImmediate(oldManagers);

        GameObject managers = new GameObject("_Managers");
        managers.AddComponent<WorldSimulationTick>();
        managers.AddComponent<EconomyManager>();

        RankManager rankMgr = managers.AddComponent<RankManager>();
        rankMgr.SetRankTable(rankTable);
        SerializedObject rankSO = new SerializedObject(rankMgr);
        rankSO.FindProperty("rankTable").objectReferenceValue = rankTable;
        rankSO.ApplyModifiedPropertiesWithoutUndo();

        ContactGraphManager contactMgr = managers.AddComponent<ContactGraphManager>();
        List<ContactNodeSO> contactList = new List<ContactNodeSO> { bunty, pappu, sonu, rocky };
        contactMgr.SetNodes(contactList);
        SerializedObject cgSO = new SerializedObject(contactMgr);
        SerializedProperty listProp = cgSO.FindProperty("allNodes");
        listProp.arraySize = contactList.Count;
        for (int i = 0; i < contactList.Count; i++)
        {
            listProp.GetArrayElementAtIndex(i).objectReferenceValue = contactList[i];
        }
        cgSO.ApplyModifiedPropertiesWithoutUndo();

        // 4. Build minimal top-right Economy + Rank HUD
        BuildEconomyHUD();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        return "Wired _Managers (WorldSimulationTick, EconomyManager, RankManager, ContactGraphManager), Fibonacci RankTable, 4 ContactNodeSO assets, and top-right EconomyRankHUD!";
    }

    private static void BuildEconomyHUD()
    {
        GameObject oldHud = GameObject.Find("HUD_EconomyRank");
        if (oldHud != null) Object.DestroyImmediate(oldHud);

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
        bg.color = new Color(0.05f, 0.08f, 0.14f, 0.82f);
        RectTransform rt = bg.rectTransform;
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-28f, -24f);
        rt.sizeDelta = new Vector2(360f, 92f);

        Text kaala = CreateText("Kaala_Text", panel.transform, font, 18, FontStyle.Bold,
            new Vector2(-16f, -10f), new Vector2(328f, 24f), "₹ 2,500  KAALA", new Color(0.96f, 0.62f, 0.14f));
        Text safed = CreateText("Safed_Text", panel.transform, font, 16, FontStyle.Bold,
            new Vector2(-16f, -36f), new Vector2(328f, 22f), "₹ 47  SAFED", new Color(0.22f, 0.74f, 0.97f));
        Text rank = CreateText("Rank_Text", panel.transform, font, 14, FontStyle.Bold,
            new Vector2(-16f, -62f), new Vector2(328f, 20f), "R0 · Chirkut I  (0 / 1,000 XP)", new Color(0.90f, 0.94f, 0.98f));

        EconomyRankHUD hud = canvasObj.AddComponent<EconomyRankHUD>();
        hud.SetReferences(kaala, safed, rank);
    }

    private static Text CreateText(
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

    private static ContactNodeSO CreateOrUpdateContact(
        string id, string displayName, string branch, string summary,
        int reqXP, long buyIn, int reqIzzat, int rewardXP, bool startsUnlocked,
        string[] parents, Vector2 uiPos)
    {
        string path = $"{ContactsFolder}/{id}.asset";
        ContactNodeSO so = AssetDatabase.LoadAssetAtPath<ContactNodeSO>(path);
        if (so == null)
        {
            so = ScriptableObject.CreateInstance<ContactNodeSO>();
            AssetDatabase.CreateAsset(so, path);
        }

        so.contactId = id;
        so.displayName = displayName;
        so.branchLabel = branch;
        so.unlocksSummary = summary;
        so.requiredXP = reqXP;
        so.cashBuyInKaala = buyIn;
        so.requiredIzzatPercent = reqIzzat;
        so.unlockRewardXP = rewardXP;
        so.startsUnlocked = startsUnlocked;
        so.parentContactIds = parents;
        so.graphUIPosition = uiPos;
        EditorUtility.SetDirty(so);
        return so;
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

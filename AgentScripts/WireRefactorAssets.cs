using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using DoNumberi.Core;
using DoNumberi.Inventory;

public static class WireRefactorAssets
{
    private const string ScenePath = "Assets/_Project/Scenes/Greybox_Playground.unity";
    private const string DbPath = "Assets/_Project/Data/ItemDatabase.asset";

    public static string BuildAll()
    {
        // 1. Create/populate ItemDatabaseSO
        ItemDatabaseSO db = AssetDatabase.LoadAssetAtPath<ItemDatabaseSO>(DbPath);
        if (db == null)
        {
            db = ScriptableObject.CreateInstance<ItemDatabaseSO>();
            AssetDatabase.CreateAsset(db, DbPath);
        }

        db.items = LoadAllAssetsOfType<ItemSO>("Assets/_Project/Data/Items");
        db.gear = LoadAllAssetsOfType<WearableGearSO>("Assets/_Project/Data/Gear");
        db.InvalidateCache();
        EditorUtility.SetDirty(db);

        // 2. Wire SaveManager onto _Managers
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject managers = GameObject.Find("_Managers");
        if (managers == null) managers = new GameObject("_Managers");

        SaveManager saveMgr = managers.GetComponent<SaveManager>();
        if (saveMgr == null) saveMgr = managers.AddComponent<SaveManager>();

        GameObject player = GameObject.Find("Player_FPS");
        saveMgr.SetReferences(player != null ? player.transform : null, db);
        SerializedObject so = new SerializedObject(saveMgr);
        so.FindProperty("playerTransform").objectReferenceValue = player != null ? player.transform : null;
        so.FindProperty("itemDatabase").objectReferenceValue = db;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        return $"Created ItemDatabase.asset ({db.items.Count} items, {db.gear.Count} gear) and wired SaveManager onto _Managers!";
    }

    private static List<T> LoadAllAssetsOfType<T>(string folder) where T : ScriptableObject
    {
        List<T> results = new();
        string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { folder });
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) results.Add(asset);
        }
        return results;
    }
}

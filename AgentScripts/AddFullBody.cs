using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Unity.Cinemachine;
using DoNumberi.Player;

public static class AddFullBody
{
    private const string ScenePath = "Assets/_Project/Scenes/Greybox_Playground.unity";
    private const string MaterialsFolder = "Assets/_Project/Materials/Greybox";
    private const string PrefabPath = "Assets/_Project/Prefabs/Player_FPS.prefab";

    public static string BuildAll()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        GameObject player = GameObject.Find("Player_FPS");
        if (player == null) return "ERROR: Player_FPS not found.";

        if (PrefabUtility.IsAnyPrefabInstanceRoot(player))
        {
            PrefabUtility.UnpackPrefabInstance(player, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        }

        PlayerFPSController fps = player.GetComponent<PlayerFPSController>();
        Transform cameraRoot = player.transform.Find("CameraRoot");
        GameObject fpHandsRig = cameraRoot != null ? cameraRoot.Find("FP_HandsRig")?.gameObject : null;
        CinemachineCamera fpCam = cameraRoot != null ? cameraRoot.Find("FP_CinemachineCamera")?.GetComponent<CinemachineCamera>() : null;

        // Clean old body / TP camera if re-running
        Transform oldBody = player.transform.Find("PlayerBody_Visual");
        if (oldBody != null) Object.DestroyImmediate(oldBody.gameObject);
        Transform oldTpCam = cameraRoot != null ? cameraRoot.Find("TP_CinemachineCamera") : null;
        if (oldTpCam != null) Object.DestroyImmediate(oldTpCam.gameObject);

        Material matSkin = GetOrCreateMaterial("Mat_FP_Skin", new Color(0.76f, 0.56f, 0.42f), 0.22f);
        Material matShirt = GetOrCreateMaterial("Mat_Body_Shirt", new Color(0.24f, 0.27f, 0.34f), 0.18f);
        Material matJeans = GetOrCreateMaterial("Mat_Body_Jeans", new Color(0.16f, 0.22f, 0.32f), 0.15f);
        Material matShoes = GetOrCreateMaterial("Mat_Body_Shoes", new Color(0.86f, 0.86f, 0.84f), 0.25f);
        Material matHair = GetOrCreateMaterial("Mat_Body_Hair", new Color(0.10f, 0.09f, 0.08f), 0.28f);
        Material matBag = GetOrCreateMaterial("Mat_CollegeBag", new Color(0.20f, 0.36f, 0.72f), 0.30f);

        List<Renderer> headAndArms = new();
        List<Renderer> torsoAndSleeves = new();

        GameObject bodyRoot = new GameObject("PlayerBody_Visual");
        bodyRoot.transform.SetParent(player.transform, false);
        bodyRoot.transform.localPosition = Vector3.zero;
        bodyRoot.transform.localRotation = Quaternion.identity;

        // Torso Pivot (hip height ~0.88m)
        GameObject torsoPivot = new GameObject("Torso_Pivot");
        torsoPivot.transform.SetParent(bodyRoot.transform, false);
        torsoPivot.transform.localPosition = new Vector3(0f, 0.88f, 0f);

        // Chest / Hoodie
        Renderer chest = CreatePart("Chest", PrimitiveType.Cube, torsoPivot.transform,
            new Vector3(0f, 0.30f, 0f), Quaternion.identity, new Vector3(0.46f, 0.56f, 0.26f), matShirt);
        torsoAndSleeves.Add(chest);

        // Neck + Head + Hair + Sunglasses
        Renderer neck = CreatePart("Neck", PrimitiveType.Cylinder, torsoPivot.transform,
            new Vector3(0f, 0.62f, 0f), Quaternion.identity, new Vector3(0.14f, 0.06f, 0.14f), matSkin);
        Renderer head = CreatePart("Head", PrimitiveType.Sphere, torsoPivot.transform,
            new Vector3(0f, 0.78f, 0.01f), Quaternion.identity, new Vector3(0.26f, 0.30f, 0.26f), matSkin);
        Renderer hair = CreatePart("Hair", PrimitiveType.Cube, torsoPivot.transform,
            new Vector3(0f, 0.90f, -0.01f), Quaternion.Euler(-8f, 0f, 0f), new Vector3(0.27f, 0.11f, 0.27f), matHair);
        Renderer glasses = CreatePart("Glasses", PrimitiveType.Cube, torsoPivot.transform,
            new Vector3(0f, 0.79f, 0.125f), Quaternion.identity, new Vector3(0.21f, 0.055f, 0.04f), matHair);
        headAndArms.Add(neck);
        headAndArms.Add(head);
        headAndArms.Add(hair);
        headAndArms.Add(glasses);

        // Visual Backpack (toggled automatically when College Bag is equipped!)
        GameObject backpackObj = CreatePart("Visual_Backpack", PrimitiveType.Cube, torsoPivot.transform,
            new Vector3(0f, 0.31f, -0.21f), Quaternion.identity, new Vector3(0.34f, 0.42f, 0.18f), matBag).gameObject;
        backpackObj.SetActive(false);

        // TP Left & Right Arms (hidden from FP lens via ShadowsOnly, visible in TP / Vehicle!)
        GameObject leftArmPivot = BuildTpArm("TP_LeftArm_Pivot", torsoPivot.transform, -0.31f, matShirt, matSkin, headAndArms, torsoAndSleeves);
        GameObject rightArmPivot = BuildTpArm("TP_RightArm_Pivot", torsoPivot.transform, 0.31f, matShirt, matSkin, headAndArms, torsoAndSleeves);

        // Left & Right Legs (visible when looking down in FP AND in TP!)
        GameObject leftLegPivot = BuildLeg("LeftLeg_Pivot", bodyRoot.transform, -0.125f, matJeans, matShoes);
        GameObject rightLegPivot = BuildLeg("RightLeg_Pivot", bodyRoot.transform, 0.125f, matJeans, matShoes);

        // Third-Person Cinemachine Camera (for [V] preview & future vehicle camera!)
        CinemachineCamera tpCam = null;
        if (cameraRoot != null)
        {
            GameObject tpCamObj = new GameObject("TP_CinemachineCamera");
            tpCamObj.transform.SetParent(cameraRoot, false);
            tpCamObj.transform.localPosition = new Vector3(0.42f, 0.42f, -3.2f);
            tpCamObj.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            tpCam = tpCamObj.AddComponent<CinemachineCamera>();
            tpCam.Priority = 0;
            LensSettings lens = tpCam.Lens;
            lens.FieldOfView = 68f;
            lens.NearClipPlane = 0.05f;
            tpCam.Lens = lens;
        }

        PlayerBodyVisual bodyVisual = player.GetComponent<PlayerBodyVisual>();
        if (bodyVisual == null) bodyVisual = player.AddComponent<PlayerBodyVisual>();

        bodyVisual.SetReferences(
            fps,
            fpHandsRig,
            fpCam,
            tpCam,
            bodyRoot.transform,
            torsoPivot.transform,
            leftLegPivot.transform,
            rightLegPivot.transform,
            leftArmPivot.transform,
            rightArmPivot.transform,
            backpackObj,
            headAndArms.ToArray(),
            torsoAndSleeves.ToArray()
        );

        SerializedObject so = new SerializedObject(bodyVisual);
        so.FindProperty("fpsController").objectReferenceValue = fps;
        so.FindProperty("fpHandsRig").objectReferenceValue = fpHandsRig;
        so.FindProperty("fpCamera").objectReferenceValue = fpCam;
        so.FindProperty("tpCamera").objectReferenceValue = tpCam;
        so.FindProperty("bodyRoot").objectReferenceValue = bodyRoot.transform;
        so.FindProperty("torsoPivot").objectReferenceValue = torsoPivot.transform;
        so.FindProperty("leftLegPivot").objectReferenceValue = leftLegPivot.transform;
        so.FindProperty("rightLegPivot").objectReferenceValue = rightLegPivot.transform;
        so.FindProperty("leftArmPivot").objectReferenceValue = leftArmPivot.transform;
        so.FindProperty("rightArmPivot").objectReferenceValue = rightArmPivot.transform;
        so.FindProperty("visualBackpack").objectReferenceValue = backpackObj;
        AssignRendererArray(so.FindProperty("headAndTpArmRenderers"), headAndArms);
        AssignRendererArray(so.FindProperty("torsoAndSleeveRenderers"), torsoAndSleeves);
        so.ApplyModifiedPropertiesWithoutUndo();

        // Update controls text to mention [V] Camera preview
        Text controlsTxt = GameObject.Find("Controls_Text")?.GetComponent<Text>();
        if (controlsTxt != null)
        {
            controlsTxt.text = "WASD Move | Shift Sprint | C/Ctrl Crouch | Space Jump | E Grab | G Drop | LMB Hit | I/Tab Inventory | V FP/TP View | MMB Cursor";
        }

        PrefabUtility.SaveAsPrefabAssetAndConnect(player, PrefabPath, InteractionMode.AutomatedAction);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        return "Built full stylized Aarav character body (torso, head, hair, glasses, arms, legs, sneakers, visual backpack) + TP CinemachineCamera ([V] preview / future vehicle cam).";
    }

    private static GameObject BuildTpArm(
        string name, Transform parent, float xOffset, Material sleeveMat, Material skinMat,
        List<Renderer> headAndArms, List<Renderer> torsoAndSleeves)
    {
        GameObject pivot = new GameObject(name);
        pivot.transform.SetParent(parent, false);
        pivot.transform.localPosition = new Vector3(xOffset, 0.50f, 0f);

        Renderer upper = CreatePart("Sleeve_Arm", PrimitiveType.Capsule, pivot.transform,
            new Vector3(0f, -0.22f, 0f), Quaternion.identity, new Vector3(0.14f, 0.25f, 0.14f), sleeveMat);
        Renderer hand = CreatePart("Hand", PrimitiveType.Sphere, pivot.transform,
            new Vector3(0f, -0.50f, 0.01f), Quaternion.identity, new Vector3(0.12f, 0.12f, 0.12f), skinMat);

        headAndArms.Add(upper);
        headAndArms.Add(hand);
        torsoAndSleeves.Add(upper);
        return pivot;
    }

    private static GameObject BuildLeg(string name, Transform parent, float xOffset, Material jeansMat, Material shoeMat)
    {
        GameObject pivot = new GameObject(name);
        pivot.transform.SetParent(parent, false);
        pivot.transform.localPosition = new Vector3(xOffset, 0.88f, 0f);

        CreatePart("Leg", PrimitiveType.Capsule, pivot.transform,
            new Vector3(0f, -0.40f, 0f), Quaternion.identity, new Vector3(0.18f, 0.42f, 0.18f), jeansMat);
        CreatePart("Shoe", PrimitiveType.Cube, pivot.transform,
            new Vector3(0f, -0.82f, 0.055f), Quaternion.identity, new Vector3(0.16f, 0.11f, 0.27f), shoeMat);

        return pivot;
    }

    private static Renderer CreatePart(
        string name, PrimitiveType type, Transform parent,
        Vector3 localPos, Quaternion localRot, Vector3 localScale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        go.transform.localScale = localScale;

        Renderer r = go.GetComponent<Renderer>();
        r.sharedMaterial = mat;

        Collider col = go.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);
        return r;
    }

    private static void AssignRendererArray(SerializedProperty prop, List<Renderer> list)
    {
        prop.arraySize = list.Count;
        for (int i = 0; i < list.Count; i++)
        {
            prop.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
        }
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

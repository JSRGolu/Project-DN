using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DoNumberi.Player;

public static class AddHandsRig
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
        LightMeleeController melee = player.GetComponent<LightMeleeController>();
        Transform cameraRoot = player.transform.Find("CameraRoot");
        if (cameraRoot == null) return "ERROR: CameraRoot not found.";

        // Clean up any previous FP_HandsRig so re-running is idempotent
        Transform oldRig = cameraRoot.Find("FP_HandsRig");
        if (oldRig != null) Object.DestroyImmediate(oldRig.gameObject);

        Material matSkin = GetOrCreateMaterial("Mat_FP_Skin", new Color(0.76f, 0.56f, 0.42f), 0.22f);
        Material matSleeve = GetOrCreateMaterial("Mat_FP_Sleeve", new Color(0.24f, 0.27f, 0.34f), 0.18f);
        Material matCuff = GetOrCreateMaterial("Mat_FP_Cuff", new Color(0.18f, 0.20f, 0.26f), 0.20f);

        // Create FP_HandsRig under CameraRoot
        GameObject handsRigObj = new GameObject("FP_HandsRig");
        handsRigObj.transform.SetParent(cameraRoot, false);
        handsRigObj.transform.localPosition = Vector3.zero;
        handsRigObj.transform.localRotation = Quaternion.identity;

        // Build Left Arm (slightly relaxed lower-left frame)
        GameObject leftPivot = new GameObject("LeftArm_Pivot");
        leftPivot.transform.SetParent(handsRigObj.transform, false);
        leftPivot.transform.localPosition = new Vector3(-0.32f, -0.27f, 0.48f);
        leftPivot.transform.localRotation = Quaternion.Euler(14f, 16f, 10f);
        Renderer leftSleeve = BuildStylizedArm(leftPivot.transform, -1f, matSkin, matSleeve, matCuff);

        // Reparent existing FP_HandSocket under RightArm_Pivot so weapon + hand swing TOGETHER!
        GameObject rightPivot = new GameObject("RightArm_Pivot");
        rightPivot.transform.SetParent(handsRigObj.transform, false);
        rightPivot.transform.localPosition = new Vector3(0.32f, -0.27f, 0.48f);
        rightPivot.transform.localRotation = Quaternion.Euler(14f, -16f, -10f);

        Transform handSocket = cameraRoot.Find("FP_HandSocket");
        if (handSocket != null)
        {
            handSocket.SetParent(rightPivot.transform, false);
            handSocket.localPosition = Vector3.zero;
            handSocket.localRotation = Quaternion.identity;
        }
        else
        {
            GameObject hs = new GameObject("FP_HandSocket");
            hs.transform.SetParent(rightPivot.transform, false);
            hs.transform.localPosition = Vector3.zero;
            hs.transform.localRotation = Quaternion.identity;
            handSocket = hs.transform;
        }

        // Clear any leftover arm parts inside FP_HandSocket before rebuilding cleanly
        for (int i = handSocket.childCount - 1; i >= 0; i--)
        {
            Object.DestroyImmediate(handSocket.GetChild(i).gameObject);
        }

        // Build Right Arm INSIDE FP_HandSocket so empty-hand shoves AND weapon swings move the arm!
        Renderer rightSleeve = BuildStylizedArm(handSocket, 1f, matSkin, matSleeve, matCuff);

        // Wire FirstPersonHandsRig
        FirstPersonHandsRig rigComp = handsRigObj.AddComponent<FirstPersonHandsRig>();
        rigComp.SetReferences(fps, leftPivot.transform, rightPivot.transform, new Renderer[] { leftSleeve, rightSleeve });
        SerializedObject rigSO = new SerializedObject(rigComp);
        rigSO.FindProperty("fpsController").objectReferenceValue = fps;
        rigSO.FindProperty("leftArmPivot").objectReferenceValue = leftPivot.transform;
        rigSO.FindProperty("rightArmPivot").objectReferenceValue = rightPivot.transform;
        SerializedProperty sleevesProp = rigSO.FindProperty("sleeveRenderers");
        sleevesProp.arraySize = 2;
        sleevesProp.GetArrayElementAtIndex(0).objectReferenceValue = leftSleeve;
        sleevesProp.GetArrayElementAtIndex(1).objectReferenceValue = rightSleeve;
        rigSO.ApplyModifiedPropertiesWithoutUndo();

        // Update LightMeleeController to animate FP_HandSocket (which now contains the visible right hand!)
        if (melee != null)
        {
            melee.SetReferences(cameraRoot, handSocket, fps);
            SerializedObject meleeSO = new SerializedObject(melee);
            meleeSO.FindProperty("handSocket").objectReferenceValue = handSocket;
            meleeSO.ApplyModifiedPropertiesWithoutUndo();
        }

        // Update controls text in scene to reflect MMB Cursor
        Text controlsTxt = GameObject.Find("Controls_Text")?.GetComponent<Text>();
        if (controlsTxt != null)
        {
            controlsTxt.text = "WASD Move  |  Shift Sprint  |  C/Ctrl Crouch  |  Space Jump  |  E Grab/Open  |  G Drop  |  LMB Hit  |  I/Tab Inventory  |  MMB Cursor";
        }

        PrefabUtility.SaveAsPrefabAssetAndConnect(player, PrefabPath, InteractionMode.AutomatedAction);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        return "Added visible stylized FP_HandsRig (left/right sleeves, cuffs, wrists, palms, thumbs, fingers) and switched cursor toggle to MMB.";
    }

    private static Renderer BuildStylizedArm(Transform parent, float side, Material skinMat, Material sleeveMat, Material cuffMat)
    {
        // Forearm sleeve (reaches back off the bottom edge of the camera)
        GameObject sleeve = CreatePart("Sleeve", PrimitiveType.Capsule, parent,
            new Vector3(0f, -0.02f, -0.22f), Quaternion.Euler(90f, 0f, 0f),
            new Vector3(0.095f, 0.22f, 0.095f), sleeveMat);

        // Sleeve cuff band
        CreatePart("Cuff", PrimitiveType.Cylinder, parent,
            new Vector3(0f, -0.01f, -0.055f), Quaternion.Euler(90f, 0f, 0f),
            new Vector3(0.10f, 0.02f, 0.10f), cuffMat);

        // Bare wrist
        CreatePart("Wrist", PrimitiveType.Cylinder, parent,
            new Vector3(0f, 0f, -0.01f), Quaternion.Euler(90f, 0f, 0f),
            new Vector3(0.072f, 0.04f, 0.072f), skinMat);

        // Palm
        CreatePart("Palm", PrimitiveType.Cube, parent,
            new Vector3(0f, 0.005f, 0.055f), Quaternion.identity,
            new Vector3(0.088f, 0.048f, 0.098f), skinMat);

        // Curled fingers block (gives clean stylized fist/grip silhouette)
        CreatePart("Fingers", PrimitiveType.Cube, parent,
            new Vector3(0f, 0.022f, 0.102f), Quaternion.Euler(28f, 0f, 0f),
            new Vector3(0.084f, 0.042f, 0.045f), skinMat);

        // Thumb angled inward
        CreatePart("Thumb", PrimitiveType.Capsule, parent,
            new Vector3(-side * 0.048f, 0.022f, 0.068f), Quaternion.Euler(48f, -side * 34f, 0f),
            new Vector3(0.032f, 0.042f, 0.032f), skinMat);

        return sleeve.GetComponent<Renderer>();
    }

    private static GameObject CreatePart(
        string name, PrimitiveType type, Transform parent,
        Vector3 localPos, Quaternion localRot, Vector3 localScale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        go.transform.localScale = localScale;
        go.GetComponent<Renderer>().sharedMaterial = mat;

        // Strip colliders so FP hands never block raycasts or physics!
        Collider col = go.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);

        // Disable shadow casting on FP arm meshes for clean crisp view
        Renderer r = go.GetComponent<Renderer>();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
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

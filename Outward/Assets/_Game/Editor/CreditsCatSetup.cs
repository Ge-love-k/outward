#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public static class CreditsCatSetup
{
    private const string CatFbxPath = "Assets/_Game/Models/macdonald/source/macdonald cat.fbx";
    private const string CatTexPath = "Assets/_Game/Models/macdonald/textures/psx_texture_processed(7).png";
    private const string CatMatPath = "Assets/_Game/Models/macdonald/CatMaterial.mat";
    private const string RenderDir = "Assets/_Game/Rendering";
    private const string CatRtPath = RenderDir + "/Cat_RT.renderTexture";
    private const string RigName = "CatEasterEggRig";
    private const string RawImageName = "CatEasterEggView";
    private const int CatLayer = 0;

    [MenuItem("Outbound/Setup Credits Cat")]
    public static void Setup()
    {
        CreditsScroller scroller = Object.FindAnyObjectByType<CreditsScroller>(FindObjectsInactive.Include);
        if (scroller == null)
        {
            Debug.LogError("[CreditsCatSetup] CreditsScroller не найден в открытой сцене!");
            return;
        }

        GameObject catPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CatFbxPath);
        if (catPrefab == null)
        {
            Debug.LogError($"[CreditsCatSetup] Не найдена модель кота: {CatFbxPath}");
            return;
        }

        if (!Directory.Exists(RenderDir))
            Directory.CreateDirectory(RenderDir);

        RenderTexture rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(CatRtPath);
        if (rt == null)
        {
            rt = new RenderTexture(320, 240, 24, RenderTextureFormat.ARGB32);
            rt.name = "Cat_RT";
            rt.filterMode = FilterMode.Point;
            rt.wrapMode = TextureWrapMode.Clamp;
            rt.Create();
            AssetDatabase.CreateAsset(rt, CatRtPath);
        }
        else
        {
            rt.filterMode = FilterMode.Point;
            EditorUtility.SetDirty(rt);
        }

        GameObject existingRig = GameObject.Find(RigName);
        if (existingRig != null)
            Undo.DestroyObjectImmediate(existingRig);

        GameObject rig = new GameObject(RigName);
        Undo.RegisterCreatedObjectUndo(rig, "Create Cat Easter Egg Rig");
        rig.transform.position = new Vector3(0f, -200f, 0f);
        rig.transform.rotation = Quaternion.identity;

        GameObject pivot = new GameObject("CatPivot");
        pivot.transform.SetParent(rig.transform, false);
        pivot.transform.localPosition = Vector3.zero;
        pivot.transform.localRotation = Quaternion.identity;

        GameObject catInstance = (GameObject)PrefabUtility.InstantiatePrefab(catPrefab, pivot.transform);
        catInstance.name = "MacdonaldCat";
        catInstance.transform.localPosition = Vector3.zero;
        catInstance.transform.localRotation = Quaternion.identity;
        catInstance.transform.localScale = Vector3.one;

        ApplyCatTextureIfMissing(catInstance);

        Renderer[] renderers = catInstance.GetComponentsInChildren<Renderer>(true);
        Bounds bounds = new Bounds(catInstance.transform.position, Vector3.one * 0.5f);
        bool hasBounds = false;
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            if (!hasBounds)
            {
                bounds = renderers[i].bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(renderers[i].bounds);
            }
        }

        float maxDim = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
        if (maxDim < 0.001f) maxDim = 1f;
        float normalizeScale = 1.5f / maxDim;
        catInstance.transform.localScale = Vector3.one * normalizeScale;

        Physics.SyncTransforms();
        hasBounds = false;
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            if (!hasBounds)
            {
                bounds = renderers[i].bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(renderers[i].bounds);
            }
        }

        Vector3 centerOffset = pivot.transform.position - bounds.center;
        catInstance.transform.position += centerOffset;

        GameObject camGo = new GameObject("CatCamera");
        camGo.transform.SetParent(rig.transform, false);
        camGo.transform.localPosition = new Vector3(0f, 0.35f, -3.2f);
        camGo.transform.LookAt(pivot.transform.position);
        camGo.layer = CatLayer;

        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.targetTexture = rt;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 20f;
        cam.fieldOfView = 40f;
        cam.depth = -20f;

        UniversalAdditionalCameraData camData = camGo.GetComponent<UniversalAdditionalCameraData>();
        if (camData == null) camData = camGo.AddComponent<UniversalAdditionalCameraData>();
        camData.renderPostProcessing = false;

        GameObject keyLightGo = new GameObject("CatKeyLight");
        keyLightGo.transform.SetParent(rig.transform, false);
        keyLightGo.transform.localPosition = new Vector3(1.8f, 1.8f, -2.2f);
        Light keyLight = keyLightGo.AddComponent<Light>();
        keyLight.type = LightType.Point;
        keyLight.range = 10f;
        keyLight.intensity = 10f;
        keyLight.color = new Color(1f, 0.96f, 0.90f);

        GameObject fillLightGo = new GameObject("CatFillLight");
        fillLightGo.transform.SetParent(rig.transform, false);
        fillLightGo.transform.localPosition = new Vector3(-2.0f, 0.6f, 1.8f);
        Light fillLight = fillLightGo.AddComponent<Light>();
        fillLight.type = LightType.Point;
        fillLight.range = 10f;
        fillLight.intensity = 5f;
        fillLight.color = new Color(0.75f, 0.85f, 1f);

        Transform existingView = scroller.transform.Find(RawImageName);
        if (existingView != null)
            Undo.DestroyObjectImmediate(existingView.gameObject);

        GameObject viewGo = new GameObject(RawImageName, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage), typeof(AspectRatioFitter));
        Undo.RegisterCreatedObjectUndo(viewGo, "Create Cat Easter Egg View");
        viewGo.transform.SetParent(scroller.transform, false);

        RectTransform viewRect = viewGo.GetComponent<RectTransform>();
        viewRect.anchorMin = Vector2.zero;
        viewRect.anchorMax = Vector2.one;
        viewRect.offsetMin = Vector2.zero;
        viewRect.offsetMax = Vector2.zero;

        RawImage rawImage = viewGo.GetComponent<RawImage>();
        rawImage.texture = rt;
        rawImage.color = Color.white;
        rawImage.raycastTarget = false;

        AspectRatioFitter fitter = viewGo.GetComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = 4f / 3f;

        viewGo.SetActive(false);
        rig.SetActive(false);

        Undo.RecordObject(scroller, "Wire Credits Cat Easter Egg");
        scroller.easterEggObject = viewGo;
        scroller.easterEggRig = rig;
        scroller.easterEggSpinTransform = pivot.transform;
        scroller.hideContentDuringEasterEgg = true;
        EditorUtility.SetDirty(scroller);

        EditorSceneManager.MarkSceneDirty(scroller.gameObject.scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[CreditsCatSetup] Готово! Кот подключён к концу титров (Cat_RT 320x240, автоцентровка и свет). Нажми Ctrl+S.");
    }

    private static void ApplyCatTextureIfMissing(GameObject catInstance)
    {
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(CatTexPath);
        if (tex == null) return;

        Renderer[] renderers = catInstance.GetComponentsInChildren<Renderer>(true);
        Material fallbackMat = null;

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null) continue;

            Material[] mats = r.sharedMaterials;
            bool changed = false;
            for (int m = 0; m < mats.Length; m++)
            {
                bool needsTex = mats[m] == null || mats[m].mainTexture == null;
                if (needsTex)
                {
                    if (fallbackMat == null)
                    {
                        fallbackMat = AssetDatabase.LoadAssetAtPath<Material>(CatMatPath);
                        if (fallbackMat == null)
                        {
                            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                            if (shader == null) shader = Shader.Find("Standard");
                            fallbackMat = new Material(shader);
                            fallbackMat.SetTexture("_BaseMap", tex);
                            fallbackMat.SetTexture("_MainTex", tex);
                            fallbackMat.SetFloat("_Smoothness", 0.1f);
                            AssetDatabase.CreateAsset(fallbackMat, CatMatPath);
                        }
                    }

                    mats[m] = fallbackMat;
                    changed = true;
                }
            }

            if (changed)
                r.sharedMaterials = mats;
        }
    }
}
#endif

#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DriverVariantsSetup
{
    private const string ModelsBase = "Assets/_Game/Models/characters-psx/source/Characters_psx/Characters_psx/Models/";
    private const string VisitorsBase = "Assets/_Game/ScriptableObjects/Visitors/";
    private const string ControllerPath = "Assets/_Game/Models/DriverAnimator.controller";
    private const string ContainerName = "DriverModels";

    private struct VariantSpec
    {
        public string label;
        public string fbxRelativePath;
        public string visitorAsset;

        public VariantSpec(string label, string fbxRelativePath, string visitorAsset)
        {
            this.label = label;
            this.fbxRelativePath = fbxRelativePath;
            this.visitorAsset = visitorAsset;
        }
    }

    private static readonly VariantSpec[] ExtraVariants =
    {
        new VariantSpec("02_Savelyeva (Female_02)", "Female/Character_Female_02.fbx", "02_Savelyeva.asset"),
        new VariantSpec("03_Kuznetsov (Char_02)", "Male/Character_02.fbx", "03_Kuznetsov.asset"),
        new VariantSpec("04_Gromov (Char_07)", "Male/Character_07.fbx", "04_Gromov.asset"),
        new VariantSpec("05_Karpov (Char_12)", "Male/Character_12.fbx", "05_Karpov.asset"),
        new VariantSpec("06_Sokolov (Char_09)", "Male/Character_09.fbx", "06_Sokolov.asset"),
        new VariantSpec("07_Volkov (Char_15)", "Male/Character_15.fbx", "07_Volkov.asset"),
        new VariantSpec("08_Orlova (Female_Doctor)", "Female/Character_23_Female_Doctor.fbx", "08_Orlova.asset"),
        new VariantSpec("10_Stepanov (Police)", "Male/Character_17_Police.fbx", "10_Stepanov.asset"),
        new VariantSpec("11_Mikhailov (Char_11)", "Male/Character_11.fbx", "11_Mikhailov.asset"),
        new VariantSpec("12_Belov (Char_05)", "Male/Character_05.fbx", "12_Belov.asset"),
        new VariantSpec("13_Kovalev (Char_29)", "Male/Character_29.fbx", "13_Kovalev.asset"),
        new VariantSpec("15_Unknown (Killer)", "Killers/Character_Killer.fbx", "15_Unknown.asset"),
    };

    [MenuItem("Outbound/Setup Driver Variants")]
    public static void Setup()
    {
        DriverController driver = Object.FindFirstObjectByType<DriverController>(FindObjectsInactive.Include);
        if (driver == null)
        {
            Debug.LogError("[DriverVariantsSetup] DriverController не найден в открытой сцене!");
            return;
        }

        RuntimeAnimatorController animController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
        if (animController == null)
        {
            Debug.LogError($"[DriverVariantsSetup] Не найден контроллер анимаций: {ControllerPath}");
            return;
        }

        Undo.RegisterFullObjectHierarchyUndo(driver.gameObject, "Setup Driver Variants");

        for (int i = 0; i < ExtraVariants.Length; i++)
        {
            string fbxPath = ModelsBase + ExtraVariants[i].fbxRelativePath;
            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[DriverVariantsSetup] Не найден FBX: {fbxPath}");
                continue;
            }

            if (importer.animationType != ModelImporterAnimationType.Human ||
                importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.SaveAndReimport();
            }
        }

        Transform existingContainer = driver.transform.Find(ContainerName);
        if (existingContainer != null)
            Undo.DestroyObjectImmediate(existingContainer.gameObject);

        var baseVisuals = new List<GameObject>();
        for (int i = 0; i < driver.transform.childCount; i++)
        {
            Transform child = driver.transform.GetChild(i);
            if (child.name == ContainerName) continue;
            baseVisuals.Add(child.gameObject);
        }

        Animator baseAnimator = driver.GetComponent<Animator>();
        if (baseAnimator != null)
        {
            baseAnimator.applyRootMotion = false;
            if (baseAnimator.runtimeAnimatorController == null)
                baseAnimator.runtimeAnimatorController = animController;
        }

        var containerGo = new GameObject(ContainerName);
        Undo.RegisterCreatedObjectUndo(containerGo, "Create DriverModels");
        containerGo.transform.SetParent(driver.transform, false);
        containerGo.transform.localPosition = Vector3.zero;
        containerGo.transform.localRotation = Quaternion.identity;
        containerGo.transform.localScale = Vector3.one;

        var variantList = new List<DriverController.DriverVariant>
        {
            new DriverController.DriverVariant
            {
                label = "01_Morozov (Char_04)",
                visualRoots = baseVisuals.ToArray(),
                animator = baseAnimator
            }
        };

        SetVisitorDriverIndex("01_Morozov.asset", 0);

        for (int i = 0; i < ExtraVariants.Length; i++)
        {
            var spec = ExtraVariants[i];
            string fbxPath = ModelsBase + spec.fbxRelativePath;
            GameObject fbxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbxPrefab == null)
            {
                Debug.LogWarning($"[DriverVariantsSetup] Пропуск, не загружен префаб: {fbxPath}");
                continue;
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(fbxPrefab, containerGo.transform);
            Undo.RegisterCreatedObjectUndo(instance, "Create Driver Variant " + spec.label);
            instance.name = spec.label;
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;

            Animator anim = instance.GetComponent<Animator>();
            if (anim == null) anim = instance.AddComponent<Animator>();
            anim.runtimeAnimatorController = animController;
            anim.applyRootMotion = false;
            anim.enabled = false;

            instance.SetActive(false);

            int variantIndex = variantList.Count;
            variantList.Add(new DriverController.DriverVariant
            {
                label = spec.label,
                visualRoots = new[] { instance },
                animator = anim
            });

            SetVisitorDriverIndex(spec.visitorAsset, variantIndex);
        }

        driver.driverVariants = variantList.ToArray();
        if (driver.lookTarget == null && Camera.main != null)
            driver.lookTarget = Camera.main.transform;

        driver.SetModel(0);

        EditorUtility.SetDirty(driver);
        EditorSceneManager.MarkSceneDirty(driver.gameObject.scene);
        AssetDatabase.SaveAssets();

        Debug.Log($"[DriverVariantsSetup] Готово! Подключено моделей водителей: {variantList.Count}. Нажми Ctrl+S, чтобы сохранить сцену.");
    }

    private static void SetVisitorDriverIndex(string assetFileName, int index)
    {
        string path = VisitorsBase + assetFileName;
        var visitor = AssetDatabase.LoadAssetAtPath<VisitorData>(path);
        if (visitor == null)
        {
            Debug.LogWarning($"[DriverVariantsSetup] Не найден ассет посетителя: {path}");
            return;
        }

        Undo.RecordObject(visitor, "Set Driver Model Index");
        visitor.driverModelIndex = index;
        EditorUtility.SetDirty(visitor);
    }
}
#endif

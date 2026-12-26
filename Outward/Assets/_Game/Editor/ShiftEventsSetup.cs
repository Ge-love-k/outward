#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ShiftEventsSetup
{
    private const string VisitorsFolder = "Assets/_Game/ScriptableObjects/Visitors/";
    private const string IntroCallPath = VisitorsFolder + "00_IntroCall.asset";
    private const string KovalevPath = VisitorsFolder + "13_Kovalev.asset";

    [MenuItem("Outbound/Setup Shift Calls")]
    public static void Setup()
    {
        VisitorData introCall = AssetDatabase.LoadAssetAtPath<VisitorData>(IntroCallPath);
        if (introCall == null)
        {
            introCall = ScriptableObject.CreateInstance<VisitorData>();
            AssetDatabase.CreateAsset(introCall, IntroCallPath);
        }

        Undo.RecordObject(introCall, "Configure Intro Call");
        introCall.isPhoneCall = true;
        introCall.isFinalVisitor = false;
        introCall.arrivalTime = "19:20";
        introCall.dialogueLine = "КПП-04, на связи штаб. Заступил? Добро. Работа простая: проверяешь пропуск, сверяешь имя, номер и цель. После десяти вечера — только со спецдопуском. Дорога однополосная, так что слева посетителей не проглядишь. Если что — на связи. Конец смены в полночь.";
        EditorUtility.SetDirty(introCall);

        VisitorData kovalev = AssetDatabase.LoadAssetAtPath<VisitorData>(KovalevPath);
        if (kovalev != null)
        {
            Undo.RecordObject(kovalev, "Configure Kovalev Branching Call");
            kovalev.hasPostDecisionCall = true;
            kovalev.allowCallLine = "КПП-04, приём… Я по датчику шлагбаума смотрю — ты его зачем поднимал? Выездную линию пересчитай… Ну? Никто ж не подъезжал. Слышь… ты его закрой-то обратно. А то стоишь с открытым в лес.";
            kovalev.denyCallLine = "Четвёртый, ты чего там микрофон на прослушку не выключил? Я три минуты слушаю, как ты сам с собой разговариваешь. На трассе пусто, последняя машина полчаса назад прошла.";
            kovalev.postDecisionCallDuration = 9f;
            EditorUtility.SetDirty(kovalev);
        }
        else
        {
            Debug.LogWarning("[ShiftEventsSetup] Не найден " + KovalevPath);
        }

        GameManager gm = Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
        if (gm != null)
        {
            Undo.RecordObject(gm, "Insert Intro Call");
            var list = new List<VisitorData>();
            if (gm.visitors != null)
                list.AddRange(gm.visitors);

            list.RemoveAll(v => v == null);
            if (!list.Contains(introCall))
            {
                list.Insert(0, introCall);
                gm.visitors = list.ToArray();
                EditorUtility.SetDirty(gm);
                EditorSceneManager.MarkSceneDirty(gm.gameObject.scene);
            }
        }
        else
        {
            Debug.LogWarning("[ShiftEventsSetup] GameManager не найден в открытой сцене.");
        }

        AssetDatabase.SaveAssets();
        Debug.Log("[ShiftEventsSetup] Готово! 00_IntroCall добавлен в начало очереди, разветвлённый звонок после 13_Kovalev настроен. Нажми Ctrl+S.");
    }
}
#endif
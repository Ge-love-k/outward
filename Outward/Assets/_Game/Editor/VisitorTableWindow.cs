using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public class VisitorTableWindow : EditorWindow
{
    private List<VisitorData> visitors = new List<VisitorData>();
    private Vector2 scrollPos;

    private static readonly string[] CarNames = { "0: Внедорожник", "1: Фургон", "2: Универсал" };

    [MenuItem("Outbound/Visitor Table")]
    public static void Open()
    {
        var window = GetWindow<VisitorTableWindow>("Visitor Table");
        window.minSize = new Vector2(960, 420);
        window.RefreshList();
    }

    private void OnEnable()
    {
        RefreshList();
    }

    private void RefreshList()
    {
        visitors = AssetDatabase.FindAssets("t:VisitorData")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<VisitorData>)
            .Where(v => v != null)
            .OrderBy(v => v.name)
            .ToList();
    }

    private void OnGUI()
    {
        DrawToolbar();
        DrawHeader();

        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

        for (int i = 0; i < visitors.Count; i++)
        {
            var v = visitors[i];
            if (v == null) continue;

            // Лёгкая подсветка строк для звонков и финала
            Color prevBg = GUI.backgroundColor;
            if (v.isPhoneCall) GUI.backgroundColor = new Color(0.75f, 0.85f, 1f);
            else if (v.isFinalVisitor) GUI.backgroundColor = new Color(1f, 0.78f, 0.78f);

            EditorGUILayout.BeginHorizontal("box");
            GUI.backgroundColor = prevBg;

            // Клик по имени выделяет .asset в окне Project
            if (GUILayout.Button(v.name, EditorStyles.miniButton, GUILayout.Width(125)))
            {
                EditorGUIUtility.PingObject(v);
                Selection.activeObject = v;
            }

            EditorGUI.BeginChangeCheck();

            string driverName = EditorGUILayout.TextField(v.driverName, GUILayout.Width(115));
            string plateNumber = EditorGUILayout.TextField(v.plateNumber, GUILayout.Width(85));
            string passNumber = EditorGUILayout.TextField(v.passNumber, GUILayout.Width(65));
            string arrivalTime = EditorGUILayout.TextField(v.arrivalTime, GUILayout.Width(50));
            bool hasPermit = EditorGUILayout.Toggle(v.hasSpecialPermit, GUILayout.Width(45));
            bool shouldAllow = EditorGUILayout.Toggle(v.shouldAllow, GUILayout.Width(45));
            int carIdx = EditorGUILayout.Popup(Mathf.Clamp(v.carModelIndex, 0, CarNames.Length - 1), CarNames, GUILayout.Width(115));
            Color carColor = EditorGUILayout.ColorField(GUIContent.none, v.carColor, true, false, false, GUILayout.Width(65));
            bool isCall = EditorGUILayout.Toggle(v.isPhoneCall, GUILayout.Width(45));
            bool isFinal = EditorGUILayout.Toggle(v.isFinalVisitor, GUILayout.Width(45));

            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(v, "Edit Visitor Data");
                v.driverName = driverName;
                v.plateNumber = plateNumber;
                v.passNumber = passNumber;
                v.arrivalTime = arrivalTime;
                v.hasSpecialPermit = hasPermit;
                v.shouldAllow = shouldAllow;
                v.carModelIndex = carIdx;
                v.carColor = carColor;
                v.isPhoneCall = isCall;
                v.isFinalVisitor = isFinal;
                EditorUtility.SetDirty(v);
            }

            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.EndScrollView();
    }

    private void DrawToolbar()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

        if (GUILayout.Button("Обновить список", EditorStyles.toolbarButton, GUILayout.Width(120)))
            RefreshList();

        if (GUILayout.Button("Сохранить все (.asset)", EditorStyles.toolbarButton, GUILayout.Width(150)))
        {
            AssetDatabase.SaveAssets();
            Debug.Log($"Сохранено карточек: {visitors.Count}");
        }

        GUILayout.FlexibleSpace();
        GUILayout.Label($"Всего: {visitors.Count}", EditorStyles.miniLabel);

        EditorGUILayout.EndHorizontal();
    }

    private void DrawHeader()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
        GUILayout.Label("Asset", EditorStyles.boldLabel, GUILayout.Width(125));
        GUILayout.Label("ФИО", EditorStyles.boldLabel, GUILayout.Width(115));
        GUILayout.Label("Номер", EditorStyles.boldLabel, GUILayout.Width(85));
        GUILayout.Label("Пропуск", EditorStyles.boldLabel, GUILayout.Width(65));
        GUILayout.Label("Время", EditorStyles.boldLabel, GUILayout.Width(50));
        GUILayout.Label("Доп.", EditorStyles.boldLabel, GUILayout.Width(45));
        GUILayout.Label("Пуск?", EditorStyles.boldLabel, GUILayout.Width(45));
        GUILayout.Label("Машина", EditorStyles.boldLabel, GUILayout.Width(115));
        GUILayout.Label("Цвет", EditorStyles.boldLabel, GUILayout.Width(65));
        GUILayout.Label("Звон.", EditorStyles.boldLabel, GUILayout.Width(45));
        GUILayout.Label("Фин.", EditorStyles.boldLabel, GUILayout.Width(45));
        EditorGUILayout.EndHorizontal();
    }
}
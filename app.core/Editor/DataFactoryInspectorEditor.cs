using System;
using System.Collections.Generic;
using System.Reflection;
using Pool;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(DataFactoryInspector), true)]
public class DataFactoryInspectorEditor : Editor
{
    private static readonly FieldInfo FactoryField =
        typeof(DataFactory).GetField("Factory", BindingFlags.Static | BindingFlags.NonPublic);

    private readonly List<(Type Type, int Count, int MinCount)> rows = new();
    public int showThreshold = 5;

    public override bool RequiresConstantRepaint() => target is DataFactoryInspector inspector && inspector.Check;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        if (!((DataFactoryInspector)target).Check)
            return;

        if (!(FactoryField?.GetValue(null) is DataFactoryImpl factory))
        {
            EditorGUILayout.HelpBox("当前没有使用 Pool.DataFactoryImpl。", MessageType.Info);
            return;
        }

        showThreshold = Mathf.Max(1, EditorGUILayout.IntField("最少缓存数量", showThreshold));
        if (Event.current.type == EventType.Layout)
        {
            rows.Clear();
            factory.CollectPoolStats(rows, showThreshold);
        }

        DrawRow("类型", "缓存数量", "最小常驻", EditorStyles.boldLabel);
        foreach (var row in rows)
            DrawRow(row.Type.FullName, row.Count.ToString(), row.MinCount.ToString(), EditorStyles.label);
    }

    private static void DrawRow(string type, string count, string minimum, GUIStyle style)
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            GUILayout.Label(type, style, GUILayout.ExpandWidth(true));
            GUILayout.Label(count, style, GUILayout.Width(72));
            GUILayout.Label(minimum, style, GUILayout.Width(72));
        }
    }
}

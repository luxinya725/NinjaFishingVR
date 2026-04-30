using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ZooSpawner))]
public class ZooSpawnerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        GUILayout.Space(10);

        ZooSpawner zooSpawner = (ZooSpawner)target;

        if (GUILayout.Button("Build Zoo"))
        {
            BuildZoo(zooSpawner);
        }

        if (GUILayout.Button("Clear Zoo"))
        {
            ClearZoo(zooSpawner);
        }
    }

    private static void BuildZoo(ZooSpawner zooSpawner)
    {
        if (zooSpawner == null) return;

        string folder = zooSpawner.PrefabFolderPath;
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { folder });

        if (guids == null || guids.Length == 0)
        {
            Debug.LogWarning($"No prefabs found in folder: {folder}", zooSpawner);
            return;
        }

        ClearZoo(zooSpawner);

        List<GameObject> prefabs = new List<GameObject>();
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null)
                prefabs.Add(prefab);
        }

        prefabs.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();

        for (int i = 0; i < prefabs.Count; i++)
        {
            GameObject prefab = prefabs[i];
            if (prefab == null) continue;

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, zooSpawner.transform);
            if (instance == null) continue;

            Undo.RegisterCreatedObjectUndo(instance, "Build Zoo");

            instance.name = prefab.name;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = prefab.transform.localScale;

            Vector3 localPos = zooSpawner.GetLocalGridPosition(i, prefabs.Count);
            instance.transform.localPosition = localPos;

            zooSpawner.PrepareInstance(instance);
        }

        Undo.CollapseUndoOperations(undoGroup);
        EditorUtility.SetDirty(zooSpawner.gameObject);
    }

    private static void ClearZoo(ZooSpawner zooSpawner)
    {
        if (zooSpawner == null) return;

        List<GameObject> children = new List<GameObject>();
        for (int i = zooSpawner.transform.childCount - 1; i >= 0; i--)
        {
            children.Add(zooSpawner.transform.GetChild(i).gameObject);
        }

        foreach (GameObject child in children)
        {
            Undo.DestroyObjectImmediate(child);
        }

        EditorUtility.SetDirty(zooSpawner.gameObject);
    }
}
using UnityEngine;
using System.Collections.Generic;
using System.IO;

#if UNITY_EDITOR
using UnityEditor;
#endif

public static class PrefabCatalogBuilder
{
#if UNITY_EDITOR
    public static List<PrefabInfo> ScanPrefabs(string folderPath)
    {
        List<PrefabInfo> catalog = new List<PrefabInfo>();
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { folderPath });

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) continue;

            // Get prefab visual size
            Renderer r = prefab.GetComponentInChildren<Renderer>();
            Vector3 size = r ? r.bounds.size : Vector3.one;

            // Try to infer category from folder name
            string folderName = Path.GetFileName(Path.GetDirectoryName(path)).ToLower();
            string tag = folderName.Contains("tree") || folderName.Contains("nature") ? "nature"
                       : folderName.Contains("house") || folderName.Contains("building") ? "structure"
                       : "misc";

            catalog.Add(new PrefabInfo
            {
                type = prefab.name.ToLower(),
                size = new SimpleVector3(size),   // ✅ safe serializable struct
                description = $"Type: {tag}, prefab '{prefab.name}' found in {Path.GetDirectoryName(path)}"
            });
        }

        return catalog;
    }
#endif
}

/// <summary>
/// Lightweight serializable description of a prefab.
/// </summary>
[System.Serializable]
public class PrefabInfo
{
    public string type;
    public SimpleVector3 size;
    public string description;
}

/// <summary>
/// Safe replacement for Vector3 in JSON—no self-references.
/// </summary>
[System.Serializable]
public struct SimpleVector3
{
    public float x, y, z;

    public SimpleVector3(Vector3 v)
    {
        x = v.x;
        y = v.y;
        z = v.z;
    }

    public Vector3 ToVector3() => new Vector3(x, y, z);
}

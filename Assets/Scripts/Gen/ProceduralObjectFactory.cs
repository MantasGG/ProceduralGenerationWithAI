using UnityEngine;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

public class ProceduralObjectFactory : MonoBehaviour
{
    [Header("Prefab Management")]
#if UNITY_EDITOR
    [Tooltip("Folder to scan for prefabs (Editor only)")]
    public string prefabScanFolder = "Assets/Prefabs";
#endif

    [Tooltip("Prefab catalog automatically populated from folder")]
    public List<PrefabInfo> prefabCatalog = new();

    private readonly Dictionary<string, GameObject> instances = new();
    private Dictionary<string, GameObject> prefabCache = new();

    void Awake()
    {
#if UNITY_EDITOR
        prefabCatalog = PrefabCatalogBuilder.ScanPrefabs(prefabScanFolder);
        Debug.Log($"🧩 Scanned {prefabCatalog.Count} prefabs from {prefabScanFolder}");
#else
        // Load cached prefab catalog in builds
        string path = Path.Combine(Application.streamingAssetsPath, "prefab_catalog.json");
        if (File.Exists(path))
        {
            prefabCatalog = JsonConvert.DeserializeObject<List<PrefabInfo>>(File.ReadAllText(path));
            Debug.Log($"📦 Loaded prefab catalog with {prefabCatalog.Count} prefabs from StreamingAssets.");
        }
#endif
        CachePrefabs();
    }

    private void CachePrefabs()
    {
#if UNITY_EDITOR
        foreach (var info in prefabCatalog)
        {
            string[] found = UnityEditor.AssetDatabase.FindAssets(info.type + " t:Prefab");
            if (found.Length > 0)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(found[0]);
                var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null)
                    prefabCache[info.type] = prefab;
            }
        }
#endif
    }

    public void CreateOrReplace(string id, string type, Vector3 position)
    {
        Remove(id);
        position.y = GetTerrainHeight(position);

        if (!TryGetPrefab(type, out var prefab))
        {
            Debug.LogWarning($"Unknown type or missing prefab for: {type}. Creating debug cube.");
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.position = position;
            cube.name = id + "_DEBUG";
            instances[id] = cube;
            return;
        }

        var go = Instantiate(prefab, position, Quaternion.identity);
        go.name = id;
        instances[id] = go;
    }

    public bool TryGetPrefab(string type, out GameObject prefab)
    {
        if (prefabCache.TryGetValue(type.ToLower(), out prefab))
            return true;

        prefab = null;
        return false;
    }

    public Vector3 GetPrefabSizeForType(string type)
    {
        if (!TryGetPrefab(type, out var prefab) || prefab == null) return Vector3.one;
        return GetRenderableBoundsSize(prefab);
    }

    public GameObject GetInstance(string id) => instances.TryGetValue(id, out var go) ? go : null;

    public void Remove(string id)
    {
        if (instances.TryGetValue(id, out var go))
        {
            if (go != null) Destroy(go);
            instances.Remove(id);
        }
    }

    float GetTerrainHeight(Vector3 worldPos)
    {
        if (Terrain.activeTerrain == null) return worldPos.y;
        Terrain t = Terrain.activeTerrain;
        Vector3 terrainPos = t.GetPosition();
        return t.SampleHeight(worldPos) + terrainPos.y;
    }

    Vector3 GetRenderableBoundsSize(GameObject prefab)
    {
        var rens = prefab.GetComponentsInChildren<Renderer>(true);
        if (rens == null || rens.Length == 0) return Vector3.one;
        Bounds b = rens[0].bounds;
        for (int i = 1; i < rens.Length; i++) b.Encapsulate(rens[i].bounds);
        return b.size;
    }

#if UNITY_EDITOR
    [ContextMenu("Export Prefab Catalog")]
    public void ExportPrefabCatalog()
    {
        string path = Application.streamingAssetsPath;
        Directory.CreateDirectory(path);
        string file = Path.Combine(path, "prefab_catalog.json");
        File.WriteAllText(file, JsonConvert.SerializeObject(prefabCatalog, Formatting.Indented));
        Debug.Log($"✅ Exported prefab catalog to {file}");
    }
#endif
}

using UnityEngine;
using System.Collections;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Linq;
using System.Collections.Generic;

public class AiWorldManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Terrain terrain;
    public AiClient aiClient;
    public ProceduralObjectFactory factory;

    [HideInInspector] public AiWorldState world = new();

    [Header("Placement Settings")]
    public float spacingBuffer = 5f;
    public int placementAttempts = 20;

    private Vector3 terrainCenter = Vector3.zero;
    private Vector3 terrainSize = Vector3.zero;
    private Vector3 terrainPos = Vector3.zero;

    // Terrain world-space bounds
    private float minX, maxX, minZ, maxZ;

    void Start()
    {
        if (terrain == null)
            terrain = Terrain.activeTerrain;

        if (terrain != null)
        {
            terrainPos = terrain.GetPosition();
            terrainSize = terrain.terrainData.size;

            minX = terrainPos.x;
            maxX = terrainPos.x + terrainSize.x;
            minZ = terrainPos.z;
            maxZ = terrainPos.z + terrainSize.z;

            terrainCenter = new Vector3(
                terrainPos.x + terrainSize.x * 0.5f,
                terrainPos.y,
                terrainPos.z + terrainSize.z * 0.5f
            );

            Debug.Log($"🌍 Terrain bounds synced: world=({minX:F1},{minZ:F1}) → ({maxX:F1},{maxZ:F1}), center={terrainCenter}");
        }
        else
        {
            Debug.LogWarning("⚠️ No terrain assigned or found — objects will spawn at world origin.");
        }
    }

    public void SendPrompt(string userPrompt)
    {
        string worldJson = JsonConvert.SerializeObject(world, Formatting.Indented);
        StartCoroutine(aiClient.SendPrompt(
            userPrompt,
            worldJson,
            onOk: OnAiRawResponse,
            onErr: e => Debug.LogError("ChatGPT error: " + e)
        ));
    }

    void OnAiRawResponse(string raw)
    {
        Debug.Log("🔍 RAW CHATGPT RESPONSE:\n" + raw);

        try
        {
            string inner = ExtractInnerJsonFromChatGPT(raw);
            inner = CleanJson(inner);
            inner = NormalizeArrayPositions(inner);
            Debug.Log("🧩 CLEANED JSON:\n" + inner);

            AiEditResult edit = null;

            try
            {
                edit = JsonConvert.DeserializeObject<AiEditResult>(inner);
            }
            catch
            {
                if (inner.StartsWith("\"") && inner.EndsWith("\""))
                {
                    string unescaped = JsonConvert.DeserializeObject<string>(inner);
                    Debug.Log("🧩 Unescaped inner JSON:\n" + unescaped);
                    edit = JsonConvert.DeserializeObject<AiEditResult>(unescaped);
                }
            }

            if (edit == null)
            {
                Debug.LogError("AI JSON null or couldn't deserialize.");
                return;
            }

            ApplyAIChanges(edit);
        }
        catch (System.Exception ex)
        {
            Debug.LogError("Parse failed: " + ex.Message + "\nRAW:\n" + raw);
        }
    }

    void ApplyAIChanges(AiEditResult edit)
    {
        // Remove old objects
        foreach (var id in edit.remove)
        {
            Debug.Log($"❌ Removing {id}");
            factory.Remove(id);
            world.objects.RemoveAll(o => o.id == id);
        }

        // Add new objects
        foreach (var obj in edit.add)
        {
            if (string.IsNullOrEmpty(obj.type))
            {
                Debug.LogWarning("⚠️ Skipping object with no 'type' field.");
                continue;
            }

            if (string.IsNullOrEmpty(obj.id))
                obj.id = $"{obj.type}_{System.Guid.NewGuid().ToString("N").Substring(0, 6)}";

            PlacedObject reference = FindReferenceObject(obj.type);

            bool invalidCoords = Mathf.Abs(obj.position.x) > terrainSize.x ||
                                 Mathf.Abs(obj.position.z) > terrainSize.z ||
                                 (obj.position.x == 0 && obj.position.z == 0 && world.objects.Count > 0);

            if (invalidCoords)
            {
                if (reference != null)
                {
                    float refRadius = Mathf.Max(reference.size.x, reference.size.z) * 0.5f;
                    float buffer = Random.Range(5f, 15f);
                    float dist = refRadius + buffer;
                    float angle = Random.Range(0f, Mathf.PI * 2f);

                    obj.position.x = reference.position.x + Mathf.Cos(angle) * dist;
                    obj.position.z = reference.position.z + Mathf.Sin(angle) * dist;

                    Debug.Log($"🌿 Placing {obj.type} near {reference.id} (radius={refRadius:F1}, buffer={buffer:F1}, total={dist:F1})");
                }
                else
                {
                    float halfX = terrainSize.x * 0.5f;
                    float halfZ = terrainSize.z * 0.5f;
                    obj.position.x = Random.Range(-halfX * 0.8f, halfX * 0.8f);
                    obj.position.z = Random.Range(-halfZ * 0.8f, halfZ * 0.8f);
                    Debug.Log($"🌍 Placing {obj.type} randomly at ({obj.position.x:F1},{obj.position.z:F1})");
                }
            }

            float clampHalfX = terrainSize.x * 0.5f;
            float clampHalfZ = terrainSize.z * 0.5f;
            obj.position.x = Mathf.Clamp(obj.position.x, -clampHalfX, clampHalfX);
            obj.position.z = Mathf.Clamp(obj.position.z, -clampHalfZ, clampHalfZ);

            var newSize = factory.GetPrefabSizeForType(obj.type);
            if (newSize == Vector3.zero) newSize = Vector3.one;

            var proposal = new PlacedObject
            {
                id = obj.id,
                type = obj.type,
                position = obj.position,
                size = Vector3Serializable.From(newSize)
            };

            TryResolveOverlap(ref proposal);

            Vector3 worldPos = terrainCenter + proposal.position.ToVector3();
            worldPos.y = GetTerrainHeight(worldPos) + Random.Range(-0.5f, 1f);

            Debug.Log($"🚀 Spawning {proposal.type} at {worldPos.x:F1},{worldPos.y:F1},{worldPos.z:F1}");
            factory.CreateOrReplace(proposal.id, proposal.type, worldPos);

            var existing = world.objects.FirstOrDefault(o => o.id == proposal.id);
            if (existing != null)
            {
                existing.position = proposal.position;
                existing.size = proposal.size;
            }
            else
            {
                world.objects.Add(proposal);
            }
        }

        Debug.Log("✅ World updated by AI.");
    }

    PlacedObject FindReferenceObject(string newType)
    {
        if (world.objects.Count == 0)
            return null;

        if (newType.ToLower().Contains("tree") || newType.ToLower().Contains("fence"))
        {
            var house = world.objects.FirstOrDefault(o => o.type.ToLower().Contains("house"));
            if (house != null) return house;
        }

        return world.objects.LastOrDefault();
    }

    void TryResolveOverlap(ref PlacedObject candidate)
    {
        if (world.objects.Count == 0)
            return;

        Vector2 basePos = new Vector2(candidate.position.x, candidate.position.z);
        float baseRadius = Mathf.Max(candidate.size.x, candidate.size.z) * 0.5f;
        bool placed = false;

        for (int attempt = 0; attempt < placementAttempts; attempt++)
        {
            if (!OverlapsAny(candidate))
            {
                placed = true;
                if (attempt > 0)
                    Debug.Log($"✅ {candidate.id} placed after {attempt} adjustments.");
                break;
            }

            float ang = Random.Range(0f, Mathf.PI * 2f);
            float step = (baseRadius * 0.5f) + spacingBuffer + attempt * 2f;
            Vector2 offset = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * step;

            Vector2 next = basePos + offset;
            float halfX = terrainSize.x * 0.5f;
            float halfZ = terrainSize.z * 0.5f;
            next.x = Mathf.Clamp(next.x, -halfX, halfX);
            next.y = Mathf.Clamp(next.y, -halfZ, halfZ);

            candidate.position.x = next.x;
            candidate.position.z = next.y;
        }

        if (!placed)
        {
            Debug.LogWarning($"⚠️ Could not fully resolve overlap for {candidate.id} after {placementAttempts} attempts. Placing anyway.");
        }
    }

    bool OverlapsAny(PlacedObject a)
    {
        float aHalf = Mathf.Max(a.size.x, a.size.z) * 0.5f;
        foreach (var b in world.objects)
        {
            if (b.id == a.id) continue;
            float bHalf = Mathf.Max(b.size.x, b.size.z) * 0.5f;

            float minDist = aHalf + bHalf + spacingBuffer;
            float dx = a.position.x - b.position.x;
            float dz = a.position.z - b.position.z;
            float dist = Mathf.Sqrt(dx * dx + dz * dz);

            if (dist < minDist) return true;
        }
        return false;
    }

    float GetTerrainHeight(Vector3 worldPos)
    {
        if (terrain == null) return worldPos.y;
        return terrain.SampleHeight(worldPos) + terrain.GetPosition().y;
    }

    string ExtractInnerJsonFromChatGPT(string raw)
    {
        try
        {
            var j = JObject.Parse(raw);
            var text = j["choices"]?[0]?["message"]?["content"]?.ToString();
            if (!string.IsNullOrEmpty(text))
                return text;
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("ChatGPT JSON extract failed: " + ex.Message);
        }

        int a = raw.IndexOf('{');
        int b = raw.LastIndexOf('}');
        return (a >= 0 && b > a) ? raw.Substring(a, b - a + 1) : raw;
    }

    string CleanJson(string input)
    {
        input = input.Trim();
        if (input.StartsWith("json"))
            input = input.Substring(4).Trim();

        input = input.Replace("\\n", "\n").Replace("\\\"", "\"");

        if (input.StartsWith("```"))
        {
            int first = input.IndexOf('\n');
            int last = input.LastIndexOf("```");
            if (first >= 0 && last > first)
                input = input.Substring(first + 1, last - first - 1);
        }

        return input.Trim();
    }

    // 🧠 Fix: support ["x","y","z"] array positions
    string NormalizeArrayPositions(string json)
    {
        try
        {
            JObject root = JObject.Parse(json);
            if (root["add"] is JArray addArray)
            {
                foreach (JObject obj in addArray)
                {
                    if (obj["position"] is JArray posArr && posArr.Count >= 3)
                    {
                        obj["position"] = new JObject
                        {
                            ["x"] = posArr[0],
                            ["y"] = posArr[1],
                            ["z"] = posArr[2]
                        };
                    }
                }
            }
            return root.ToString(Formatting.None);
        }
        catch
        {
            return json;
        }
    }

    // Visualize terrain bounds
    void OnDrawGizmos()
    {
        if (terrain == null) return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(terrainCenter, new Vector3(terrainSize.x, 0.2f, terrainSize.z));

        Gizmos.color = Color.red;
        Gizmos.DrawSphere(terrainCenter, 2f);
    }
}

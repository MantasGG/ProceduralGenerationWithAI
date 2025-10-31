using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ProceduralObjectFactory))]
public class ProceduralObjectFactoryEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        ProceduralObjectFactory factory = (ProceduralObjectFactory)target;

        EditorGUILayout.Space(10);

        if (GUILayout.Button("▶ Test Spawn House"))
        {
            factory.CreateOrReplace("manual_test", "house", new Vector3(0, 0, 0));
            Debug.Log("🏠 Test house spawned manually at (0,0,0)");
        }

        if (GUILayout.Button("🌳 Test Spawn Tree"))
        {
            factory.CreateOrReplace("manual_tree", "tree", new Vector3(2, 0, 2));
            Debug.Log("🌳 Test tree spawned manually at (2,0,2)");
        }

        if (GUILayout.Button("🧱 Test Spawn Fence"))
        {
            factory.CreateOrReplace("manual_fence", "fence", new Vector3(0, 0, 0));
            Debug.Log("🧱 Test fence spawned manually at (0,0,0)");
        }
    }
}

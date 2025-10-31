using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable] public class AiWorldState { public List<PlacedObject> objects = new(); }

[Serializable]
public class PlacedObject
{
    public string id;
    public string type;
    public Vector3Serializable position;
    public Vector3Serializable size;
}

[Serializable]
public struct Vector3Serializable
{
    public float x, y, z;
    public Vector3Serializable(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
    public Vector3 ToVector3() => new(x, y, z);
    public static Vector3Serializable From(Vector3 v) => new(v.x, v.y, v.z);
}

[Serializable]
public class AiEditResult
{
    public List<PlacedObject> add = new();   // objects to add
    public List<string> remove = new();      // object IDs to remove
}

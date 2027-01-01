using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Puentes por tramos: cada tramo es un tablero de 4 m que se encadena con el anterior.
public class Bridges : MonoBehaviour
{
    public const float Length = 4f, Width = 5f;
    public const int Cost = 150;

    [Serializable] public struct Segment { public float x, y, z, yaw; }
    [Serializable] class Data { public List<Segment> list = new List<Segment>(); }

    Data data = new Data();
    GameObject prefab;

    static string FilePath { get { return Path.Combine(Application.persistentDataPath, "bridges.json"); } }

    public void Init(GameObject bridgePrefab)
    {
        prefab = bridgePrefab;
        if (File.Exists(FilePath)) data = JsonUtility.FromJson<Data>(File.ReadAllText(FilePath));
        foreach (var s in data.list) Spawn(s);
    }

    void Spawn(Segment s)
    {
        Instantiate(prefab, new Vector3(s.x, s.y, s.z), Quaternion.Euler(0, s.yaw, 0), transform);
    }

    public bool Deck(float px, float pz, out float y)
    {
        foreach (var s in data.list)
        {
            var local = Quaternion.Euler(0, -s.yaw, 0) * new Vector3(px - s.x, 0, pz - s.z);
            if (Mathf.Abs(local.x) <= Width * 0.5f && Mathf.Abs(local.z) <= Length * 0.5f + 0.15f) { y = s.y; return true; }
        }
        y = 0;
        return false;
    }

    // Coloca un tramo delante del vehículo. Devuelve false si ahí no hace falta.
    public bool Place(Vector3 from, float yaw, TerrainSystem terrain)
    {
        var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        float deckY;
        float height = Deck(from.x, from.z, out deckY) ? deckY : Mathf.Max(0.1f, from.y);
        for (float d = 1f; d <= 9f; d += 0.5f)
        {
            var q = from + fwd * d;
            float other;
            if (Deck(q.x, q.z, out other)) continue;
            var center = from + fwd * (d - 0.4f + Length * 0.5f);
            if (Mathf.Abs(center.z - Landscape.RiverZ(center.x)) > 12f) return false;
            var s = new Segment { x = center.x, y = height, z = center.z, yaw = yaw };
            data.list.Add(s);
            Spawn(s);
            File.WriteAllText(FilePath, JsonUtility.ToJson(data));
            return true;
        }
        return false;
    }

    public static void DeleteState() { if (File.Exists(FilePath)) File.Delete(FilePath); }
}

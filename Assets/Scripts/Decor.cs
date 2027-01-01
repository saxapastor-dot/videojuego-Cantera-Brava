using System.Collections.Generic;
using UnityEngine;

// Hierbas y adornos: desaparecen cuando se remueve el terreno bajo ellos.
public class Decor : MonoBehaviour
{
    public static readonly List<Decor> All = new List<Decor>();

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    public static void Clear(Vector3 p, float radius)
    {
        for (int i = All.Count - 1; i >= 0; i--)
        {
            var d = All[i].transform.position - p;
            if (d.x * d.x + d.z * d.z < radius * radius) All[i].gameObject.SetActive(false);
        }
    }

    // Al cargar una partida: quita los que han quedado enterrados o flotando
    public static void Settle(TerrainSystem terrain)
    {
        for (int i = All.Count - 1; i >= 0; i--)
        {
            var p = All[i].transform.position;
            if (Mathf.Abs(terrain.HeightAt(p.x, p.z) - p.y) > 0.25f || terrain.IsRoad(p)) All[i].gameObject.SetActive(false);
        }
    }
}

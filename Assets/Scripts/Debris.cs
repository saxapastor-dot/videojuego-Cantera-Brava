using System.Collections.Generic;
using UnityEngine;

// Roca, mineral o montón de tierra: vuela tras la explosión, se asienta y se puede recoger.
public class Debris : MonoBehaviour
{
    public static readonly List<Debris> All = new List<Debris>();
    public Mat mat;
    public float volume = 1f;
    Vector3 velocity;
    Vector3 spin;
    bool flying;
    TerrainSystem terrain;

    public void Launch(TerrainSystem t, Vector3 v)
    {
        terrain = t;
        velocity = v;
        spin = Random.insideUnitSphere * 360f;
        flying = true;
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Update()
    {
        if (terrain == null) return;
        var p = transform.position;
        if (!flying) { p.y = Mathf.MoveTowards(p.y, terrain.HeightAt(p.x, p.z), 4f * Time.deltaTime); transform.position = p; return; }
        velocity.y -= 18f * Time.deltaTime;
        p += velocity * Time.deltaTime;
        p.x = Mathf.Clamp(p.x, 1, Landscape.Size - 1);
        p.z = Mathf.Clamp(p.z, 1, Landscape.Size - 1);
        transform.Rotate(spin * Time.deltaTime);
        float g = terrain.HeightAt(p.x, p.z);
        if (p.y <= g && velocity.y < 0)
        {
            p.y = g;
            flying = false;
            transform.rotation = Quaternion.Euler(0, Random.Range(0, 360f), 0);
        }
        transform.position = p;
    }
}

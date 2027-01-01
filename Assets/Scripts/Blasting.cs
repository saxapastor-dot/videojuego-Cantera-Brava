using System.Collections.Generic;
using UnityEngine;

// Taladro -> agujero -> dinamita -> cuenta atrás -> explosión.
public class Blasting : MonoBehaviour
{
    class Hole { public GameObject go; public GameObject charge; public float fuse; public bool armed; }
    readonly List<Hole> holes = new List<Hole>();
    float drillTime, sound;

    public float DrillProgress { get { return drillTime / 2f; } }

    public void Drill(bool held, Worker w, float dt)
    {
        if (!held) { drillTime = 0; return; }
        var p = w.transform.position + w.transform.forward * 1.2f;
        var gm = GameManager.I;
        p.y = gm.terrain.HeightAt(p.x, p.z);
        if (p.y < Landscape.Water + 0.2f) { drillTime = 0; return; }
        drillTime += dt;
        sound -= dt;
        if (sound <= 0) { Sfx.I.Play(Sfx.I.drill, 0.6f); sound = 0.45f; }
        if (Random.value < dt * 15f) Effects.I.Dust(p, new Color(0.6f, 0.55f, 0.5f, 0.8f), 2);
        if (drillTime >= 2f)
        {
            drillTime = -1f;
            holes.Add(new Hole { go = Instantiate(gm.assets.hole, p, Quaternion.identity, transform) });
            gm.Toast("Agujero listo. Pulsa DINAMITA");
        }
    }

    public void PlaceDynamite(Worker w)
    {
        var gm = GameManager.I;
        if (gm.Data.dynamite <= 0) { gm.Toast("No queda dinamita: cómprala en el Taller"); return; }
        foreach (var h in holes)
        {
            if (h.armed || Vector3.Distance(h.go.transform.position, w.transform.position) > 2.8f) continue;
            h.armed = true;
            h.fuse = 5f;
            h.charge = Instantiate(gm.assets.dynamite, h.go.transform.position, Quaternion.identity, transform);
            gm.Data.dynamite--;
            gm.Toast("¡Fuego en el barreno! Aléjate");
            return;
        }
        gm.Toast("Primero taladra un agujero y quédate junto a él");
    }

    void Update()
    {
        for (int i = holes.Count - 1; i >= 0; i--)
        {
            var h = holes[i];
            if (!h.armed) continue;
            h.fuse -= Time.deltaTime;
            if (Random.value < Time.deltaTime * 20f)
                Effects.I.Dust(h.go.transform.position + Vector3.up, new Color(1f, 0.8f, 0.2f, 1f), 1);
            if (h.fuse > 0) continue;
            Explode(h.go.transform.position);
            Destroy(h.go);
            Destroy(h.charge);
            holes.RemoveAt(i);
        }
    }

    void Explode(Vector3 p)
    {
        var gm = GameManager.I;
        bool stone = gm.terrain.IsRock(p);
        Mat vein = gm.terrain.VeinAt(p);
        Effects.I.Explosion(p + Vector3.up * 0.5f, stone ? new Color(0.5f, 0.5f, 0.56f) : new Color(0.55f, 0.36f, 0.2f));
        Sfx.I.Play(Sfx.I.boom, 1f);
        gm.cameraRig.Shake(0.7f);
        gm.terrain.Blast(p, 4.5f, 2.2f);
        int count = stone ? 16 : 9;
        for (int i = 0; i < count; i++)
        {
            Mat m = stone ? (Random.value < 0.55f ? vein : Mat.Piedra) : Mat.Tierra;
            GameObject prefab = gm.assets.dirtPile;
            if (m == Mat.Piedra) prefab = gm.assets.rocks[Random.Range(0, 3)];
            if (m == Mat.Carbon) prefab = gm.assets.coal[Random.Range(0, 3)];
            if (m == Mat.Oro) prefab = gm.assets.gold[Random.Range(0, 3)];
            var go = Instantiate(prefab, p + Vector3.up, Quaternion.identity, transform);
            float size = Random.Range(0.6f, 1.5f);
            go.transform.localScale = Vector3.one * size;
            var d = go.AddComponent<Debris>();
            d.mat = m;
            d.volume = Mathf.Round(size * size * (m == Mat.Tierra ? 80f : 10f)) / 10f;
            var dir = Random.insideUnitCircle.normalized * Random.Range(2f, 6f);
            d.Launch(gm.terrain, new Vector3(dir.x, Random.Range(5f, 10f), dir.y));
        }
        for (int i = Obstacle.All.Count - 1; i >= 0; i--)
        {
            var o = Obstacle.All[i];
            if (o.fellable && Vector3.Distance(o.transform.position, p) < 5f) o.gameObject.SetActive(false);
        }
        gm.Progress(Goal.Blast, Mat.Tierra, 1);
        var me = gm.OperatorPosition;
        if (Vector3.Distance(me, p) < (gm.OnFoot ? 5.5f : 3.5f)) gm.GameOver("La explosión te alcanzó.");
    }

    public void Clear()
    {
        foreach (var h in holes) { Destroy(h.go); if (h.charge != null) Destroy(h.charge); }
        holes.Clear();
    }
}

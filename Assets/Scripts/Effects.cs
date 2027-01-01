using UnityEngine;

// Partículas creadas por código: polvo, humo y explosiones.
public class Effects : MonoBehaviour
{
    public static Effects I;
    ParticleSystem ps;

    public void Init(Material mat)
    {
        I = this;
        var go = new GameObject("Particles");
        go.transform.SetParent(transform, false);
        ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = false;
        main.maxParticles = 600;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.enabled = false;
        var shape = ps.shape;
        shape.enabled = false;
        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                  new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
        fade.color = new ParticleSystem.MinMaxGradient(g);
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
    }

    void Emit(Vector3 p, Vector3 v, Color c, float size, float life)
    {
        var e = new ParticleSystem.EmitParams();
        e.position = p;
        e.velocity = v;
        e.startColor = c;
        e.startSize = size;
        e.startLifetime = life;
        ps.Emit(e, 1);
    }

    public void Dust(Vector3 p, Color c, int n)
    {
        for (int i = 0; i < n; i++)
            Emit(p + Random.insideUnitSphere, Random.insideUnitSphere + Vector3.up, c, Random.Range(0.5f, 1.4f), Random.Range(0.6f, 1.3f));
    }

    public void Explosion(Vector3 p, Color debris)
    {
        for (int i = 0; i < 40; i++)
            Emit(p, Random.insideUnitSphere * 9f + Vector3.up * 4f, Color.Lerp(new Color(1f, 0.85f, 0.2f), new Color(1f, 0.3f, 0.05f), Random.value), Random.Range(0.4f, 1.2f), Random.Range(0.25f, 0.6f));
        for (int i = 0; i < 60; i++)
            Emit(p + Random.insideUnitSphere * 2f, Random.insideUnitSphere * 3f + Vector3.up * 3f, Color.Lerp(debris, new Color(0.3f, 0.28f, 0.28f), Random.value), Random.Range(1.5f, 3.5f), Random.Range(1f, 2.5f));
    }
}

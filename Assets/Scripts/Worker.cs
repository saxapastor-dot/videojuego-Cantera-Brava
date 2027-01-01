using UnityEngine;

// El operario a pie: camina, taladra y coloca dinamita.
public class Worker : MonoBehaviour
{
    Transform legL, legR, armL, armR;
    float phase;

    public void Init()
    {
        legL = transform.Find("LegL"); legR = transform.Find("LegR");
        armL = transform.Find("ArmL"); armR = transform.Find("ArmR");
    }

    public void Walk(Vector3 dir, float dt, bool drilling)
    {
        var t = GameManager.I.terrain;
        var p = transform.position;
        if (dir.sqrMagnitude > 0.02f && !drilling)
        {
            var next = p + Vector3.ClampMagnitude(dir, 1f) * 5f * dt;
            float deck;
            bool onDeck = GameManager.I.bridges.Deck(next.x, next.z, out deck);
            if (next.x > 2 && next.z > 2 && next.x < Landscape.Size - 2 && next.z < Landscape.Size - 2 &&
                (onDeck || t.HeightAt(next.x, next.z) > Landscape.Water - 0.6f)) p = next;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 12f * dt);
            phase += dt * 9f;
        }
        else phase = 0;
        float d;
        p.y = GameManager.I.bridges.Deck(p.x, p.z, out d) ? d : t.HeightAt(p.x, p.z);
        transform.position = p;
        float s = Mathf.Sin(phase) * 35f;
        if (legL != null) legL.localRotation = Quaternion.Euler(s, 0, 0);
        if (legR != null) legR.localRotation = Quaternion.Euler(-s, 0, 0);
        float shake = drilling ? Mathf.Sin(Time.time * 55f) * 6f : 0;
        if (armL != null) armL.localRotation = Quaternion.Euler(drilling ? -65f + shake : -s * 0.7f, 0, 0);
        if (armR != null) armR.localRotation = Quaternion.Euler(drilling ? -65f - shake : s * 0.7f, 0, 0);
    }
}

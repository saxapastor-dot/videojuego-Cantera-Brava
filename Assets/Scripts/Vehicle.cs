using UnityEngine;

// Conducción cinemática sobre el mapa de alturas + herramienta de cada máquina.
public class Vehicle : MonoBehaviour
{
    public int index;
    public VehicleDef def;
    public float[] cargo = new float[4];
    public float bladeDirt;
    public float yaw, speed;

    Transform tool, boom, turret, bed;
    Transform[] wheels;
    float toolAnim, digFloor;
    bool digging;

    public float Load { get { return cargo[0] + cargo[1] + cargo[2] + cargo[3] + bladeDirt; } }
    public float Capacity { get { return def.capacity * (1f + 0.25f * GameManager.I.Data.tool[index]); } }

    public void Init(int i)
    {
        index = i;
        def = GameData.Vehicles[i];
        tool = transform.Find("Tool");
        turret = transform.Find("Turret");
        boom = transform.Find("Turret/Boom");
        bed = transform.Find("Bed");
        var list = new System.Collections.Generic.List<Transform>();
        foreach (Transform c in transform) if (c.name.StartsWith("Wheel")) list.Add(c);
        wheels = list.ToArray();
        yaw = transform.eulerAngles.y;
    }

    Vector3 Forward { get { return Quaternion.Euler(0, yaw, 0) * Vector3.forward; } }

    float Ground(Vector3 p)
    {
        float deck;
        if (GameManager.I.bridges.Deck(p.x, p.z, out deck) && transform.position.y > deck - 1f) return deck;
        return GameManager.I.terrain.HeightAt(p.x, p.z);
    }

    bool Blocked(Vector3 next, Vector3 move)
    {
        if (next.x < 3 || next.z < 3 || next.x > Landscape.Size - 3 || next.z > Landscape.Size - 3) return true;
        var dir = move.normalized;
        var nose = next + dir * 2.2f;
        float here = Ground(next), ahead = Ground(nose);
        if (ahead < Landscape.Water - 0.9f) { GameManager.I.Toast("Demasiada profundidad: construye un puente"); return true; }
        float climb = 1.1f + def.grip * 0.008f + GameManager.I.Data.grip[index] * 0.15f;
        if (ahead - here > climb) return true;
        foreach (var o in Obstacle.All)
        {
            var d = o.transform.position - nose;
            d.y = 0;
            if (d.magnitude < o.radius + 0.9f)
            {
                if (o.fellable && def.kind == VehicleKind.Topadora)
                {
                    Effects.I.Dust(o.transform.position + Vector3.up, new Color(0.55f, 0.38f, 0.2f, 0.9f), 16);
                    o.gameObject.SetActive(false);
                    return false;
                }
                if (Vector3.Dot(o.transform.position - next, dir) > 0) return true;
            }
        }
        return false;
    }

    public void Drive(float throttle, float steer, float dt)
    {
        var data = GameManager.I.Data;
        var terrain = GameManager.I.terrain;
        float max = def.speed * (1f + 0.08f * data.engine[index]);
        if (terrain.IsRoad(transform.position)) max *= 1.4f;
        float fill = def.capacity > 0 ? Mathf.Clamp01(Load / Capacity) : 0;
        max *= 1f - fill * 0.25f * (1f - Mathf.Clamp01(def.power / 100f));
        float accel = def.power * (1f + 0.15f * data.engine[index]) / 12f;
        speed = Mathf.MoveTowards(speed, throttle * max * (throttle < 0 ? 0.6f : 1f), accel * dt);
        yaw += steer * 70f * dt * (speed < -0.1f ? -1f : 1f);

        var pos = transform.position;
        var move = Forward * speed * dt;
        if (move.sqrMagnitude > 0.000001f)
        {
            if (Blocked(pos + move, move)) speed = 0;
            else pos += move;
        }

        // Inclinación según cuatro puntos de apoyo
        var f = Forward;
        var r = new Vector3(f.z, 0, -f.x);
        float hf = Ground(pos + f * 1.8f), hb = Ground(pos - f * 1.8f);
        float hr = Ground(pos + r * 1.2f), hl = Ground(pos - r * 1.2f);
        float target = (hf + hb + hr + hl) * 0.25f;
        pos.y = Mathf.Lerp(pos.y, target, 10f * dt);
        var up = Vector3.Cross(f * 3.6f + Vector3.up * (hf - hb), r * 2.4f + Vector3.up * (hr - hl)).normalized;
        if (up.y < 0) up = -up;
        transform.position = pos;
        var rot = Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, yaw, 0);
        transform.rotation = Quaternion.Slerp(transform.rotation, rot, 8f * dt);

        foreach (var w in wheels) w.Rotate(speed * dt * 70f, 0, 0, Space.Self);
        if (Mathf.Abs(speed) > 1.5f && Random.value < dt * 10f)
            Effects.I.Dust(pos - f * 2.4f, new Color(0.65f, 0.48f, 0.3f, 0.6f), 1);
        Collect();
    }

    // Recoge rocas y montones con el frontal de la máquina.
    void Collect()
    {
        if (def.capacity <= 0 || def.kind == VehicleKind.Topadora) return;
        var mouth = transform.position + Forward * 2.6f;
        for (int i = Debris.All.Count - 1; i >= 0; i--)
        {
            var d = Debris.All[i];
            var delta = d.transform.position - mouth;
            delta.y = 0;
            if (delta.magnitude > 2.4f || Load + d.volume > Capacity) continue;
            cargo[(int)d.mat] += d.volume;
            Sfx.I.Play(Sfx.I.click, 0.7f);
            Effects.I.Dust(d.transform.position, new Color(0.7f, 0.65f, 0.55f, 0.7f), 4);
            d.gameObject.SetActive(false);
            Destroy(d.gameObject);
        }
    }

    // Acción mantenida: cavar / empujar.
    public void Work(bool held, float dt)
    {
        var terrain = GameManager.I.terrain;
        var front = transform.position + Forward * 3.4f;
        if (held && !digging) digFloor = transform.position.y - (def.kind == VehicleKind.Excavadora ? 2.5f : 0.25f);
        digging = held;

        bool canDig = def.kind == VehicleKind.Topadora || def.kind == VehicleKind.Excavadora || def.kind == VehicleKind.Cargadora;
        if (held && canDig)
        {
            float power = 1f + 0.3f * GameManager.I.Data.tool[index];
            if (def.kind == VehicleKind.Cargadora) power *= 0.5f;
            float v = Load < Capacity ? terrain.Dig(front, 2f, digFloor, dt * power * 0.9f) : 0;
            if (v > 0)
            {
                bladeDirt += v;
                GameManager.I.Progress(Goal.Dig, Mat.Tierra, v);
                if (Random.value < dt * 12f) Effects.I.Dust(front, new Color(0.6f, 0.4f, 0.22f, 0.9f), 3);
            }
            else if (terrain.IsRock(front)) GameManager.I.Toast("Es roca: usa el taladro y la dinamita");
        }
        // La topadora deja la tierra al levantar la pala
        if (!held && bladeDirt > 0.01f && def.kind == VehicleKind.Topadora)
        {
            terrain.Deposit(transform.position + Forward * 5f, 3f, bladeDirt);
            bladeDirt = 0;
        }

        toolAnim = Mathf.MoveTowards(toolAnim, held ? 1f : 0f, dt * 2.5f);
        if (def.kind == VehicleKind.Topadora && tool != null) tool.localPosition = new Vector3(0, 0.25f - toolAnim * 0.3f, 0);
        if (def.kind == VehicleKind.Cargadora && tool != null) tool.localRotation = Quaternion.Euler(Load > 0 && !held ? -14f : toolAnim * 12f, 0, 0);
        if (boom != null) boom.localRotation = Quaternion.Euler(toolAnim * 22f + (held ? Mathf.Sin(Time.time * 4f) * 8f : 0), 0, 0);
        if (turret != null && !held) turret.localRotation = Quaternion.Slerp(turret.localRotation, Quaternion.identity, dt * 3f);
    }

    // Vuelca la carga: en la trituradora se cobra; en otro sitio la tierra vuelve al suelo.
    public void Unload(Crusher[] crushers)
    {
        if (bed != null) { bed.localRotation = Quaternion.Euler(-35f, 0, 0); Invoke("BedDown", 1.2f); }
        foreach (var c in crushers)
        {
            if (Vector3.Distance(c.transform.position, transform.position) > c.radius) continue;
            bool any = false;
            for (int m = 0; m < 4; m++)
            {
                float v = cargo[m] + (m == 0 ? bladeDirt : 0);
                if (v <= 0.01f || !c.Accepts((Mat)m)) continue;
                c.Feed((Mat)m, v);
                GameManager.I.Progress(Goal.Deliver, (Mat)m, v);
                cargo[m] = 0;
                if (m == 0) bladeDirt = 0;
                any = true;
            }
            if (!any) GameManager.I.Toast(c.gold ? "Aquí solo se lava oro" : "El oro va a la lavadora dorada");
            else Sfx.I.Play(Sfx.I.build, 1f);
            return;
        }
        if (cargo[0] + bladeDirt > 0)
        {
            GameManager.I.terrain.Deposit(transform.position - Forward * 4f, 2.5f, cargo[0] + bladeDirt);
            cargo[0] = 0;
            bladeDirt = 0;
        }
        else GameManager.I.Toast("Acércate a una trituradora para descargar");
    }

    void BedDown() { if (bed != null) bed.localRotation = Quaternion.identity; }

    public int Pave()
    {
        float radius = def.kind == VehicleKind.Rodillo ? 3.2f : 2.2f;
        var p = transform.position + Forward * 2f;
        return GameManager.I.terrain.Pave(p, radius, transform.position.y);
    }
}

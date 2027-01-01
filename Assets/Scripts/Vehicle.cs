using UnityEngine;

// Conducción cinemática sobre el mapa de alturas + herramienta de cada máquina.
public class Vehicle : MonoBehaviour
{
    public int index;
    public VehicleDef def;
    public float[] cargo = new float[4];
    public float bladeDirt;
    public float yaw, speed;

    Transform tool, boom, turret, bed, heap;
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
        foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == "Load") heap = t;
        if (heap != null) heap.gameObject.SetActive(false);
        var list = new System.Collections.Generic.List<Transform>();
        foreach (Transform c in transform) if (c.name.StartsWith("Wheel")) list.Add(c);
        wheels = list.ToArray();
        yaw = transform.eulerAngles.y;
    }

    Vector3 Forward { get { return Quaternion.Euler(0, yaw, 0) * Vector3.forward; } }

    float Ground(Vector3 p) { return GameManager.I.terrain.HeightAt(p.x, p.z); }

    bool Blocked(Vector3 next, Vector3 move)
    {
        if (next.x < 3 || next.z < 3 || next.x > Landscape.Size - 3 || next.z > Landscape.Size - 3) return true;
        var dir = move.normalized;
        var nose = next + dir * 2.2f;
        float here = Ground(next), ahead = Ground(nose);
        // En el cauce hace falta tierra casi hasta la superficie; fuera solo frenan los cráteres hondos
        float limit = Mathf.Abs(nose.z - Landscape.RiverZ(nose.x)) < 9f ? Landscape.Water - 0.1f : -2.6f;
        if (ahead < limit && ahead < here + 0.05f) { GameManager.I.Toast("Demasiado hondo: rellena con paladas de tierra"); return true; }
        float climb = 1.25f + def.grip * 0.008f + GameManager.I.Data.grip[index] * 0.15f;
        if (ahead - here > climb) return true;
        foreach (var o in Obstacle.All)
        {
            var d = o.transform.position - nose;
            d.y = 0;
            if (d.magnitude < o.radius + 0.9f)
            {
                if (o.fellable && (def.kind == VehicleKind.Topadora || def.kind == VehicleKind.Cargadora || def.kind == VehicleKind.Excavadora))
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
        // Sobre un paso estrecho los laterales pueden asomar al agua: no hunden la máquina
        float mid = Ground(pos);
        hf = Mathf.Max(hf, mid - 0.7f); hb = Mathf.Max(hb, mid - 0.7f);
        hr = Mathf.Max(hr, mid - 0.4f); hl = Mathf.Max(hl, mid - 0.4f);
        float target = Mathf.Max(mid, (hf + hb + hr + hl) * 0.25f);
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

    public bool CanDig { get { return def.kind == VehicleKind.Topadora || def.kind == VehicleKind.Excavadora || def.kind == VehicleKind.Cargadora; } }
    float dumpPause;

    // Palanca: abajo (-1) arranca tierra, arriba (+1) la coloca o la entrega.
    public void Work(float lever, float dt, Crusher[] crushers)
    {
        var terrain = GameManager.I.terrain;
        bool dig = lever < -0.15f && CanDig;
        bool dump = lever > 0.15f;
        float power = 1f + 0.3f * GameManager.I.Data.tool[index];
        var front = transform.position + Forward * (def.kind == VehicleKind.Excavadora ? 4.6f : 3.6f);

        if (dig)
        {
            float depth = -lever * (def.kind == VehicleKind.Excavadora ? 3.2f : 1.5f);
            if (!digging) digFloor = transform.position.y - depth;
            float floor = Mathf.Min(digFloor, transform.position.y - depth * 0.6f);
            // Tope de profundidad: el hoyo nunca deja atrapada a la máquina
            floor = Mathf.Max(floor, def.kind == VehicleKind.Excavadora ? -2.4f : -1.0f);
            float room = Capacity - Load;
            if (room > 0.05f)
            {
                float v = terrain.Dig(front, def.kind == VehicleKind.Excavadora ? 2.8f : 3.2f, floor, dt * power * 3f * -lever);
                if (v > 0)
                {
                    bladeDirt += Mathf.Min(v, room);
                    GameManager.I.Progress(Goal.Dig, Mat.Tierra, v);
                    if (Random.value < dt * 20f) Effects.I.Dust(front, new Color(0.55f, 0.37f, 0.22f, 0.9f), 4);
                }
                else if (terrain.IsRock(front)) GameManager.I.Toast("Es roca: usa el taladro y la dinamita");
            }
            else GameManager.I.Toast("Carga llena: sube la palanca para soltar");
        }
        digging = dig;

        dumpPause -= dt;
        if (dump && Load > 0.01f && dumpPause <= 0) Dump(lever * 45f * dt, crushers);

        toolAnim = Mathf.MoveTowards(toolAnim, lever, dt * 2.5f);
        float down = Mathf.Max(0, -toolAnim), up = Mathf.Max(0, toolAnim);
        if (def.kind == VehicleKind.Topadora && tool != null) tool.localPosition = new Vector3(0, 0.25f - down * 0.35f + up * 0.7f, 0);
        if (def.kind == VehicleKind.Cargadora && tool != null) tool.localRotation = Quaternion.Euler(down * 11f - up * 26f, 0, 0);
        if (boom != null) boom.localRotation = Quaternion.Euler(down * 20f - up * 16f + (dig ? Mathf.Sin(Time.time * 5f) * 7f : 0), 0, 0);
        if (bed != null) bed.localRotation = Quaternion.Slerp(bed.localRotation, Quaternion.Euler(dump && Load > 0 ? -38f : 0, 0, 0), dt * 4f);
        if (heap != null)
        {
            float fill = Capacity > 0 ? Mathf.Clamp01(Load / Capacity) : 0;
            heap.gameObject.SetActive(fill > 0.02f);
            heap.localScale = Vector3.one * (0.35f + 0.65f * fill);
        }
    }

    void Dump(float amount, Crusher[] crushers)
    {
        // 1) Trituradora cercana: se vende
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
            if (any) Sfx.I.Play(Sfx.I.build, 1f);
            else GameManager.I.Toast(c.gold ? "Aquí solo se lava oro" : "El oro va a la lavadora dorada");
            dumpPause = 1f;
            return;
        }

        float dirt = bladeDirt + cargo[0];
        if (dirt <= 0.01f) { GameManager.I.Toast("Las piedras se descargan en la trituradora"); dumpPause = 2f; return; }
        amount = Mathf.Min(amount, dirt);

        // 2) Un volquete delante: se carga
        var mouth = transform.position + Forward * 4.5f;
        var truck = GameManager.I.TruckNear(mouth, this);
        float placed;
        if (truck != null && truck.Load < truck.Capacity)
        {
            placed = Mathf.Min(amount, truck.Capacity - truck.Load);
            truck.bladeDirt += placed;
        }
        else
        {
            // 3) Al suelo (o al río, para hacer un paso)
            float cap = Mathf.Max(transform.position.y + 0.35f, 0.1f);
            var spot = def.kind == VehicleKind.Volquete ? transform.position - Forward * 5f : mouth;
            placed = GameManager.I.terrain.Deposit(spot, 3.2f, amount, cap);
            if (placed <= 0.001f) { GameManager.I.Toast("Aquí ya está lleno: avanza un poco"); dumpPause = 0.6f; return; }
            if (Random.value < 0.25f) Effects.I.Dust(spot + Vector3.up, new Color(0.55f, 0.37f, 0.22f, 0.9f), 3);
        }
        float fromBlade = Mathf.Min(bladeDirt, placed);
        bladeDirt -= fromBlade;
        cargo[0] = Mathf.Max(0, cargo[0] - (placed - fromBlade));
    }

    public int Pave()
    {
        float radius = def.kind == VehicleKind.Rodillo ? 3.2f : 2.2f;
        var p = transform.position + Forward * 2f;
        return GameManager.I.terrain.Pave(p, radius, transform.position.y);
    }
}

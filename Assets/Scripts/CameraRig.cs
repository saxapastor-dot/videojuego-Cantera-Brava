using UnityEngine;

// Cámara de seguimiento en tercera persona, con órbita táctil, zoom y sacudida.
public class CameraRig : MonoBehaviour
{
    public Transform target;
    public bool showroom;
    public float orbit, pitch = 33f, distance = 16f;
    float shake, followYaw;

    public float Yaw { get { return transform.eulerAngles.y; } }

    public void Shake(float s) { shake = s; }

    public void Look(Vector2 delta)
    {
        orbit += delta.x * 0.18f * Settings.Sensitivity;
        pitch = Mathf.Clamp(pitch - delta.y * 0.12f * Settings.Sensitivity, 14f, 65f);
    }

    public void Zoom(float delta) { distance = Mathf.Clamp(distance - delta * 0.02f, 8f, 26f); }

    void LateUpdate()
    {
        if (target == null) return;
        float yaw, p = pitch, dist = distance;
        Vector3 focus = target.position + Vector3.up * 1.8f;
        if (showroom)
        {
            yaw = 215f + orbit; p = 15f; dist = 13f;
        }
        else
        {
            var v = target.GetComponent<Vehicle>();
            if (v != null) followYaw = Mathf.LerpAngle(followYaw, v.yaw, Time.deltaTime * 2.5f);
            yaw = followYaw + orbit;
        }
        var rot = Quaternion.Euler(p, yaw, 0);
        var pos = focus - rot * Vector3.forward * dist;
        var gm = GameManager.I;
        if (gm != null && gm.terrain != null) pos.y = Mathf.Max(pos.y, gm.terrain.HeightAt(pos.x, pos.z) + 1.5f);
        transform.position = Vector3.Lerp(transform.position, pos, 1f - Mathf.Exp(-8f * Time.deltaTime));
        var look = focus - transform.position;
        // En el menú, la máquina queda a la derecha del centro para dejar sitio a los paneles
        if (showroom) look -= transform.right * 1.5f;
        transform.rotation = Quaternion.LookRotation(look);
        if (shake > 0)
        {
            transform.position += Random.insideUnitSphere * shake;
            shake = Mathf.MoveTowards(shake, 0, Time.deltaTime * 1.5f);
        }
    }
}

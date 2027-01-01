using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class Joystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public RectTransform knob;
    public Vector2 Value;
    const float Radius = 90f;

    public void OnPointerDown(PointerEventData e) { OnDrag(e); }

    public void OnDrag(PointerEventData e)
    {
        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, e.pressEventCamera, out local);
        var rect = ((RectTransform)transform).rect;
        local -= rect.center;
        Value = Vector2.ClampMagnitude(local / Radius, 1f);
        knob.anchoredPosition = Value * Radius;
    }

    public void OnPointerUp(PointerEventData e) { Value = Vector2.zero; knob.anchoredPosition = Vector2.zero; }
    void OnDisable() { Value = Vector2.zero; if (knob != null) knob.anchoredPosition = Vector2.zero; }
}

// Palanca vertical: se queda donde la dejas; cerca del centro vuelve a punto muerto.
public class Lever : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public RectTransform handle;
    public float travel = 120f;
    public float Value;

    public void OnPointerDown(PointerEventData e) { OnDrag(e); }

    public void OnDrag(PointerEventData e)
    {
        var r = (RectTransform)transform;
        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(r, e.position, e.pressEventCamera, out local);
        Set(Mathf.Clamp((local.y - r.rect.center.y) / travel, -1f, 1f));
    }

    public void OnPointerUp(PointerEventData e) { if (Mathf.Abs(Value) < 0.25f) Set(0); }

    public void Set(float v)
    {
        Value = v;
        handle.anchoredPosition = new Vector2(0, v * travel);
    }
}

public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public bool Held;
    public void OnPointerDown(PointerEventData e) { Held = true; }
    public void OnPointerUp(PointerEventData e) { Held = false; }
    void OnDisable() { Held = false; }
}

// Zona de fondo: un dedo gira la cámara, dos dedos hacen zoom.
public class LookPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    readonly Dictionary<int, Vector2> fingers = new Dictionary<int, Vector2>();

    public void OnPointerDown(PointerEventData e) { fingers[e.pointerId] = e.position; }
    public void OnPointerUp(PointerEventData e) { fingers.Remove(e.pointerId); }
    void OnDisable() { fingers.Clear(); }

    public void OnDrag(PointerEventData e)
    {
        var rig = GameManager.I.cameraRig;
        if (fingers.Count >= 2)
        {
            foreach (var f in fingers)
                if (f.Key != e.pointerId)
                {
                    rig.Zoom(Vector2.Distance(e.position, f.Value) - Vector2.Distance(e.position - e.delta, f.Value));
                    break;
                }
        }
        else rig.Look(e.delta);
        fingers[e.pointerId] = e.position;
    }
}

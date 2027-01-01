using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Piezas de interfaz creadas por código: paneles con relieve, botones e iconos dibujados.
public static class UIKit
{
    public static readonly Color Slate = new Color(0.07f, 0.09f, 0.13f, 0.86f);
    public static readonly Color Slate2 = new Color(0.17f, 0.22f, 0.30f, 0.97f);
    public static readonly Color Amber = new Color(1f, 0.72f, 0.10f, 1f);
    public static readonly Color Coral = new Color(0.93f, 0.34f, 0.25f, 1f);
    public static readonly Color Mint = new Color(0.24f, 0.74f, 0.47f, 1f);
    public static readonly Color Ice = new Color(0.96f, 0.97f, 1f, 1f);
    public static readonly Color Muted = new Color(0.66f, 0.72f, 0.80f, 1f);
    public static readonly Color Ink = new Color(0.08f, 0.09f, 0.11f, 1f);

    public static Font Font;
    static Sprite round, circle;
    static readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();

    delegate float Shape(float x, float y);   // distancia con signo: negativa dentro

    static Sprite Draw(int size, float border, Shape shape)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(0.5f - shape(x + 0.5f, y + 0.5f))));
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.one * border);
    }

    static float Circ(float x, float y, float cx, float cy, float r) { return Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r; }
    static float Box(float x, float y, float cx, float cy, float w, float h) { return Mathf.Max(Mathf.Abs(x - cx) - w * 0.5f, Mathf.Abs(y - cy) - h * 0.5f); }
    static float U(float a, float b) { return Mathf.Min(a, b); }

    public static Sprite Round { get { if (round == null) round = Draw(48, 18, (x, y) => Circ(x, y, Mathf.Clamp(x, 16, 32), Mathf.Clamp(y, 16, 32), 16)); return round; } }
    public static Sprite Circle { get { if (circle == null) circle = Draw(128, 0, (x, y) => Circ(x, y, 64, 64, 63)); return circle; } }

    // Iconos en una rejilla de 96 px
    public static Sprite Icon(string name)
    {
        Sprite s;
        if (icons.TryGetValue(name, out s)) return s;
        Shape f;
        switch (name)
        {
            case "pause": f = (x, y) => U(Box(x, y, 32, 48, 18, 60), Box(x, y, 64, 48, 18, 60)); break;
            case "back": f = (x, y) => U(Mathf.Max(Mathf.Abs(y - 48) - (x - 10) * 0.8f, x - 46), Box(x, y, 62, 48, 40, 18)); break;
            case "gear": f = (x, y) =>
                {
                    float a = Mathf.Atan2(y - 48, x - 48);
                    float r = Mathf.Cos(a * 8) > 0.25f ? 40 : 30;
                    return Mathf.Max(Circ(x, y, 48, 48, r), -Circ(x, y, 48, 48, 13));
                }; break;
            case "swap": f = (x, y) => U(
                    U(Box(x, y, 42, 64, 56, 13), Mathf.Max(Mathf.Abs(y - 64) - (86 - x) * 0.85f, 62 - x)),
                    U(Box(x, y, 54, 32, 56, 13), Mathf.Max(Mathf.Abs(y - 32) - (x - 10) * 0.85f, x - 34))); break;
            case "exit": f = (x, y) => U(Circ(x, y, 48, 74, 13), U(Box(x, y, 48, 43, 26, 38), U(Box(x, y, 40, 16, 11, 24), Box(x, y, 57, 16, 11, 24)))); break;
            case "truck": f = (x, y) => U(Box(x, y, 36, 52, 52, 36), U(Box(x, y, 74, 46, 24, 24), U(Circ(x, y, 26, 28, 12), Circ(x, y, 70, 28, 12)))); break;
            case "road": f = (x, y) => Mathf.Max(
                    Mathf.Max(Mathf.Abs(x - 48) - (40 - (y - 10) * 0.3f), Mathf.Abs(y - 48) - 38),
                    -U(Box(x, y, 48, 22, 7, 14), U(Box(x, y, 48, 48, 6, 13), Box(x, y, 48, 72, 5, 11)))); break;
            case "up": f = (x, y) => U(Mathf.Max(Mathf.Abs(x - 48) - (86 - y) * 0.9f, 46 - y), Box(x, y, 48, 30, 22, 36)); break;
            case "down": f = (x, y) => U(Mathf.Max(Mathf.Abs(x - 48) - (y - 10) * 0.9f, y - 50), Box(x, y, 48, 66, 22, 36)); break;
            default: f = (x, y) => Circ(x, y, 48, 48, 34); break;
        }
        s = Draw(96, 0, f);
        icons[name] = s;
        return s;
    }

    public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = r.pivot = anchor;
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        return r;
    }

    public static RectTransform Stretch(Transform parent, string name)
    {
        var r = Rect(parent, name, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        return r;
    }

    public static Image Img(Transform parent, Sprite sprite, Color color, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var img = Rect(parent, "Img", anchor, pos, size).gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        if (sprite == Round) img.type = Image.Type.Sliced;
        img.raycastTarget = false;
        return img;
    }

    public static Image Panel(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
    {
        var img = Img(parent, Round, color, anchor, pos, size);
        img.raycastTarget = true;
        var shadow = img.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0, 0, 0, 0.35f);
        shadow.effectDistance = new Vector2(0, -6);
        return img;
    }

    public static Text Label(Transform parent, string text, int size, Color color, Vector2 anchor, Vector2 pos, Vector2 box, TextAnchor align)
    {
        if (Font == null) Font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var t = Rect(parent, "Text", anchor, pos, box).gameObject.AddComponent<Text>();
        t.font = Font;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.text = text;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    static Button Make(Image img, UnityAction click)
    {
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.onClick.AddListener(() => Sfx.I.Play(Sfx.I.click, 0.8f));
        if (click != null) b.onClick.AddListener(click);
        return b;
    }

    public static Button Button(Transform parent, string text, Color color, Vector2 anchor, Vector2 pos, Vector2 size, UnityAction click)
    {
        var img = Panel(parent, anchor, pos, size, color);
        var b = Make(img, click);
        bool light = color == Amber;
        Label(img.transform, text, size.y >= 90 ? 36 : 28, light ? Ink : Ice, new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(10, 4), TextAnchor.MiddleCenter);
        return b;
    }

    // Botón redondo con icono y, opcionalmente, un texto pequeño debajo
    public static Button IconButton(Transform parent, string icon, string caption, Color color, Vector2 anchor, Vector2 pos, float size, UnityAction click)
    {
        var img = Panel(parent, anchor, pos, new Vector2(size, size), color);
        var b = Make(img, click);
        bool small = string.IsNullOrEmpty(caption);
        Img(img.transform, Icon(icon), color == Amber ? Ink : Ice, new Vector2(0.5f, 0.5f), new Vector2(0, small ? 0 : 9), Vector2.one * size * (small ? 0.56f : 0.48f));
        if (!small) Label(img.transform, caption, 19, color == Amber ? Ink : Muted, new Vector2(0.5f, 0), new Vector2(0, 3), new Vector2(size, 24), TextAnchor.MiddleCenter);
        return b;
    }

    public static void Bar(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, float value, Color color)
    {
        var back = Img(parent, Round, new Color(0, 0, 0, 0.5f), anchor, pos, size);
        Img(back.transform, Round, color, new Vector2(0, 0.5f), Vector2.zero, new Vector2(Mathf.Max(size.y, size.x * Mathf.Clamp01(value)), size.y));
    }
}

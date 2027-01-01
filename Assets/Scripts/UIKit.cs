using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Piezas de interfaz creadas por código: placas de pizarra redondeadas con acentos coral y menta.
public static class UIKit
{
    public static readonly Color Slate = new Color(0.08f, 0.12f, 0.18f, 0.93f);
    public static readonly Color Slate2 = new Color(0.16f, 0.22f, 0.31f, 0.96f);
    public static readonly Color Coral = new Color(0.94f, 0.36f, 0.30f, 1f);
    public static readonly Color Mint = new Color(0.25f, 0.80f, 0.62f, 1f);
    public static readonly Color Ice = new Color(0.93f, 0.96f, 1f, 1f);
    public static readonly Color Muted = new Color(0.62f, 0.69f, 0.78f, 1f);

    static Sprite round, circle;
    static Font font;

    static Sprite MakeSprite(int size, float radius, float border)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(radius - d + 0.5f)));
            }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.one * border);
    }

    public static Sprite Round { get { if (round == null) round = MakeSprite(48, 16, 18); return round; } }
    public static Sprite Circle { get { if (circle == null) circle = MakeSprite(128, 64, 0); return circle; } }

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

    public static Image Panel(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
    {
        var img = Rect(parent, "Panel", anchor, pos, size).gameObject.AddComponent<Image>();
        img.sprite = Round;
        img.type = Image.Type.Sliced;
        img.color = color;
        return img;
    }

    public static Text Label(Transform parent, string text, int size, Color color, Vector2 anchor, Vector2 pos, Vector2 box, TextAnchor align)
    {
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var t = Rect(parent, "Text", anchor, pos, box).gameObject.AddComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.fontStyle = FontStyle.Bold;
        t.color = color;
        t.alignment = align;
        t.text = text;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    public static Button Button(Transform parent, string text, Color color, Vector2 anchor, Vector2 pos, Vector2 size, UnityAction click)
    {
        var img = Panel(parent, anchor, pos, size, color);
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.onClick.AddListener(() => Sfx.I.Play(Sfx.I.click, 0.8f));
        if (click != null) b.onClick.AddListener(click);
        Label(img.transform, text, size.y > 80 ? 30 : 24, Ice, new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(12, 8), TextAnchor.MiddleCenter);
        return b;
    }

    public static void Bar(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, float value, Color color)
    {
        var back = Panel(parent, anchor, pos, size, new Color(0, 0, 0, 0.45f));
        Panel(back.transform, new Vector2(0, 0.5f), Vector2.zero, new Vector2(Mathf.Max(size.y, size.x * Mathf.Clamp01(value)), size.y), color);
    }
}

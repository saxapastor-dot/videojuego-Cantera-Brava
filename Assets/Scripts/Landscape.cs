using UnityEngine;

// Forma base del valle (determinista): la usan el juego y el constructor de escena.
public static class Landscape
{
    public const int Size = 128;            // metros por lado (1 celda = 1 m)
    public const float Water = -0.7f;
    public static readonly Vector3 Yard = new Vector3(34f, 0f, 30f);
    public static readonly Vector3 CrusherStone = new Vector3(48f, 0f, 42f);
    public static readonly Vector3 CrusherGold = new Vector3(20f, 0f, 46f);

    public static float RiverZ(float x) { return 66f + Mathf.Sin(x * 0.065f) * 7f + Mathf.Sin(x * 0.021f + 2f) * 4f; }

    static float Mountain(float x, float z, float cx, float cz, float r, float h)
    {
        float d = Vector2.Distance(new Vector2(x, z), new Vector2(cx, cz)) / r;
        if (d >= 1f) return 0f;
        float k = 1f - d;
        return h * k * k * (3f - 2f * k) + Mathf.PerlinNoise(x * 0.17f, z * 0.17f) * 2.5f * k;
    }

    public static float Mountains(float x, float z)
    {
        float m = Mountain(x, z, 92, 28, 30, 14);
        m = Mathf.Max(m, Mountain(x, z, 36, 104, 30, 16));
        m = Mathf.Max(m, Mountain(x, z, 104, 100, 28, 19));
        return m;
    }

    public static float Height(float x, float z)
    {
        float h = (Mathf.PerlinNoise(x * 0.045f + 3.1f, z * 0.045f + 7.7f) - 0.4f) * 2.4f;
        float yard = Mathf.Clamp01((Vector2.Distance(new Vector2(x, z), new Vector2(34, 38)) - 18f) / 10f);
        h = Mathf.Lerp(0f, h, yard) + Mountains(x, z);
        float river = Mathf.Abs(z - RiverZ(x));
        if (river < 9f) h = Mathf.Lerp(-3.2f, h, Mathf.SmoothStep(0f, 1f, (river - 3f) / 6f));
        float edge = Mathf.Min(Mathf.Min(x, z), Mathf.Min(Size - x, Size - z));
        if (edge < 7f && river > 9f) h += (7f - edge) * 1.2f;
        return h;
    }

    // Altura a partir de la cual hacia abajo hay roca maciza.
    public static float RockLine(float x, float z)
    {
        float baseH = Height(x, z);
        return Mountains(x, z) > 2.5f ? baseH - 0.02f : baseH - 4f;
    }

    public static Mat Vein(float x, float z)
    {
        if (z > RiverZ(x) && Mathf.PerlinNoise(x * 0.11f + 40f, z * 0.11f + 9f) > 0.64f) return Mat.Oro;
        if (Mathf.PerlinNoise(x * 0.09f + 11f, z * 0.09f + 23f) > 0.6f) return Mat.Carbon;
        return Mat.Piedra;
    }
}

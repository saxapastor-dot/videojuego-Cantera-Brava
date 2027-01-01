using System;
using System.IO;
using UnityEngine;

// Terreno deformable: mapa de alturas por bloques, con color por vértice y sombreado plano.
public class TerrainSystem : MonoBehaviour
{
    const int N = Landscape.Size + 1;
    const int Chunk = 16;
    const int Chunks = Landscape.Size / Chunk;

    readonly float[] h = new float[N * N];
    readonly float[] rock = new float[N * N];
    readonly byte[] road = new byte[N * N];
    readonly byte[] vein = new byte[N * N];
    readonly Mesh[] meshes = new Mesh[Chunks * Chunks];
    readonly bool[] dirty = new bool[Chunks * Chunks];

    static string FilePath { get { return Path.Combine(Application.persistentDataPath, "terrain.bin"); } }

    static int I(int x, int z) { return z * N + x; }

    public void Build(Material mat, Material water)
    {
        for (int z = 0; z < N; z++)
            for (int x = 0; x < N; x++)
            {
                h[I(x, z)] = Landscape.Height(x, z);
                rock[I(x, z)] = Landscape.RockLine(x, z);
                vein[I(x, z)] = (byte)Landscape.Vein(x, z);
            }
        LoadState();

        for (int c = 0; c < meshes.Length; c++)
        {
            var go = new GameObject("Chunk" + c);
            go.transform.SetParent(transform, false);
            meshes[c] = new Mesh();
            meshes[c].MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = meshes[c];
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            Rebuild(c);
        }
        BuildWater(water);
    }

    void BuildWater(Material water)
    {
        const int seg = 64;
        var v = new Vector3[(seg + 1) * 7];
        var t = new int[seg * 6 * 6];
        int k = 0;
        for (int i = 0; i <= seg; i++)
        {
            float x = i * (float)Landscape.Size / seg;
            for (int j = 0; j < 7; j++)
                v[i * 7 + j] = new Vector3(x, Landscape.Water, Landscape.RiverZ(x) + (j - 3) * 2.6f);
        }
        for (int i = 0; i < seg; i++)
            for (int j = 0; j < 6; j++)
            {
                int a = i * 7 + j, b = a + 7;
                t[k++] = a; t[k++] = a + 1; t[k++] = b;
                t[k++] = b; t[k++] = a + 1; t[k++] = b + 1;
            }
        var m = new Mesh();
        m.vertices = v;
        m.triangles = t;
        m.RecalculateNormals();
        var go = new GameObject("River");
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = m;
        go.AddComponent<MeshRenderer>().sharedMaterial = water;
    }

    // Color por vértice: las transiciones se mezclan y no aparece el dibujo a cuadros.
    Color Paint(int x, int z)
    {
        int i = I(x, z);
        float n = Mathf.PerlinNoise(x * 0.11f, z * 0.11f);
        if (road[i] == 1) return Color.Lerp(new Color(0.36f, 0.33f, 0.31f), new Color(0.43f, 0.39f, 0.35f), n);
        if (h[i] <= rock[i] + 0.05f)
        {
            var stone = Color.Lerp(new Color(0.40f, 0.40f, 0.45f), new Color(0.52f, 0.50f, 0.52f), n);
            float k = Mathf.Clamp01((Mathf.PerlinNoise(x * 0.23f + 5f, z * 0.23f + 5f) - 0.55f) * 5f);
            if (vein[i] == (byte)Mat.Carbon) stone = Color.Lerp(stone, new Color(0.12f, 0.12f, 0.14f), k);
            if (vein[i] == (byte)Mat.Oro) stone = Color.Lerp(stone, new Color(0.88f, 0.66f, 0.15f), k);
            return Color.Lerp(stone, new Color(0.90f, 0.92f, 0.96f), Mathf.Clamp01((h[i] - 12f) * 0.5f));
        }
        var soil = Color.Lerp(new Color(0.50f, 0.34f, 0.21f), new Color(0.59f, 0.42f, 0.27f), n);
        if (h[i] < Landscape.Water + 0.25f) return new Color(0.64f, 0.53f, 0.36f);
        if (Mathf.Abs(h[i] - Landscape.Height(x, z)) > 0.08f) return Color.Lerp(soil, new Color(0.38f, 0.23f, 0.14f), 0.4f);
        float yard = Mathf.Clamp01((Vector2.Distance(new Vector2(x, z), new Vector2(34, 36)) - 15f) / 6f);
        var grass = Color.Lerp(new Color(0.29f, 0.43f, 0.19f), new Color(0.47f, 0.52f, 0.21f), Mathf.PerlinNoise(x * 0.07f + 9f, z * 0.07f));
        return Color.Lerp(soil, grass, yard * Mathf.Clamp01((n - 0.28f) * 5f));
    }

    void Rebuild(int c)
    {
        int ox = (c % Chunks) * Chunk, oz = (c / Chunks) * Chunk;
        int count = Chunk * Chunk * 6;
        var v = new Vector3[count];
        var col = new Color[count];
        var tri = new int[count];
        int k = 0;
        for (int z = oz; z < oz + Chunk; z++)
            for (int x = ox; x < ox + Chunk; x++)
            {
                var a = new Vector3(x, h[I(x, z)], z);
                var b = new Vector3(x, h[I(x, z + 1)], z + 1);
                var d = new Vector3(x + 1, h[I(x + 1, z)], z);
                var e = new Vector3(x + 1, h[I(x + 1, z + 1)], z + 1);
                Color ca = Paint(x, z), cb = Paint(x, z + 1), cd = Paint(x + 1, z), ce = Paint(x + 1, z + 1);
                v[k] = a; v[k + 1] = b; v[k + 2] = d;
                v[k + 3] = d; v[k + 4] = b; v[k + 5] = e;
                col[k] = ca; col[k + 1] = cb; col[k + 2] = cd;
                col[k + 3] = cd; col[k + 4] = cb; col[k + 5] = ce;
                for (int j = 0; j < 6; j++) tri[k + j] = k + j;
                k += 6;
            }
        var m = meshes[c];
        m.Clear();
        m.vertices = v;
        m.colors = col;
        m.triangles = tri;
        m.RecalculateNormals();
        m.RecalculateBounds();
        dirty[c] = false;
    }

    void Mark(int x, int z)
    {
        for (int dz = -1; dz <= 0; dz++)
            for (int dx = -1; dx <= 0; dx++)
            {
                int cx = Mathf.Clamp((x + dx) / Chunk, 0, Chunks - 1);
                int cz = Mathf.Clamp((z + dz) / Chunk, 0, Chunks - 1);
                dirty[cz * Chunks + cx] = true;
            }
    }

    void LateUpdate()
    {
        for (int c = 0; c < dirty.Length; c++)
            if (dirty[c]) Rebuild(c);
    }

    public float HeightAt(float x, float z)
    {
        x = Mathf.Clamp(x, 0, Landscape.Size - 0.001f);
        z = Mathf.Clamp(z, 0, Landscape.Size - 0.001f);
        int ix = (int)x, iz = (int)z;
        float fx = x - ix, fz = z - iz;
        if (fx + fz <= 1f)
            return h[I(ix, iz)] + (h[I(ix + 1, iz)] - h[I(ix, iz)]) * fx + (h[I(ix, iz + 1)] - h[I(ix, iz)]) * fz;
        return h[I(ix + 1, iz + 1)] + (h[I(ix, iz + 1)] - h[I(ix + 1, iz + 1)]) * (1 - fx) + (h[I(ix + 1, iz)] - h[I(ix + 1, iz + 1)]) * (1 - fz);
    }

    int Nearest(Vector3 p)
    {
        return I(Mathf.Clamp(Mathf.RoundToInt(p.x), 0, N - 1), Mathf.Clamp(Mathf.RoundToInt(p.z), 0, N - 1));
    }

    public bool IsRock(Vector3 p) { int i = Nearest(p); return h[i] <= rock[i] + 0.3f; }
    public bool IsRoad(Vector3 p) { return road[Nearest(p)] == 1; }
    public Mat VeinAt(Vector3 p) { return (Mat)vein[Nearest(p)]; }

    delegate void CellAction(int x, int z, int i, float falloff);

    void ForCircle(Vector3 p, float r, CellAction act)
    {
        int x0 = Mathf.Max(1, Mathf.FloorToInt(p.x - r)), x1 = Mathf.Min(N - 2, Mathf.CeilToInt(p.x + r));
        int z0 = Mathf.Max(1, Mathf.FloorToInt(p.z - r)), z1 = Mathf.Min(N - 2, Mathf.CeilToInt(p.z + r));
        for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                float d = Mathf.Sqrt((x - p.x) * (x - p.x) + (z - p.z) * (z - p.z));
                if (d < r) act(x, z, I(x, z), 1f - d / r);
            }
    }

    // Quita tierra por encima de 'floor'. Nunca rompe roca. Devuelve m³ retirados.
    public float Dig(Vector3 p, float radius, float floor, float rate)
    {
        float removed = 0;
        Decor.Clear(p, radius * 0.8f);
        ForCircle(p, radius, (x, z, i, f) =>
        {
            float min = Mathf.Max(floor, rock[i]);
            if (h[i] <= min) return;
            float d = Mathf.Min(h[i] - min, rate * Mathf.Clamp01(f * 2f));
            h[i] -= d; removed += d; road[i] = 0; Mark(x, z);
        });
        return removed;
    }

    // Coloca tierra sin superar la altura 'cap'. Devuelve los m³ colocados.
    public float Deposit(Vector3 p, float radius, float volume, float cap)
    {
        float total = 0;
        ForCircle(p, radius, (x, z, i, f) => { if (h[i] < cap) total += Mathf.Min(1f, f * 2.5f); });
        if (total <= 0) return 0;
        float placed = 0;
        Decor.Clear(p, radius * 0.8f);
        ForCircle(p, radius, (x, z, i, f) =>
        {
            if (h[i] >= cap) return;
            float add = Mathf.Min(cap - h[i], volume * Mathf.Min(1f, f * 2.5f) / total);
            h[i] += add; placed += add; road[i] = 0; Mark(x, z);
        });
        return placed;
    }

    // Aplana y marca como camino. Devuelve las celdas nuevas.
    public int Pave(Vector3 p, float radius, float targetHeight)
    {
        int added = 0;
        Decor.Clear(p, radius);
        ForCircle(p, radius, (x, z, i, f) =>
        {
            if (h[i] < Landscape.Water + 0.2f) return;
            h[i] = Mathf.Max(rock[i], Mathf.MoveTowards(h[i], targetHeight, 0.25f));
            if (road[i] == 0) { road[i] = 1; added++; }
            Mark(x, z);
        });
        return added;
    }

    public void Blast(Vector3 p, float radius, float depth)
    {
        Decor.Clear(p, radius + 1f);
        ForCircle(p, radius, (x, z, i, f) =>
        {
            float d = depth * Mathf.Sqrt(f) * UnityEngine.Random.Range(0.75f, 1.15f);
            bool wasRock = h[i] <= rock[i] + 0.3f;
            h[i] = Mathf.Max(-3.2f, h[i] - d);
            rock[i] = wasRock ? h[i] : Mathf.Min(rock[i], h[i]);
            road[i] = 0; Mark(x, z);
        });
    }

    public void SaveState()
    {
        try
        {
            using (var w = new BinaryWriter(File.Create(FilePath)))
                for (int i = 0; i < h.Length; i++) { w.Write(h[i]); w.Write(rock[i]); w.Write(road[i]); }
        }
        catch (Exception e) { Debug.LogWarning(e.Message); }
    }

    void LoadState()
    {
        try
        {
            if (!File.Exists(FilePath)) return;
            using (var r = new BinaryReader(File.OpenRead(FilePath)))
                for (int i = 0; i < h.Length; i++) { h[i] = r.ReadSingle(); rock[i] = r.ReadSingle(); road[i] = r.ReadByte(); }
        }
        catch (Exception e) { Debug.LogWarning(e.Message); }
    }

    public static void DeleteState() { if (File.Exists(FilePath)) File.Delete(FilePath); }
}

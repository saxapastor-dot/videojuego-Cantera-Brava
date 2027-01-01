using System.IO;
using UnityEditor;
using UnityEngine;

// Genera todas las mallas, materiales y prefabs del juego y los guarda como assets.
public static class Modeler3D
{
    const string Root = "Assets/Generated";
    public const string AssetsPath = Root + "/GameAssets.asset";
    public const string Prefabs = "Assets/Prefabs";

    // El canal alfa es el brillo: 1 = mate, menor = más reluciente
    static readonly Color Paint = new Color(0.97f, 0.69f, 0.05f, 0.72f);   // amarillo de obra
    static readonly Color PaintDark = new Color(0.82f, 0.54f, 0.03f, 0.8f);
    static readonly Color Paint2 = new Color(0.90f, 0.90f, 0.86f, 0.85f);
    static readonly Color Accent = new Color(0.90f, 0.24f, 0.14f, 0.8f);
    static readonly Color Chrome = new Color(0.78f, 0.80f, 0.84f, 0.3f);
    static readonly Color Soil = new Color(0.52f, 0.35f, 0.22f);
    static readonly Color Soil2 = new Color(0.62f, 0.44f, 0.28f);
    static readonly Color Dark = new Color(0.14f, 0.15f, 0.17f);
    static readonly Color Metal = new Color(0.46f, 0.48f, 0.52f, 0.6f);
    static readonly Color Glass = new Color(0.20f, 0.36f, 0.48f, 0.15f);
    static readonly Color Rubber = new Color(0.08f, 0.08f, 0.09f);
    static readonly Color Lamp = new Color(1f, 0.95f, 0.65f);

    static Material toon;
    static int meshId;

    [MenuItem("Cantera Brava/Generar modelos 3D")]
    public static GameAssets GenerateAll()
    {
        AssetDatabase.DeleteAsset(Root);
        AssetDatabase.DeleteAsset(Prefabs);
        Directory.CreateDirectory(Root + "/Meshes");
        Directory.CreateDirectory(Prefabs);
        AssetDatabase.Refresh();
        meshId = 0;

        var assets = ScriptableObject.CreateInstance<GameAssets>();
        toon = MakeMaterial("Toon", "Assets/Shaders/VertexToon.shader");
        assets.toon = toon;
        assets.water = MakeMaterial("Water", "Assets/Shaders/Water.shader");
        assets.particle = MakeMaterial("Particle", "Assets/Shaders/Particle.shader");
        MakeMaterial("Grade", "Assets/Shaders/Grade.shader");

        assets.vehicles = new[] { Dozer(), Loader(), Hauler(), Excavator(), Roller() };
        assets.worker = Worker();
        assets.rocks = Stones("Rock", new Color(0.46f, 0.47f, 0.55f), new Color(0.60f, 0.60f, 0.67f));
        assets.coal = Stones("Coal", new Color(0.08f, 0.08f, 0.10f), new Color(0.22f, 0.23f, 0.30f));
        assets.gold = Stones("Gold", new Color(0.95f, 0.70f, 0.10f), new Color(1f, 0.90f, 0.40f));
        assets.dirtPile = DirtPile();
        assets.dynamite = Dynamite();
        assets.hole = Hole();
        assets.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/ThirdParty/Fonts/BarlowCondensed-Bold.ttf");
        Vegetation();
        CrusherModel("Crusher", new Color(0.20f, 0.46f, 0.36f, 0.8f)); CrusherModel("GoldWasher", new Color(0.55f, 0.20f, 0.16f, 0.8f));
        Cabin(); LightTower(); Platform();

        AssetDatabase.CreateAsset(assets, AssetsPath);
        AssetDatabase.SaveAssets();
        return assets;
    }

    static Material MakeMaterial(string name, string shaderPath)
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(shaderPath);
        if (shader == null) throw new System.Exception("No se encuentra el shader " + shaderPath);
        var m = new Material(shader);
        AssetDatabase.CreateAsset(m, Root + "/" + name + ".mat");
        return m;
    }

    // Crea un hijo con malla propia; 'pivot' es su posición local y las coords son relativas a él.
    static GameObject Part(Transform parent, string name, Vector3 pivot, MeshKit kit)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pivot;
        if (kit != null)
        {
            var mesh = kit.ToMesh(name);
            AssetDatabase.CreateAsset(mesh, Root + "/Meshes/" + name + "_" + (meshId++) + ".asset");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = toon;
        }
        return go;
    }

    static GameObject Save(GameObject go)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, Prefabs + "/" + go.name + ".prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    static Vector2[] P(params float[] zy)
    {
        var r = new Vector2[zy.Length / 2];
        for (int i = 0; i < r.Length; i++) r[i] = new Vector2(zy[i * 2], zy[i * 2 + 1]);
        return r;
    }

    // ---------- Piezas comunes ----------
    static void Tire(Transform parent, string name, Vector3 pos, float r, float width)
    {
        var k = new MeshKit();
        float w = width * 0.5f, s = Mathf.Sign(pos.x);
        k.Revolve(Vector3.zero, new[] {
            new Vector2(-w * 0.75f, r * 0.55f), new Vector2(-w, r * 0.68f), new Vector2(-w, r * 0.86f), new Vector2(-w * 0.78f, r * 0.95f),
            new Vector2(w * 0.78f, r * 0.95f), new Vector2(w, r * 0.86f), new Vector2(w, r * 0.68f), new Vector2(w * 0.75f, r * 0.55f) }, 20, Rubber);
        // Tacos en espiga
        for (int i = 0; i < 18; i++)
        {
            float a = i * Mathf.PI * 2 / 18;
            for (int side = -1; side <= 1; side += 2)
            {
                var rot = Quaternion.Euler(-a * 57.2958f - side * 7f, 0, 0);
                var radial = rot * Vector3.up;
                k.Block(new Vector3(side * w * 0.46f, 0, 0) + radial * r * 0.96f, new Vector3(w * 0.92f, r * 0.12f, r * 0.17f), Rubber, 0.02f, rot);
            }
        }
        // Llanta amarilla hundida, con tornillos y buje
        k.Revolve(Vector3.zero, new[] {
            new Vector2(s * w * 0.75f, r * 0.57f), new Vector2(s * w * 0.95f, r * 0.52f), new Vector2(s * w * 0.55f, r * 0.45f),
            new Vector2(s * w * 0.55f, r * 0.24f), new Vector2(s * w * 1.05f, r * 0.18f), new Vector2(s * w * 1.18f, 0.001f) }, 16, Paint);
        k.Revolve(Vector3.zero, new[] { new Vector2(-s * w * 0.75f, r * 0.57f), new Vector2(-s * w * 0.6f, 0.001f) }, 12, Dark);
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4;
            k.Block(new Vector3(s * w * 0.62f, Mathf.Sin(a) * r * 0.34f, Mathf.Cos(a) * r * 0.34f), Vector3.one * r * 0.085f, Chrome, 0.015f);
        }
        Part(parent, name, pos, k);
    }

    // Oruga completa: zapatas siguiendo el contorno, ruedas motrices, rodillos y bastidor
    static void Tracks(MeshKit k, float x, float halfLen)
    {
        const float R = 0.55f, pad = 0.24f;
        float c = halfLen - R, straight = c * 2, arc = Mathf.PI * R, total = straight * 2 + arc * 2;
        int count = Mathf.RoundToInt(total / pad);
        for (int side = -1; side <= 1; side += 2)
        {
            float cx = side * x;
            for (int i = 0; i < count; i++)
            {
                float d = i * total / count, z, y, ang;
                if (d < straight) { z = -c + d; y = 0.04f; ang = 180f; }
                else if (d < straight + arc) { float a = (d - straight) / R; z = c + Mathf.Sin(a) * R; y = R - Mathf.Cos(a) * R + 0.04f; ang = 180f - a * 57.2958f; }
                else if (d < straight * 2 + arc) { z = c - (d - straight - arc); y = R * 2 + 0.04f; ang = 0f; }
                else { float a = (d - straight * 2 - arc) / R; z = -c - Mathf.Sin(a) * R; y = R + Mathf.Cos(a) * R + 0.04f; ang = -a * 57.2958f; }
                var rot = Quaternion.Euler(ang, 0, 0);
                var at = new Vector3(cx, y, z);
                k.Block(at, new Vector3(0.74f, 0.09f, pad * 0.86f), Rubber, 0.02f, rot);
                k.Block(at + rot * new Vector3(0, 0.07f, 0), new Vector3(0.66f, 0.06f, 0.07f), Dark, 0.015f, rot);
            }
            for (int e = -1; e <= 1; e += 2)
            {
                var hub = new Vector3(cx, R + 0.04f, e * c);
                k.Cylinder(hub - Vector3.right * 0.22f, hub + Vector3.right * 0.22f, R * 0.8f, R * 0.8f, 14, Metal);
                for (int t = 0; t < 10; t++)
                {
                    float a = t * Mathf.PI / 5;
                    k.Block(hub + new Vector3(0, Mathf.Sin(a), Mathf.Cos(a)) * R * 0.82f, new Vector3(0.3f, 0.12f, 0.12f), Metal, 0.02f, Quaternion.Euler(-a * 57.2958f, 0, 0));
                }
                k.Cylinder(hub, hub + Vector3.right * side * 0.34f, R * 0.34f, R * 0.26f, 10, Paint);
            }
            k.Block(new Vector3(cx, 0.52f, 0), new Vector3(0.46f, 0.36f, c * 1.5f), Dark, 0.1f);
            for (int i = -1; i <= 1; i++)
                k.Cylinder(new Vector3(cx - 0.3f, 0.28f, i * c * 0.5f), new Vector3(cx + 0.3f, 0.28f, i * c * 0.5f), 0.2f, 0.2f, 10, Metal);
            k.Block(new Vector3(cx, 1.3f, 0), new Vector3(0.88f, 0.09f, halfLen * 1.75f), Paint, 0.03f);
            k.Block(new Vector3(cx, 1.22f, halfLen * 0.9f), new Vector3(0.88f, 0.09f, 0.34f), Paint, 0.03f, Quaternion.Euler(28f, 0, 0));
        }
    }

    static void Cab(MeshKit k, Vector3 b, float w, float len, float h)
    {
        float x = w * 0.5f, z0 = b.z - len * 0.5f, z1 = b.z + len * 0.5f;
        k.Block(b + new Vector3(0, 0.22f, 0), new Vector3(w + 0.06f, 0.46f, len + 0.06f), Paint, 0.09f);
        k.Prism(P(z0 + 0.09f, b.y + 0.42f, z1 - 0.09f, b.y + 0.42f, z1 - 0.28f, b.y + h, z0 + 0.09f, b.y + h), b.x - x + 0.09f, b.x + x - 0.09f, Glass);
        for (int s = -1; s <= 1; s += 2)
        {
            float px = b.x + s * (x - 0.06f);
            k.Beam(new Vector3(px, b.y + 0.4f, z0 + 0.09f), new Vector3(px, b.y + h, z0 + 0.09f), 0.12f, Dark);
            k.Beam(new Vector3(px, b.y + 0.4f, z1 - 0.09f), new Vector3(px, b.y + h, z1 - 0.28f), 0.12f, Dark);
            k.Beam(new Vector3(px, b.y + 0.4f, b.z - 0.08f), new Vector3(px, b.y + h, b.z - 0.08f), 0.08f, Dark);
            k.Beam(new Vector3(px, b.y + 0.47f, z0 + 0.09f), new Vector3(px, b.y + 0.47f, z1 - 0.09f), 0.08f, Dark);
            k.Block(new Vector3(px + s * 0.03f, b.y + 0.7f, b.z + 0.14f), new Vector3(0.05f, 0.05f, 0.22f), Chrome, 0.01f);   // tirador
            // Espejo
            var arm = new Vector3(px, b.y + 0.95f, z1 - 0.15f);
            var end = arm + new Vector3(s * 0.32f, 0.08f, 0.18f);
            k.Beam(arm, end, 0.045f, Dark);
            k.Block(end + Vector3.up * 0.08f, new Vector3(0.1f, 0.34f, 0.17f), Dark, 0.04f);
            // Focos del techo
            k.Block(new Vector3(b.x + s * x * 0.62f, b.y + h + 0.13f, z1 - 0.16f), new Vector3(0.24f, 0.15f, 0.12f), Dark, 0.03f);
            k.Block(new Vector3(b.x + s * x * 0.62f, b.y + h + 0.13f, z1 - 0.09f), new Vector3(0.17f, 0.09f, 0.03f), Lamp, 0.01f);
        }
        k.Block(new Vector3(b.x, b.y + h + 0.11f, b.z - 0.08f), new Vector3(w + 0.16f, 0.22f, len + 0.02f), Paint, 0.09f);
        k.Block(new Vector3(b.x, b.y + h + 0.24f, b.z - 0.18f), new Vector3(w * 0.7f, 0.06f, len * 0.6f), Paint2, 0.03f);
        var beacon = new Vector3(b.x, b.y + h + 0.26f, z0 + 0.22f);
        k.Cylinder(beacon, beacon + Vector3.up * 0.07f, 0.14f, 0.14f, 10, Dark);
        k.Cylinder(beacon + Vector3.up * 0.07f, beacon + Vector3.up * 0.23f, 0.11f, 0.07f, 10, new Color(1f, 0.45f, 0.02f, 0.2f));
    }

    static void Grille(MeshKit k, float y, float z, float w)
    {
        float s0 = z > 0 ? 1 : -1;
        k.Block(new Vector3(0, y, z - s0 * 0.02f), new Vector3(w + 0.12f, 0.8f, 0.08f), Dark, 0.03f);
        for (int i = 0; i < 6; i++) k.Block(new Vector3(0, y - 0.3f + i * 0.12f, z + s0 * 0.035f), new Vector3(w, 0.045f, 0.05f), Metal, 0.01f);
        for (int s = -1; s <= 1; s += 2)
        {
            k.Block(new Vector3(s * (w * 0.5f + 0.17f), y + 0.24f, z), new Vector3(0.21f, 0.21f, 0.12f), Dark, 0.05f);
            k.Block(new Vector3(s * (w * 0.5f + 0.17f), y + 0.24f, z + s0 * 0.065f), new Vector3(0.14f, 0.14f, 0.03f), Lamp, 0.01f);
        }
    }

    static void Exhaust(MeshKit k, Vector3 p)
    {
        k.Cylinder(p, p + Vector3.up * 0.65f, 0.17f, 0.17f, 10, Metal);
        k.Cylinder(p + Vector3.up * 0.65f, p + Vector3.up * 1.25f, 0.09f, 0.09f, 10, Dark);
        k.Cylinder(p + Vector3.up * 1.22f, p + new Vector3(0, 1.45f, -0.1f), 0.11f, 0.11f, 10, Dark);
    }

    // Cilindro hidráulico: camisa amarilla y vástago cromado
    static void Ram(MeshKit k, Vector3 a, Vector3 b, float r)
    {
        var mid = Vector3.Lerp(a, b, 0.58f);
        k.Cylinder(a, mid, r, r, 8, PaintDark);
        k.Cylinder(mid, b, r * 0.6f, r * 0.6f, 8, Chrome);
        k.Block(a, Vector3.one * r * 2.4f, Dark, r * 0.6f);
        k.Block(b, Vector3.one * r * 2.2f, Dark, r * 0.6f);
    }

    static void Railing(MeshKit k, params Vector3[] feet)
    {
        for (int i = 0; i < feet.Length; i++)
        {
            k.Beam(feet[i], feet[i] + Vector3.up * 0.55f, 0.055f, Dark);
            if (i > 0) k.Beam(feet[i - 1] + Vector3.up * 0.55f, feet[i] + Vector3.up * 0.55f, 0.055f, Dark);
        }
    }

    // Franjas de peligro sobre una cara frontal o trasera
    static void Stripes(MeshKit k, Vector3 center, float width, float height)
    {
        k.Block(center, new Vector3(width, height, 0.08f), Paint, 0.02f);
        float face = center.z < 0 ? -0.05f : 0.05f;
        for (float x = -width * 0.5f + height * 0.7f; x < width * 0.5f - height * 0.5f; x += height * 1.3f)
            k.Block(center + new Vector3(x, 0, face), new Vector3(height * 0.45f, height * 1.05f, 0.02f), Dark, 0.005f, Quaternion.Euler(0, 0, -35f));
    }

    static void Steps(MeshKit k, float x, float y, float z)
    {
        for (int i = 0; i < 3; i++) k.Block(new Vector3(x, y - i * 0.24f, z), new Vector3(0.3f, 0.05f, 0.5f), Dark, 0.015f);
        for (int s = -1; s <= 1; s += 2) k.Beam(new Vector3(x, y, z + s * 0.27f), new Vector3(x, y - 0.5f, z + s * 0.27f), 0.04f, Metal);
    }

    // Cuchara / pala: fondo, respaldo, laterales y dientes
    static void Bucket(MeshKit k, Vector3 o, float w, float size, Color col)
    {
        float x = w * 0.5f;
        k.Prism(P(o.z, o.y, o.z + size, o.y, o.z + size, o.y + 0.07f, o.z, o.y + 0.13f), o.x - x, o.x + x, col);
        k.Prism(P(o.z - 0.14f, o.y + 0.22f, o.z, o.y, o.z + 0.1f, o.y + 0.25f, o.z - 0.04f, o.y + 0.4f), o.x - x, o.x + x, col);
        k.Prism(P(o.z - 0.14f, o.y + 0.22f, o.z - 0.04f, o.y + 0.4f, o.z + 0.12f, o.y + size * 0.85f, o.z, o.y + size * 0.85f), o.x - x, o.x + x, col);
        k.Beam(new Vector3(o.x - x, o.y + size * 0.87f, o.z + 0.06f), new Vector3(o.x + x, o.y + size * 0.87f, o.z + 0.06f), 0.11f, PaintDark);
        for (int s = -1; s <= 1; s += 2)
        {
            k.Prism(P(o.z, o.y, o.z + size, o.y, o.z + size * 0.4f, o.y + size * 0.75f, o.z, o.y + size * 0.85f), o.x + s * x - 0.07f, o.x + s * x + 0.07f, col);
            k.Beam(new Vector3(o.x + s * x, o.y + 0.05f, o.z + size), new Vector3(o.x + s * x, o.y + size * 0.77f, o.z + size * 0.4f), 0.09f, Dark);
        }
        k.Block(new Vector3(o.x, o.y + 0.045f, o.z + size), new Vector3(w, 0.1f, 0.14f), Dark, 0.02f);
        for (float tx = -x + 0.2f; tx <= x - 0.1f; tx += 0.34f)
            k.Prism(P(o.z + size, o.y, o.z + size + 0.3f, o.y + 0.01f, o.z + size, o.y + 0.09f), o.x + tx - 0.06f, o.x + tx + 0.06f, Chrome);
    }

    // Montón de tierra que se ve dentro de la pala o la caja ('Load' lo escala el vehículo)
    static void Heap(Transform parent, Vector3 pos, Vector3 size, int seed)
    {
        var k = new MeshKit();
        k.Rock(new Vector3(0, size.y * 0.3f, 0), new Vector3(size.x * 0.46f, size.y * 0.7f, size.z * 0.46f), seed, Soil, Soil2);
        var rnd = new System.Random(seed);
        for (int i = 0; i < 12; i++)
        {
            var p = new Vector3((float)rnd.NextDouble() - 0.5f, 0, (float)rnd.NextDouble() - 0.5f);
            k.Rock(new Vector3(p.x * size.x * 0.75f, size.y * (0.35f + 0.3f * (1f - p.magnitude)), p.z * size.z * 0.75f),
                Vector3.one * (0.14f + 0.14f * (float)rnd.NextDouble()), seed + i, Soil2, Soil);
        }
        Part(parent, "Load", pos, k);
    }

    // ---------- Vehículos ----------
    static GameObject Dozer()
    {
        var root = new GameObject("Topadora");
        var k = new MeshKit();
        Tracks(k, 1.2f, 2.1f);
        k.Block(new Vector3(0, 0.85f, -0.1f), new Vector3(1.55f, 0.65f, 3.5f), Dark, 0.15f);
        // Capó inclinado
        k.Prism(P(0.1f, 1.15f, 2.1f, 1.15f, 2.15f, 1.9f, 1.9f, 2.15f, 0.1f, 2.32f), -0.68f, 0.68f, Paint);
        Grille(k, 1.6f, 2.18f, 0.85f);
        for (int s = -1; s <= 1; s += 2)
        {
            k.Block(new Vector3(s * 0.69f, 1.7f, 1.15f), new Vector3(0.05f, 0.62f, 1.05f), PaintDark, 0.02f);
            for (int i = 0; i < 6; i++) k.Block(new Vector3(s * 0.72f, 1.72f, 0.75f + i * 0.16f), new Vector3(0.04f, 0.46f, 0.06f), Dark, 0.01f);
            Railing(k, new Vector3(s * 1.55f, 1.35f, -2.0f), new Vector3(s * 1.55f, 1.35f, -0.9f), new Vector3(s * 1.55f, 1.35f, 0.1f));
        }
        k.Block(new Vector3(0, 1.4f, -0.9f), new Vector3(1.9f, 0.4f, 2.1f), Paint, 0.1f);
        k.Block(new Vector3(0, 1.55f, -2.05f), new Vector3(1.7f, 0.65f, 0.5f), Paint, 0.14f);   // depósito
        Stripes(k, new Vector3(0, 1.25f, -2.34f), 1.7f, 0.24f);
        Cab(k, new Vector3(0, 1.6f, -0.85f), 1.65f, 1.6f, 1.65f);
        Exhaust(k, new Vector3(0.4f, 2.2f, 0.55f));
        k.Cylinder(new Vector3(-0.35f, 2.25f, 0.6f), new Vector3(-0.35f, 2.55f, 0.6f), 0.14f, 0.17f, 10, Dark);   // filtro
        Steps(k, -1.72f, 1.0f, -0.9f);
        // Escarificador trasero
        k.Block(new Vector3(0, 0.75f, -2.35f), new Vector3(1.9f, 0.2f, 0.2f), Dark, 0.05f);
        for (int i = -1; i <= 1; i++)
        {
            k.Beam(new Vector3(i * 0.7f, 0.75f, -2.4f), new Vector3(i * 0.7f, 0.1f, -2.75f), 0.16f, Dark);
            Ram(k, new Vector3(i * 0.4f, 1.35f, -2.1f), new Vector3(i * 0.4f, 0.8f, -2.4f), 0.07f);
        }
        Part(root.transform, "Body", Vector3.zero, k);

        var b = new MeshKit();
        // Hoja curva en cinco facetas
        float[] zs = { 3.18f, 2.96f, 2.86f, 2.9f, 3.04f, 3.3f };
        float[] ys = { 0.08f, 0.4f, 0.75f, 1.1f, 1.42f, 1.68f };
        for (int i = 0; i < 5; i++)
            b.Prism(P(zs[i], ys[i], zs[i] + 0.13f, ys[i], zs[i + 1] + 0.13f, ys[i + 1], zs[i + 1], ys[i + 1]), -2.0f, 2.0f, Paint);
        b.Block(new Vector3(0, 0.1f, 3.32f), new Vector3(4.05f, 0.2f, 0.16f), Chrome, 0.03f);
        for (int i = -5; i <= 5; i++) b.Block(new Vector3(i * 0.36f, 0.13f, 3.41f), new Vector3(0.07f, 0.07f, 0.04f), Dark, 0.01f);
        b.Block(new Vector3(0, 1.72f, 3.34f), new Vector3(4.1f, 0.13f, 0.2f), PaintDark, 0.03f);
        for (int s = -1; s <= 1; s += 2)
        {
            b.Prism(P(2.75f, 0.02f, 3.5f, 0.02f, 3.55f, 0.5f, 3.45f, 1.78f, 2.95f, 1.5f), s * 2.04f - 0.07f, s * 2.04f + 0.07f, PaintDark);
            b.Beam(new Vector3(s * 1.72f, 0.55f, 0.2f), new Vector3(s * 1.72f, 0.6f, 2.95f), 0.24f, Paint);
            b.Beam(new Vector3(s * 1.72f, 0.6f, 2.5f), new Vector3(s * 0.5f, 0.75f, 2.95f), 0.13f, Dark);
            Ram(b, new Vector3(s * 0.6f, 1.75f, 1.95f), new Vector3(s * 0.95f, 1.0f, 2.92f), 0.1f);
        }
        var blade = Part(root.transform, "Tool", new Vector3(0, 0.25f, 0), b);
        Heap(blade.transform, new Vector3(0, 0.05f, 3.85f), new Vector3(3.6f, 1.1f, 1.2f), 61);
        return Save(root);
    }

    static GameObject Loader()
    {
        var root = new GameObject("Cargadora");
        var k = new MeshKit();
        k.Block(new Vector3(0, 1.0f, -0.15f), new Vector3(1.45f, 0.6f, 4.0f), Dark, 0.14f);
        // Capó trasero del motor
        k.Prism(P(-2.45f, 1.2f, -0.85f, 1.2f, -0.85f, 2.3f, -2.1f, 2.2f, -2.45f, 1.9f), -0.85f, 0.85f, Paint);
        Grille(k, 1.65f, -2.47f, 0.95f);
        for (int s = -1; s <= 1; s += 2)
            for (int i = 0; i < 5; i++) k.Block(new Vector3(s * 0.87f, 1.75f, -2.05f + i * 0.17f), new Vector3(0.05f, 0.5f, 0.06f), Dark, 0.01f);
        k.Block(new Vector3(0, 1.0f, -2.55f), new Vector3(2.0f, 0.55f, 0.5f), PaintDark, 0.18f);   // contrapeso
        Stripes(k, new Vector3(0, 1.0f, -2.83f), 1.7f, 0.22f);
        Cab(k, new Vector3(0, 1.35f, -0.1f), 1.65f, 1.5f, 1.95f);
        Exhaust(k, new Vector3(-0.5f, 2.2f, -1.4f));
        k.Block(new Vector3(0, 1.4f, 0.95f), new Vector3(1.2f, 0.6f, 0.65f), Paint, 0.12f);
        for (int s = -1; s <= 1; s += 2)
        {
            foreach (float z in new[] { 1.35f, -1.45f })
            {
                float x = s * 1.27f;
                k.Prism(P(z - 1.0f, 1.3f, z - 0.62f, 1.72f, z - 0.62f, 1.82f, z - 1.08f, 1.34f), x - 0.4f, x + 0.4f, Paint);
                k.Block(new Vector3(x, 1.77f, z), new Vector3(0.8f, 0.1f, 1.24f), Paint, 0.03f);
                k.Prism(P(z + 0.62f, 1.72f, z + 1.0f, 1.3f, z + 1.08f, 1.34f, z + 0.62f, 1.82f), x - 0.4f, x + 0.4f, Paint);
            }
            Railing(k, new Vector3(s * 0.92f, 1.4f, -0.85f), new Vector3(s * 0.92f, 1.4f, 0.55f));
        }
        Steps(k, -1.05f, 1.15f, 0f);
        Part(root.transform, "Body", Vector3.zero, k);
        for (int s = -1; s <= 1; s += 2)
        {
            Tire(root.transform, "WheelF" + s, new Vector3(s * 1.27f, 0.82f, 1.35f), 0.82f, 0.66f);
            Tire(root.transform, "WheelB" + s, new Vector3(s * 1.27f, 0.82f, -1.45f), 0.82f, 0.66f);
        }
        var t = new MeshKit();
        // Coordenadas relativas al pivote del brazo (0, 1.6, 0.7)
        for (int s = -1; s <= 1; s += 2)
        {
            t.Beam(new Vector3(s * 0.68f, 0.15f, -0.1f), new Vector3(s * 0.74f, -0.3f, 1.55f), 0.24f, Paint);
            t.Beam(new Vector3(s * 0.74f, -0.3f, 1.55f), new Vector3(s * 0.74f, -1.05f, 2.25f), 0.22f, Paint);
            Ram(t, new Vector3(s * 0.4f, -0.4f, 0.25f), new Vector3(s * 0.55f, -0.45f, 1.5f), 0.1f);
        }
        t.Beam(new Vector3(-0.74f, -0.3f, 1.55f), new Vector3(0.74f, -0.3f, 1.55f), 0.16f, Dark);
        Ram(t, new Vector3(0, 0.25f, 0.4f), new Vector3(0, -0.65f, 2.2f), 0.09f);
        Bucket(t, new Vector3(0, -1.45f, 2.35f), 3.05f, 1.15f, Paint);
        var arm = Part(root.transform, "Tool", new Vector3(0, 1.6f, 0.7f), t);
        Heap(arm.transform, new Vector3(0, -1.35f, 2.95f), new Vector3(2.8f, 1.0f, 1.2f), 71);
        return Save(root);
    }

    static GameObject Hauler()
    {
        var root = new GameObject("Volquete");
        var k = new MeshKit();
        for (int s = -1; s <= 1; s += 2) k.Block(new Vector3(s * 0.45f, 1.05f, -0.3f), new Vector3(0.22f, 0.42f, 5.6f), Dark, 0.05f);
        for (float z = -2.8f; z < 2.4f; z += 1.2f) k.Block(new Vector3(0, 1.05f, z), new Vector3(0.9f, 0.2f, 0.2f), Dark, 0.04f);
        k.Prism(P(2.2f, 1.25f, 3.25f, 1.25f, 3.2f, 1.9f, 2.75f, 2.12f, 2.2f, 2.15f), -0.85f, 0.85f, Paint);
        Grille(k, 1.65f, 3.28f, 0.95f);
        Cab(k, new Vector3(0, 1.35f, 1.55f), 1.85f, 1.35f, 1.9f);
        Exhaust(k, new Vector3(1.02f, 1.9f, 0.75f));
        Stripes(k, new Vector3(0, 1.0f, 3.42f), 2.3f, 0.34f);
        for (int s = -1; s <= 1; s += 2)
        {
            k.Block(new Vector3(s * 1.2f, 1.62f, 2.25f), new Vector3(0.66f, 0.12f, 1.2f), Paint, 0.04f);
            k.Prism(P(2.85f, 1.62f, 3.15f, 1.15f, 3.25f, 1.2f, 2.9f, 1.74f), s * 1.2f - 0.33f, s * 1.2f + 0.33f, Paint);
            k.Cylinder(new Vector3(s * 0.85f, 1.15f, 0.25f), new Vector3(s * 0.85f, 1.15f, 1.15f), 0.34f, 0.34f, 12, Metal);   // depósitos
            Steps(k, s * 1.1f, 1.3f, 1.5f);
            k.Block(new Vector3(s * 0.9f, 1.1f, -3.12f), new Vector3(0.35f, 0.2f, 0.08f), Accent, 0.02f);
        }
        Part(root.transform, "Body", Vector3.zero, k);
        int i = 0;
        foreach (float z in new[] { 2.25f, -0.95f, -2.5f })
            for (int s = -1; s <= 1; s += 2) Tire(root.transform, "Wheel" + (i++), new Vector3(s * 1.22f, 0.76f, z), 0.76f, 0.58f);
        var b = new MeshKit();
        // Caja volquete, pivote trasero (0, 1.4, -3)
        b.Prism(P(0.2f, 0f, 3.35f, 0f, 3.55f, 0.18f, 0f, 0.28f), -1.35f, 1.35f, PaintDark);
        for (int s = -1; s <= 1; s += 2)
        {
            b.Prism(P(0f, 0.2f, 3.5f, 0.1f, 3.75f, 1.4f, -0.4f, 1.2f), s * 1.4f - 0.08f, s * 1.4f + 0.08f, Paint);
            b.Beam(new Vector3(s * 1.45f, 1.22f, -0.4f), new Vector3(s * 1.45f, 1.42f, 3.75f), 0.16f, Paint);
            for (float z = 0.35f; z < 3.3f; z += 0.72f) b.Beam(new Vector3(s * 1.5f, 0.2f, z), new Vector3(s * 1.5f, 1.25f, z + 0.08f), 0.12f, PaintDark);
        }
        b.Prism(P(3.45f, 0.1f, 3.62f, 0.1f, 3.9f, 1.7f, 3.73f, 1.7f), -1.48f, 1.48f, Paint);
        b.Block(new Vector3(0, 1.72f, 4.12f), new Vector3(2.96f, 0.1f, 0.65f), Paint, 0.03f);   // visera
        b.Prism(P(-0.05f, 0.2f, 0.08f, 0.2f, -0.3f, 1.15f, -0.43f, 1.15f), -1.35f, 1.35f, Paint);
        var bed = Part(root.transform, "Bed", new Vector3(0, 1.4f, -3.0f), b);
        Heap(bed.transform, new Vector3(0, 0.35f, 1.7f), new Vector3(2.7f, 1.6f, 3.4f), 81);
        return Save(root);
    }

    static GameObject Excavator()
    {
        var root = new GameObject("Excavadora");
        var k = new MeshKit();
        Tracks(k, 1.2f, 2.25f);
        k.Block(new Vector3(0, 0.8f, 0), new Vector3(1.7f, 0.55f, 2.2f), Dark, 0.14f);
        Part(root.transform, "Body", Vector3.zero, k);
        var u = new MeshKit();
        u.Cylinder(new Vector3(0, 0.05f, 0), new Vector3(0, 0.25f, 0), 0.95f, 0.95f, 18, Dark);
        u.Block(new Vector3(0, 0.42f, -0.35f), new Vector3(2.35f, 0.36f, 3.2f), Paint, 0.1f);
        u.Prism(P(-2.0f, 0.55f, 0.35f, 0.55f, 0.35f, 1.35f, -1.5f, 1.45f, -2.0f, 1.25f), -0.05f, 1.17f, Paint);
        u.Block(new Vector3(0, 0.75f, -2.1f), new Vector3(2.4f, 0.95f, 0.6f), PaintDark, 0.28f);   // contrapeso
        Stripes(u, new Vector3(0, 0.62f, -2.43f), 1.9f, 0.22f);
        for (int i = 0; i < 6; i++) u.Block(new Vector3(1.19f, 1.0f, -1.5f + i * 0.18f), new Vector3(0.04f, 0.5f, 0.07f), Dark, 0.01f);
        Cab(u, new Vector3(-0.65f, 0.58f, 0.6f), 1.0f, 1.45f, 1.65f);
        Exhaust(u, new Vector3(0.7f, 1.25f, -1.2f));
        Railing(u, new Vector3(1.12f, 1.4f, -1.4f), new Vector3(1.12f, 1.4f, -0.6f), new Vector3(1.12f, 1.4f, 0.25f));
        var turret = Part(root.transform, "Turret", new Vector3(0, 1.25f, 0), u);
        var a = new MeshKit();
        var knee = new Vector3(0, 1.75f, 1.05f);
        var elbow = new Vector3(0, 2.2f, 2.3f);
        var wrist = new Vector3(0, -0.25f, 3.5f);
        a.Beam(Vector3.zero, knee, 0.44f, Paint);
        a.Beam(knee, elbow, 0.38f, Paint);
        a.Beam(elbow + new Vector3(0, 0.25f, -0.25f), wrist, 0.3f, Paint);
        a.Block(knee, new Vector3(0.52f, 0.52f, 0.52f), Paint, 0.18f);
        a.Block(elbow, new Vector3(0.5f, 0.3f, 0.3f), Dark, 0.1f);
        Ram(a, new Vector3(0, -0.2f, 0.65f), new Vector3(0, 1.45f, 1.35f), 0.13f);
        Ram(a, knee + new Vector3(0, 0.38f, 0), elbow + new Vector3(0, 0.45f, -0.35f), 0.1f);
        Ram(a, elbow + new Vector3(0, -0.15f, 0.4f), new Vector3(0, 0.15f, 3.65f), 0.09f);
        Bucket(a, new Vector3(0, -1.0f, 3.1f), 1.35f, 0.95f, Paint);
        var boom = Part(turret.transform, "Boom", new Vector3(0.35f, 0.55f, 0.75f), a);
        Heap(boom.transform, new Vector3(0, -0.9f, 3.6f), new Vector3(1.2f, 0.7f, 0.9f), 91);
        return Save(root);
    }

    static GameObject Roller()
    {
        var root = new GameObject("Compactadora");
        var k = new MeshKit();
        k.Prism(P(-2.45f, 0.95f, -0.55f, 0.95f, -0.55f, 2.05f, -2.05f, 2.05f, -2.45f, 1.65f), -0.9f, 0.9f, Paint);
        Grille(k, 1.5f, -2.47f, 0.95f);
        k.Block(new Vector3(0, 0.95f, 0.1f), new Vector3(1.3f, 0.5f, 2.2f), Dark, 0.14f);
        Cab(k, new Vector3(0, 1.25f, 0f), 1.55f, 1.35f, 1.9f);
        Exhaust(k, new Vector3(0.5f, 2.0f, -1.2f));
        for (int s = -1; s <= 1; s += 2)
        {
            k.Beam(new Vector3(s * 1.52f, 1.0f, 2.0f), new Vector3(s * 1.52f, 1.85f, 2.0f), 0.18f, Paint);
            k.Beam(new Vector3(s * 1.52f, 1.75f, 2.0f), new Vector3(s * 0.6f, 1.5f, 0.6f), 0.22f, Paint);
            Steps(k, s * 0.95f, 1.15f, -0.1f);
            Railing(k, new Vector3(s * 0.88f, 2.05f, -2.0f), new Vector3(s * 0.88f, 2.05f, -0.75f));
        }
        k.Block(new Vector3(0, 1.88f, 2.0f), new Vector3(3.2f, 0.2f, 0.95f), Paint, 0.07f);
        Stripes(k, new Vector3(0, 1.88f, 2.5f), 3.0f, 0.18f);
        Part(root.transform, "Body", Vector3.zero, k);
        var d = new MeshKit();
        d.Revolve(Vector3.zero, new[] { new Vector2(-1.4f, 0.001f), new Vector2(-1.4f, 0.8f), new Vector2(-1.3f, 0.9f), new Vector2(1.3f, 0.9f), new Vector2(1.4f, 0.8f), new Vector2(1.4f, 0.001f) }, 24, Metal);
        for (int i = 0; i < 16; i++)
            for (float x = -1.1f; x <= 1.11f; x += 0.55f)
            {
                float a = i * Mathf.PI / 8 + x;
                var rot = Quaternion.Euler(-a * 57.2958f, 0, 0);
                d.Block(new Vector3(x, 0, 0) + rot * Vector3.up * 0.92f, new Vector3(0.18f, 0.08f, 0.14f), Dark, 0.02f, rot);
            }
        for (int s = -1; s <= 1; s += 2) d.Cylinder(new Vector3(s * 1.38f, 0, 0), new Vector3(s * 1.5f, 0, 0), 0.35f, 0.24f, 10, Paint);
        Part(root.transform, "WheelDrum", new Vector3(0, 0.96f, 2.0f), d);
        for (int s = -1; s <= 1; s += 2) Tire(root.transform, "WheelB" + s, new Vector3(s * 1.15f, 0.82f, -1.5f), 0.82f, 0.6f);
        return Save(root);
    }

    // ---------- Operario ----------
    static GameObject Worker()
    {
        var root = new GameObject("Operario");
        Color skin = new Color(0.72f, 0.48f, 0.34f), shirt = new Color(0.22f, 0.27f, 0.42f), pants = new Color(0.36f, 0.30f, 0.24f);
        var k = new MeshKit();
        k.Box(new Vector3(0, 1.22f, 0), new Vector3(0.52f, 0.66f, 0.3f), shirt, 0.09f);
        k.Box(new Vector3(0, 1.25f, 0), new Vector3(0.55f, 0.5f, 0.33f), Accent, 0.07f);            // chaleco
        k.Box(new Vector3(0, 1.17f, 0), new Vector3(0.56f, 0.07f, 0.34f), Lamp, 0.01f);             // reflectante
        k.Box(new Vector3(0, 0.89f, 0), new Vector3(0.5f, 0.1f, 0.31f), Dark, 0.02f);
        k.Cylinder(new Vector3(0, 1.52f, 0), new Vector3(0, 1.62f, 0), 0.08f, 0.08f, 8, skin);
        k.Box(new Vector3(0, 1.75f, 0), new Vector3(0.3f, 0.3f, 0.28f), skin, 0.08f);
        for (int s = -1; s <= 1; s += 2) k.Box(new Vector3(s * 0.07f, 1.77f, 0.145f), new Vector3(0.045f, 0.045f, 0.02f), Dark, 0.005f);
        k.Box(new Vector3(0, 1.72f, 0.16f), new Vector3(0.05f, 0.09f, 0.05f), skin, 0.01f);
        k.Cylinder(new Vector3(0, 1.86f, 0), new Vector3(0, 1.93f, 0), 0.24f, 0.22f, 12, Paint2);   // casco
        k.Cylinder(new Vector3(0, 1.93f, 0), new Vector3(0, 2.06f, 0), 0.18f, 0.08f, 12, Paint2);
        Part(root.transform, "Body", Vector3.zero, k);
        for (int s = -1; s <= 1; s += 2)
        {
            var leg = new MeshKit();
            leg.Box(new Vector3(0, -0.34f, 0), new Vector3(0.2f, 0.7f, 0.22f), pants, 0.05f);
            leg.Box(new Vector3(0, -0.77f, 0.05f), new Vector3(0.23f, 0.18f, 0.34f), Dark, 0.05f);
            Part(root.transform, s < 0 ? "LegL" : "LegR", new Vector3(s * 0.13f, 0.86f, 0), leg);
            var arm = new MeshKit();
            arm.Box(new Vector3(0, -0.22f, 0), new Vector3(0.15f, 0.5f, 0.17f), shirt, 0.05f);
            arm.Box(new Vector3(0, -0.5f, 0), new Vector3(0.12f, 0.16f, 0.13f), skin, 0.03f);
            arm.Box(new Vector3(0, -0.62f, 0), new Vector3(0.15f, 0.14f, 0.16f), Paint, 0.04f);      // guante
            Part(root.transform, s < 0 ? "ArmL" : "ArmR", new Vector3(s * 0.35f, 1.5f, 0), arm);
        }
        return Save(root);
    }

    // ---------- Materiales sueltos y explosivos ----------
    static GameObject[] Stones(string name, Color a, Color b)
    {
        var r = new GameObject[3];
        for (int i = 0; i < 3; i++)
        {
            var go = new GameObject(name + i);
            var k = new MeshKit();
            k.Rock(new Vector3(0, 0.35f, 0), new Vector3(0.6f, 0.42f + i * 0.08f, 0.55f), 11 + i * 7, a, b);
            if (i == 2) k.Rock(new Vector3(0.5f, 0.2f, 0.2f), Vector3.one * 0.28f, 5, b, a);
            Part(go.transform, "Mesh", Vector3.zero, k);
            r[i] = Save(go);
        }
        return r;
    }

    static GameObject DirtPile()
    {
        var go = new GameObject("DirtPile");
        var k = new MeshKit();
        Color a = new Color(0.55f, 0.35f, 0.2f), b = new Color(0.68f, 0.47f, 0.27f);
        k.Cylinder(Vector3.zero, new Vector3(0, 0.4f, 0), 0.95f, 0.5f, 9, a);
        k.Cylinder(new Vector3(0, 0.4f, 0), new Vector3(0.05f, 0.75f, 0.03f), 0.5f, 0.05f, 9, b);
        for (int i = 0; i < 6; i++)
            k.Rock(new Vector3(Mathf.Cos(i) * 0.75f, 0.1f, Mathf.Sin(i) * 0.75f), Vector3.one * 0.18f, i + 30, b, a);
        Part(go.transform, "Mesh", Vector3.zero, k);
        return Save(go);
    }

    static GameObject Dynamite()
    {
        var go = new GameObject("Dynamite");
        var k = new MeshKit();
        var red = new Color(0.85f, 0.12f, 0.1f);
        foreach (var p in new[] { new Vector3(-0.1f, 0, 0), new Vector3(0.1f, 0, 0), new Vector3(0, 0, 0.16f) })
            k.Cylinder(p, p + Vector3.up * 0.75f, 0.1f, 0.1f, 10, red);
        k.Cylinder(new Vector3(0, 0.32f, 0.05f), new Vector3(0, 0.44f, 0.05f), 0.23f, 0.23f, 12, Dark);
        k.Beam(new Vector3(0, 0.75f, 0.05f), new Vector3(0.18f, 1.05f, 0.05f), 0.04f, Paint2);
        Part(go.transform, "Mesh", Vector3.zero, k);
        return Save(go);
    }

    static GameObject Hole()
    {
        var go = new GameObject("DrillHole");
        var k = new MeshKit();
        k.Cylinder(new Vector3(0, 0.02f, 0), new Vector3(0, 0.08f, 0), 0.34f, 0.34f, 12, new Color(0.03f, 0.02f, 0.02f));
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4;
            k.Rock(new Vector3(Mathf.Cos(a) * 0.45f, 0.06f, Mathf.Sin(a) * 0.45f), Vector3.one * 0.13f, i, Metal, Dark);
        }
        Part(go.transform, "Mesh", Vector3.zero, k);
        return Save(go);
    }

    // ---------- Escenario ----------
    static void Scenery(string name, MeshKit k, float radius, bool fellable)
    {
        var go = new GameObject(name);
        Part(go.transform, "Mesh", Vector3.zero, k);
        var o = go.AddComponent<Obstacle>();
        o.radius = radius;
        o.fellable = fellable;
        Save(go);
    }

    // ---------- Vegetación y rocas (modelos CC0 de Kenney Nature Kit) ----------
    const string Kenney = "Assets/ThirdParty/Kenney/";

    // Importa un FBX y lo convierte en una malla con color por vértice, apoyada en el suelo.
    static MeshKit Import(string file, float height, float width, System.Func<Color, Color> paint)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(Kenney + file + ".fbx");
        if (src == null) throw new System.Exception("Falta el modelo " + file);
        var go = (GameObject)Object.Instantiate(src);
        go.transform.position = Vector3.zero;
        var tris = new System.Collections.Generic.List<Vector3>();
        var cols = new System.Collections.Generic.List<Color>();
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
        {
            var mesh = mf.sharedMesh;
            var verts = mesh.vertices;
            var mats = mf.GetComponent<MeshRenderer>().sharedMaterials;
            var m = mf.transform.localToWorldMatrix;
            bool flip = m.determinant < 0;
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                var index = mesh.GetTriangles(sub);
                var mat = mats[Mathf.Min(sub, mats.Length - 1)];
                var col = paint(mat != null && mat.HasProperty("_Color") ? mat.color : Color.gray);
                col.a = 1f;
                for (int i = 0; i < index.Length; i += 3)
                {
                    tris.Add(m.MultiplyPoint3x4(verts[index[i]]));
                    tris.Add(m.MultiplyPoint3x4(verts[index[flip ? i + 2 : i + 1]]));
                    tris.Add(m.MultiplyPoint3x4(verts[index[flip ? i + 1 : i + 2]]));
                    cols.Add(col);
                }
            }
        }
        Object.DestroyImmediate(go);
        if (tris.Count == 0) throw new System.Exception("Modelo vacío " + file);
        var box = new Bounds(tris[0], Vector3.zero);
        foreach (var p in tris) box.Encapsulate(p);
        float scale = height > 0 ? height / Mathf.Max(0.001f, box.size.y) : width / Mathf.Max(0.001f, Mathf.Max(box.size.x, box.size.z));
        var origin = new Vector3(box.center.x, box.min.y, box.center.z);
        var kit = new MeshKit();
        for (int i = 0; i < tris.Count; i += 3)
            kit.Raw((tris[i] - origin) * scale, (tris[i + 1] - origin) * scale, (tris[i + 2] - origin) * scale, cols[i / 3]);
        return kit;
    }

    // Colores del kit llevados a una paleta de bosque más natural
    static System.Func<Color, Color> Forest(Color leaf)
    {
        return c =>
        {
            float light = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
            if (c.g > c.r * 1.12f) return leaf * (0.65f + light * 0.6f);
            if (c.r > 0.75f && c.g > 0.35f && c.b < 0.4f) return Color.Lerp(c, new Color(0.80f, 0.45f, 0.12f), 0.6f);
            return c * 0.82f;
        };
    }

    static Color Stone(Color c)
    {
        float light = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
        return Color.Lerp(new Color(0.34f, 0.34f, 0.38f), new Color(0.62f, 0.60f, 0.60f), Mathf.Clamp01((light - 0.35f) * 2f));
    }

    static void Vegetation()
    {
        Color pine = new Color(0.12f, 0.33f, 0.21f), pine2 = new Color(0.17f, 0.40f, 0.20f);
        Color leaf = new Color(0.30f, 0.47f, 0.15f), autumn = new Color(0.82f, 0.50f, 0.10f);
        string[] pines = { "tree_pineTallA_detailed", "tree_pineTallC_detailed", "tree_pineRoundA", "tree_pineRoundC", "tree_pineDefaultA", "tree_pineDefaultB" };
        for (int i = 0; i < pines.Length; i++) Scenery("Pine" + i, Import(pines[i], 6.2f - (i % 3) * 0.6f, 0, Forest(i % 2 == 0 ? pine : pine2)), 0.6f, true);
        string[] leafy = { "tree_detailed", "tree_oak", "tree_default", "tree_fat" };
        for (int i = 0; i < leafy.Length; i++) Scenery("Leaf" + i, Import(leafy[i], 4.6f, 0, Forest(i == 1 ? autumn : leaf)), 0.6f, true);
        string[] rocks = { "rock_largeA", "rock_largeC", "rock_largeE" };
        for (int i = 0; i < rocks.Length; i++) Scenery("Boulder" + i, Import(rocks[i], 0, 3.2f, Stone), 1.4f, false);
        Decor("Grass0", Import("grass", 0.45f, 0, Forest(new Color(0.34f, 0.52f, 0.17f))));
        Decor("Grass1", Import("grass_large", 0.6f, 0, Forest(new Color(0.40f, 0.52f, 0.16f))));
        Decor("Bush", Import("plant_bushLarge", 1.0f, 0, Forest(new Color(0.22f, 0.40f, 0.16f))));
        Decor("Flower0", Import("flower_yellowA", 0.55f, 0, c => c * 0.9f));
        Decor("Flower1", Import("flower_redA", 0.55f, 0, c => c * 0.9f));
        Decor("Log", Import("log_large", 0, 2.6f, c => c * 0.8f));
        Decor("Stump", Import("stump_old", 0, 1.1f, c => c * 0.8f));
        Decor("Pebbles", Import("rock_smallB", 0, 1.0f, Stone));
    }

    static void Decor(string name, MeshKit k)
    {
        var go = new GameObject(name);
        var mesh = Part(go.transform, "Mesh", Vector3.zero, k);
        mesh.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.AddComponent<Decor>();
        Save(go);
    }

    static void CrusherModel(string name, Color color)
    {
        var go = new GameObject(name);
        var k = new MeshKit();
        foreach (float x in new[] { -1.4f, 1.4f })
            foreach (float z in new[] { -1.1f, 1.1f }) k.Beam(new Vector3(x, 0, z), new Vector3(x * 0.8f, 2.0f, z * 0.8f), 0.28f, Dark);
        k.Box(new Vector3(0, 2.3f, 0), new Vector3(3.0f, 1.1f, 2.4f), color, 0.2f);
        // Tolva abierta en forma de embudo
        var inside = new Vector3(0, 3.5f, 0);
        var lo = new[] { new Vector3(-1.1f, 2.85f, -0.9f), new Vector3(1.1f, 2.85f, -0.9f), new Vector3(1.1f, 2.85f, 0.9f), new Vector3(-1.1f, 2.85f, 0.9f) };
        var hi = new[] { new Vector3(-2.0f, 4.1f, -1.7f), new Vector3(2.0f, 4.1f, -1.7f), new Vector3(2.0f, 4.1f, 1.7f), new Vector3(-2.0f, 4.1f, 1.7f) };
        for (int i = 0; i < 4; i++)
        {
            int j = (i + 1) % 4;
            k.Quad(lo[i], lo[j], hi[j], hi[i], color, inside);
            k.Quad(lo[i], lo[j], hi[j], hi[i], Dark, (lo[i] + hi[j]) * 0.5f * 3f - inside * 2f);   // cara interior
            k.Beam(hi[i], hi[j], 0.2f, Paint2);
        }
        k.Beam(new Vector3(1.5f, 1.9f, 0), new Vector3(4.6f, 0.6f, 0), 0.5f, Rubber);   // cinta de salida
        k.Beam(new Vector3(3.2f, 0, 0), new Vector3(3.2f, 1.1f, 0), 0.2f, Metal);
        k.Rock(new Vector3(5.1f, 0.3f, 0), new Vector3(1.0f, 0.6f, 1.0f), 77, Metal, Dark);
        Part(go.transform, "Mesh", Vector3.zero, k);
        var d = new MeshKit();
        d.Cylinder(new Vector3(-1.7f, 0, 0), new Vector3(1.7f, 0, 0), 0.42f, 0.42f, 8, Metal);
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4;
            var off = new Vector3(0, Mathf.Sin(a), Mathf.Cos(a)) * 0.45f;
            d.Beam(off + Vector3.left * 1.65f, off + Vector3.right * 1.65f, 0.12f, Accent);
        }
        Part(go.transform, "Drum", new Vector3(0, 2.3f, 1.3f), d);
        go.AddComponent<Obstacle>().radius = 2.2f;
        var c = go.AddComponent<Crusher>();
        c.gold = name == "GoldWasher";
        Save(go);
    }

    static void Cabin()
    {
        var k = new MeshKit();
        k.Box(new Vector3(0, 1.3f, 0), new Vector3(3.2f, 2.6f, 5f), Paint2);
        k.Box(new Vector3(0, 2.75f, 0), new Vector3(3.6f, 0.3f, 5.4f), Accent, 0.1f);
        k.Box(new Vector3(1.62f, 1.0f, -1.2f), new Vector3(0.08f, 2.0f, 1.0f), Dark, 0.02f);
        for (int i = 0; i < 2; i++) k.Box(new Vector3(1.62f, 1.6f, 0.4f + i * 1.3f), new Vector3(0.08f, 0.9f, 0.95f), Glass, 0.02f);
        Scenery("Cabin", k, 2.6f, false);
    }

    static void LightTower()
    {
        var k = new MeshKit();
        k.Block(new Vector3(0, 0.6f, 0), new Vector3(1.4f, 1.0f, 2.0f), Paint, 0.22f);
        k.Cylinder(new Vector3(0, 1f, 0), new Vector3(0, 7f, 0), 0.14f, 0.1f, 8, Metal);
        k.Box(new Vector3(0, 7f, 0), new Vector3(2.0f, 0.12f, 0.2f), Dark);
        for (int i = 0; i < 4; i++) k.Box(new Vector3(-0.75f + i * 0.5f, 7.25f, 0), new Vector3(0.4f, 0.35f, 0.25f), Lamp, 0.05f);
        Scenery("LightTower", k, 1.1f, false);
    }

    static void Platform()
    {
        var go = new GameObject("Platform");
        var k = new MeshKit();
        k.Cylinder(new Vector3(0, -0.4f, 0), new Vector3(0, 0.03f, 0), 4.3f, 4.1f, 32, Dark);
        k.Cylinder(new Vector3(0, 0f, 0), new Vector3(0, 0.05f, 0), 3.7f, 3.7f, 32, new Color(0.55f, 0.57f, 0.62f));
        for (int i = 0; i < 16; i++)
        {
            float a = i * Mathf.PI / 8;
            k.Box(new Vector3(Mathf.Cos(a) * 3.9f, 0.04f, Mathf.Sin(a) * 3.9f), new Vector3(0.35f, 0.04f, 0.35f), Accent, 0.01f);
        }
        Part(go.transform, "Mesh", Vector3.zero, k);
        Save(go);
    }
}

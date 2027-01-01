using System.IO;
using UnityEditor;
using UnityEngine;

// Genera todas las mallas, materiales y prefabs del juego y los guarda como assets.
public static class Modeler3D
{
    const string Root = "Assets/Generated";
    public const string AssetsPath = Root + "/GameAssets.asset";
    public const string Prefabs = "Assets/Prefabs";

    static readonly Color Paint = new Color(0.07f, 0.55f, 0.56f);   // turquesa de la flota
    static readonly Color Paint2 = new Color(0.94f, 0.91f, 0.82f);  // crema
    static readonly Color Accent = new Color(0.94f, 0.36f, 0.24f);  // coral
    static readonly Color Dark = new Color(0.12f, 0.13f, 0.16f);
    static readonly Color Metal = new Color(0.45f, 0.48f, 0.53f);
    static readonly Color Glass = new Color(0.30f, 0.52f, 0.72f);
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
        assets.bridge = BridgeDeck();
        PineTree(); AutumnTree(); Boulder(); CrusherModel("Crusher", Paint); CrusherModel("GoldWasher", new Color(0.88f, 0.66f, 0.14f));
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
    static void Wheel(Transform parent, string name, Vector3 pos, float r, float width)
    {
        var k = new MeshKit();
        float w = width * 0.5f, s = Mathf.Sign(pos.x);
        k.Cylinder(new Vector3(-w, 0, 0), new Vector3(w, 0, 0), r, r, 14, Rubber);
        for (int i = 0; i < 14; i++)
        {
            float a = i * Mathf.PI * 2 / 14;
            var d = new Vector3(0, Mathf.Sin(a), Mathf.Cos(a)) * r;
            k.Beam(d + Vector3.left * w, d + Vector3.right * w, r * 0.16f, Dark);
        }
        k.Cylinder(new Vector3(s * w, 0, 0), new Vector3(s * (w + 0.08f), 0, 0), r * 0.58f, r * 0.5f, 10, Paint2);
        k.Cylinder(new Vector3(s * (w + 0.06f), 0, 0), new Vector3(s * (w + 0.18f), 0, 0), r * 0.2f, r * 0.14f, 8, Accent);
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.PI / 3;
            k.Box(new Vector3(s * (w + 0.1f), Mathf.Sin(a) * r * 0.36f, Mathf.Cos(a) * r * 0.36f), Vector3.one * 0.09f, Dark, 0.02f);
        }
        Part(parent, name, pos, k);
    }

    static void Tracks(MeshKit k, float x, float halfLen)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            float cx = side * x;
            k.Prism(P(-halfLen, 0.25f, -halfLen + 0.5f, 0f, halfLen - 0.5f, 0f, halfLen, 0.4f, halfLen - 0.6f, 1.05f, -halfLen + 0.4f, 0.95f), cx - 0.35f, cx + 0.35f, Rubber);
            for (float z = -halfLen + 0.4f; z < halfLen - 0.3f; z += 0.36f)
                k.Box(new Vector3(cx, 0.02f, z), new Vector3(0.82f, 0.1f, 0.2f), Dark, 0.02f);
            for (int i = 0; i < 4; i++)
            {
                float z = -halfLen + 0.55f + i * (halfLen * 2 - 1.15f) / 3f;
                float r = i == 0 || i == 3 ? 0.4f : 0.28f;
                k.Cylinder(new Vector3(cx + side * 0.3f, 0.45f, z), new Vector3(cx + side * 0.42f, 0.45f, z), r, r * 0.9f, 10, Metal);
                k.Cylinder(new Vector3(cx + side * 0.4f, 0.45f, z), new Vector3(cx + side * 0.47f, 0.45f, z), r * 0.4f, r * 0.3f, 8, Accent);
            }
            k.Box(new Vector3(cx, 1.12f, 0), new Vector3(0.9f, 0.1f, halfLen * 1.6f), Paint, 0.03f);
        }
    }

    static void Cab(MeshKit k, Vector3 b, float w, float len, float h)
    {
        float z0 = b.z - len * 0.5f, z1 = b.z + len * 0.5f, x = w * 0.5f;
        k.Box(b + new Vector3(0, 0.2f, 0), new Vector3(w + 0.08f, 0.4f, len + 0.08f), Paint);
        k.Prism(P(z0 + 0.06f, b.y + 0.4f, z1 - 0.06f, b.y + 0.4f, z1 - 0.35f, b.y + h, z0 + 0.06f, b.y + h), b.x - x + 0.06f, b.x + x - 0.06f, Glass);
        for (int s = -1; s <= 1; s += 2)
        {
            float px = b.x + s * (x - 0.04f);
            k.Beam(new Vector3(px, b.y + 0.35f, z0 + 0.08f), new Vector3(px, b.y + h, z0 + 0.08f), 0.13f, Dark);
            k.Beam(new Vector3(px, b.y + 0.35f, z1 - 0.08f), new Vector3(px, b.y + h, z1 - 0.37f), 0.13f, Dark);
            k.Beam(new Vector3(px, b.y + 0.35f, b.z - 0.1f), new Vector3(px, b.y + h, b.z - 0.1f), 0.09f, Dark);
            k.Box(new Vector3(b.x + s * x * 0.6f, b.y + h + 0.1f, z1 - 0.3f), new Vector3(0.24f, 0.14f, 0.1f), Lamp, 0.03f);
        }
        k.Box(new Vector3(b.x, b.y + h + 0.1f, b.z - 0.15f), new Vector3(w + 0.22f, 0.2f, len), Paint2, 0.09f);
        k.Cylinder(new Vector3(b.x, b.y + h + 0.2f, z0 + 0.3f), new Vector3(b.x, b.y + h + 0.42f, z0 + 0.3f), 0.14f, 0.08f, 8, Accent);
    }

    static void Grille(MeshKit k, float y, float z, float w)
    {
        for (int i = 0; i < 5; i++) k.Box(new Vector3(0, y - 0.28f + i * 0.14f, z), new Vector3(w, 0.06f, 0.08f), Dark, 0.01f);
        for (int s = -1; s <= 1; s += 2) k.Box(new Vector3(s * (w * 0.5f + 0.14f), y + 0.2f, z), new Vector3(0.18f, 0.18f, 0.1f), Lamp, 0.04f);
    }

    static void Exhaust(MeshKit k, Vector3 p)
    {
        k.Cylinder(p, p + Vector3.up * 1.1f, 0.13f, 0.13f, 8, Dark);
        k.Cylinder(p + Vector3.up * 1.05f, p + new Vector3(0, 1.35f, -0.12f), 0.16f, 0.14f, 8, Metal);
    }

    // Cuchara / pala: fondo, respaldo, laterales y dientes
    static void Bucket(MeshKit k, Vector3 o, float w, float size, Color col)
    {
        float x = w * 0.5f;
        k.Prism(P(o.z, o.y, o.z + size, o.y, o.z + size, o.y + 0.08f, o.z, o.y + 0.14f), o.x - x, o.x + x, col);
        k.Prism(P(o.z - 0.12f, o.y, o.z + 0.05f, o.y, o.z + 0.12f, o.y + size * 0.85f, o.z - 0.02f, o.y + size * 0.85f), o.x - x, o.x + x, col);
        for (int s = -1; s <= 1; s += 2)
            k.Prism(P(o.z, o.y, o.z + size, o.y, o.z + size * 0.35f, o.y + size * 0.8f, o.z, o.y + size * 0.85f), o.x + s * x - 0.06f, o.x + s * x + 0.06f, col);
        for (float tx = -x + 0.2f; tx <= x - 0.1f; tx += 0.38f)
            k.Prism(P(o.z + size, o.y, o.z + size + 0.28f, o.y, o.z + size, o.y + 0.1f), o.x + tx - 0.07f, o.x + tx + 0.07f, Metal);
    }

    // ---------- Vehículos ----------
    static GameObject Dozer()
    {
        var root = new GameObject("Topadora");
        var k = new MeshKit();
        Tracks(k, 1.15f, 2.1f);
        k.Box(new Vector3(0, 0.9f, -0.1f), new Vector3(1.6f, 0.6f, 3.4f), Dark);
        k.Prism(P(0.1f, 1.15f, 2.1f, 1.15f, 2.1f, 2.0f, 1.8f, 2.25f, 0.1f, 2.4f), -0.72f, 0.72f, Paint);
        Grille(k, 1.65f, 2.12f, 0.95f);
        for (int s = -1; s <= 1; s += 2)
            for (int i = 0; i < 5; i++) k.Box(new Vector3(s * 0.74f, 1.75f, 0.6f + i * 0.24f), new Vector3(0.06f, 0.6f, 0.1f), Dark, 0.01f);
        k.Box(new Vector3(0, 1.5f, -0.9f), new Vector3(2.0f, 0.5f, 1.9f), Paint);
        Cab(k, new Vector3(0, 1.7f, -0.9f), 1.6f, 1.6f, 1.7f);
        Exhaust(k, new Vector3(0.45f, 2.2f, 0.4f));
        k.Beam(new Vector3(0, 1.3f, -1.9f), new Vector3(0, 0.4f, -2.7f), 0.28f, Dark);
        Part(root.transform, "Body", Vector3.zero, k);

        var blade = new MeshKit();
        // Hoja curva en tres facetas
        blade.Prism(P(3.0f, 0.05f, 3.3f, 0.05f, 3.05f, 0.65f, 2.85f, 0.65f), -1.9f, 1.9f, Paint);
        blade.Prism(P(2.85f, 0.65f, 3.05f, 0.65f, 3.05f, 1.15f, 2.85f, 1.15f), -1.9f, 1.9f, Paint);
        blade.Prism(P(2.85f, 1.15f, 3.05f, 1.15f, 3.3f, 1.65f, 3.1f, 1.65f), -1.9f, 1.9f, Paint);
        blade.Box(new Vector3(0, 0.12f, 3.3f), new Vector3(3.9f, 0.2f, 0.14f), Metal, 0.03f);
        for (int i = -5; i <= 5; i++) blade.Box(new Vector3(i * 0.33f, 0.12f, 3.38f), new Vector3(0.08f, 0.08f, 0.05f), Dark, 0.01f);
        for (int s = -1; s <= 1; s += 2)
        {
            blade.Box(new Vector3(s * 1.93f, 0.85f, 3.1f), new Vector3(0.14f, 1.6f, 0.5f), Paint2);
            blade.Beam(new Vector3(s * 1.55f, 0.55f, 0.2f), new Vector3(s * 1.7f, 0.6f, 2.95f), 0.24f, Dark);
            blade.Beam(new Vector3(s * 0.6f, 1.6f, 1.9f), new Vector3(s * 0.9f, 0.95f, 2.9f), 0.13f, Metal);
        }
        Part(root.transform, "Tool", new Vector3(0, 0.25f, 0), blade);
        return Save(root);
    }

    static GameObject Loader()
    {
        var root = new GameObject("Cargadora");
        var k = new MeshKit();
        k.Box(new Vector3(0, 1.05f, -0.1f), new Vector3(1.5f, 0.55f, 4.0f), Dark);
        k.Prism(P(-2.4f, 1.2f, -0.9f, 1.2f, -0.9f, 2.25f, -2.0f, 2.2f, -2.4f, 1.9f), -0.95f, 0.95f, Paint);
        Grille(k, 1.65f, -2.42f, 1.1f);
        k.Box(new Vector3(0, 0.95f, -2.45f), new Vector3(2.1f, 0.45f, 0.4f), Accent);
        Cab(k, new Vector3(0, 1.35f, -0.15f), 1.65f, 1.5f, 2.0f);
        Exhaust(k, new Vector3(-0.55f, 2.1f, -1.4f));
        for (int s = -1; s <= 1; s += 2)
            foreach (float z in new[] { 1.35f, -1.45f })
                k.Prism(P(z - 0.9f, 1.25f, z + 0.9f, 1.25f, z + 0.55f, 1.65f, z - 0.55f, 1.65f), s * 1.25f - 0.38f, s * 1.25f + 0.38f, Paint);
        Part(root.transform, "Body", Vector3.zero, k);
        for (int s = -1; s <= 1; s += 2)
        {
            Wheel(root.transform, "WheelF" + s, new Vector3(s * 1.25f, 0.8f, 1.35f), 0.8f, 0.6f);
            Wheel(root.transform, "WheelB" + s, new Vector3(s * 1.25f, 0.8f, -1.45f), 0.8f, 0.6f);
        }
        var t = new MeshKit();
        // Coordenadas relativas al pivote del brazo (0, 1.6, 0.7)
        for (int s = -1; s <= 1; s += 2)
        {
            t.Beam(new Vector3(s * 0.65f, 0.1f, 0), new Vector3(s * 0.75f, -0.35f, 1.6f), 0.26f, Paint);
            t.Beam(new Vector3(s * 0.75f, -0.35f, 1.6f), new Vector3(s * 0.75f, -1.1f, 2.25f), 0.24f, Paint);
            t.Beam(new Vector3(s * 0.3f, -0.4f, 0.2f), new Vector3(s * 0.5f, -0.45f, 1.5f), 0.13f, Metal);
        }
        Bucket(t, new Vector3(0, -1.45f, 2.35f), 3.0f, 1.15f, Dark);
        Part(root.transform, "Tool", new Vector3(0, 1.6f, 0.7f), t);
        return Save(root);
    }

    static GameObject Hauler()
    {
        var root = new GameObject("Volquete");
        var k = new MeshKit();
        k.Box(new Vector3(0, 1.05f, -0.3f), new Vector3(1.3f, 0.45f, 5.4f), Dark);
        k.Prism(P(1.7f, 1.2f, 3.2f, 1.2f, 3.15f, 1.9f, 2.6f, 2.15f, 1.7f, 2.15f), -1.0f, 1.0f, Paint);
        Grille(k, 1.6f, 3.22f, 1.2f);
        Cab(k, new Vector3(0, 1.3f, 1.35f), 1.6f, 1.3f, 1.9f);
        Exhaust(k, new Vector3(0.95f, 1.8f, 0.6f));
        k.Box(new Vector3(0, 0.95f, 3.25f), new Vector3(2.4f, 0.4f, 0.3f), Accent);
        Part(root.transform, "Body", Vector3.zero, k);
        int i = 0;
        foreach (float z in new[] { 2.2f, -0.9f, -2.5f })
            for (int s = -1; s <= 1; s += 2) Wheel(root.transform, "Wheel" + (i++), new Vector3(s * 1.2f, 0.75f, z), 0.75f, 0.55f);
        var b = new MeshKit();
        // Caja volquete, pivote trasero (0, 1.4, -3)
        b.Prism(P(0.2f, 0f, 3.3f, 0f, 3.5f, 0.15f, 0f, 0.25f), -1.4f, 1.4f, Paint);
        for (int s = -1; s <= 1; s += 2)
        {
            b.Prism(P(0f, 0.15f, 3.4f, 0.1f, 3.7f, 1.35f, -0.4f, 1.2f), s * 1.4f - 0.08f, s * 1.4f + 0.08f, Paint);
            for (float z = 0.4f; z < 3.3f; z += 0.7f) b.Box(new Vector3(s * 1.5f, 0.7f, z), new Vector3(0.1f, 1.0f, 0.12f), Paint2, 0.02f);
        }
        b.Prism(P(3.35f, 0.1f, 3.55f, 0.1f, 3.85f, 1.65f, 3.65f, 1.65f), -1.45f, 1.45f, Paint);
        Part(root.transform, "Bed", new Vector3(0, 1.4f, -3.0f), b);
        return Save(root);
    }

    static GameObject Excavator()
    {
        var root = new GameObject("Excavadora");
        var k = new MeshKit();
        Tracks(k, 1.15f, 2.2f);
        k.Box(new Vector3(0, 0.8f, 0), new Vector3(1.7f, 0.55f, 2.2f), Dark);
        Part(root.transform, "Body", Vector3.zero, k);
        var u = new MeshKit();
        u.Cylinder(new Vector3(0, -0.15f, 0), new Vector3(0, 0.1f, 0), 0.95f, 0.95f, 14, Metal);
        u.Prism(P(-2.1f, 0.1f, 1.3f, 0.1f, 1.3f, 0.8f, -1.6f, 1.25f, -2.1f, 1.0f), -1.2f, 1.2f, Paint);
        u.Box(new Vector3(0, 0.55f, -2.15f), new Vector3(2.5f, 0.85f, 0.5f), Dark, 0.2f);
        Cab(u, new Vector3(-0.65f, 0.6f, 0.65f), 0.95f, 1.35f, 1.7f);
        Exhaust(u, new Vector3(0.7f, 1.0f, -1.2f));
        var turret = Part(root.transform, "Turret", new Vector3(0, 1.25f, 0), u);
        var a = new MeshKit();
        var elbow = new Vector3(0, 2.1f, 1.9f);
        var wrist = new Vector3(0, -0.3f, 3.5f);
        a.Beam(Vector3.zero, elbow, 0.42f, Paint);
        a.Beam(elbow, wrist, 0.32f, Paint);
        a.Beam(new Vector3(0, -0.2f, 0.6f), new Vector3(0, 1.4f, 1.6f), 0.18f, Metal);
        a.Beam(elbow + Vector3.up * 0.35f, new Vector3(0, 0.4f, 3.2f), 0.13f, Metal);
        Bucket(a, new Vector3(0, -1.0f, 3.1f), 1.3f, 0.9f, Dark);
        Part(turret.transform, "Boom", new Vector3(0.35f, 0.5f, 0.9f), a);
        return Save(root);
    }

    static GameObject Roller()
    {
        var root = new GameObject("Compactadora");
        var k = new MeshKit();
        k.Prism(P(-2.4f, 0.9f, -0.5f, 0.9f, -0.5f, 2.0f, -2.0f, 2.0f, -2.4f, 1.6f), -0.95f, 0.95f, Paint);
        Grille(k, 1.45f, -2.42f, 1.0f);
        Cab(k, new Vector3(0, 1.3f, 0), 1.5f, 1.35f, 1.9f);
        for (int s = -1; s <= 1; s += 2) k.Beam(new Vector3(s * 1.4f, 0.9f, 2.0f), new Vector3(s * 0.7f, 1.6f, 0.5f), 0.25f, Paint);
        k.Box(new Vector3(0, 1.75f, 2.0f), new Vector3(3.0f, 0.22f, 0.9f), Paint);
        for (int s = -1; s <= 1; s += 2) k.Box(new Vector3(s * 1.47f, 1.2f, 2.0f), new Vector3(0.14f, 1.1f, 0.5f), Paint2);
        Part(root.transform, "Body", Vector3.zero, k);
        var d = new MeshKit();
        d.Cylinder(new Vector3(-1.38f, 0, 0), new Vector3(1.38f, 0, 0), 0.9f, 0.9f, 18, Metal);
        for (int s = -1; s <= 1; s += 2) d.Cylinder(new Vector3(s * 1.38f, 0, 0), new Vector3(s * 1.46f, 0, 0), 0.35f, 0.25f, 10, Accent);
        Part(root.transform, "WheelDrum", new Vector3(0, 0.9f, 2.0f), d);
        for (int s = -1; s <= 1; s += 2) Wheel(root.transform, "WheelB" + s, new Vector3(s * 1.15f, 0.8f, -1.5f), 0.8f, 0.55f);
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

    static GameObject BridgeDeck()
    {
        var go = new GameObject("BridgeSegment");
        var k = new MeshKit();
        Color wood = new Color(0.62f, 0.44f, 0.26f), wood2 = new Color(0.52f, 0.35f, 0.21f);
        int planks = 10;
        for (int i = 0; i < planks; i++)
            k.Box(new Vector3(0, -0.1f, -1.8f + i * 0.4f), new Vector3(5f, 0.2f, 0.37f), i % 2 == 0 ? wood : wood2, 0.03f);
        for (int s = -1; s <= 1; s += 2)
        {
            k.Box(new Vector3(s * 1.7f, -0.4f, 0), new Vector3(0.35f, 0.4f, 4f), Metal);
            for (float z = -1.8f; z <= 1.9f; z += 1.8f) k.Beam(new Vector3(s * 2.4f, -0.1f, z), new Vector3(s * 2.4f, 0.85f, z), 0.18f, wood2);
            k.Beam(new Vector3(s * 2.4f, 0.8f, -2f), new Vector3(s * 2.4f, 0.8f, 2f), 0.14f, Accent);
            k.Cylinder(new Vector3(s * 1.7f, -4f, 0), new Vector3(s * 1.7f, -0.4f, 0), 0.3f, 0.26f, 8, Metal);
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

    static void PineTree()
    {
        var k = new MeshKit();
        k.Cylinder(Vector3.zero, new Vector3(0, 1.6f, 0), 0.32f, 0.22f, 7, new Color(0.38f, 0.23f, 0.15f));
        for (int i = 0; i < 4; i++)
            k.Cylinder(new Vector3(0, 1.1f + i * 1.15f, 0), new Vector3(0, 2.9f + i * 1.1f, 0), 1.9f - i * 0.38f, 0.02f, 8,
                Color.Lerp(new Color(0.07f, 0.27f, 0.24f), new Color(0.18f, 0.45f, 0.34f), i / 3f));
        Scenery("Pine", k, 0.6f, true);
    }

    static void AutumnTree()
    {
        var k = new MeshKit();
        var trunk = new Color(0.86f, 0.83f, 0.76f);
        k.Cylinder(Vector3.zero, new Vector3(0, 2.4f, 0), 0.24f, 0.16f, 7, trunk);
        for (int i = 0; i < 4; i++) k.Box(new Vector3(0, 0.5f + i * 0.5f, 0.2f - i * 0.015f), new Vector3(0.2f, 0.07f, 0.08f), Dark, 0.01f);
        Color a = new Color(0.95f, 0.62f, 0.12f), b = new Color(0.86f, 0.34f, 0.12f);
        k.Rock(new Vector3(0, 3.4f, 0), new Vector3(1.4f, 1.3f, 1.4f), 3, a, b);
        k.Rock(new Vector3(0.9f, 2.8f, 0.3f), Vector3.one * 0.85f, 8, b, a);
        k.Rock(new Vector3(-0.7f, 4.0f, -0.4f), Vector3.one * 0.8f, 12, a, b);
        Scenery("Birch", k, 0.5f, true);
    }

    static void Boulder()
    {
        var k = new MeshKit();
        Color a = new Color(0.42f, 0.44f, 0.52f), b = new Color(0.55f, 0.55f, 0.62f);
        k.Rock(new Vector3(0, 0.7f, 0), new Vector3(1.4f, 1.1f, 1.2f), 44, a, b);
        k.Rock(new Vector3(1.1f, 0.3f, 0.5f), Vector3.one * 0.6f, 45, b, a);
        Scenery("Boulder", k, 1.5f, false);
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
        k.Box(new Vector3(0, 0.6f, 0), new Vector3(1.4f, 1.0f, 2.0f), Accent, 0.15f);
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

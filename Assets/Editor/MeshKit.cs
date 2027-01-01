using System.Collections.Generic;
using UnityEngine;

// Constructor de mallas low-poly: caras planas, color por vértice, normales y UVs propias.
public class MeshKit
{
    readonly List<Vector3> v = new List<Vector3>();
    readonly List<Vector3> n = new List<Vector3>();
    readonly List<Color> c = new List<Color>();
    readonly List<Vector2> uv = new List<Vector2>();
    readonly List<int> t = new List<int>();

    // Triángulo orientado hacia fuera respecto a 'inside' (evita caras invertidas).
    public void Tri(Vector3 a, Vector3 b, Vector3 d, Color col, Vector3 inside)
    {
        var normal = Vector3.Cross(b - a, d - a);
        if (normal.sqrMagnitude < 1e-10f) return;
        normal.Normalize();
        if (Vector3.Dot(normal, (a + b + d) / 3f - inside) < 0) { var s = b; b = d; d = s; normal = -normal; }
        int i = v.Count;
        v.Add(a); v.Add(b); v.Add(d);
        for (int k = 0; k < 3; k++) { n.Add(normal); c.Add(col); }
        uv.Add(new Vector2(a.x + a.z, a.y)); uv.Add(new Vector2(b.x + b.z, b.y)); uv.Add(new Vector2(d.x + d.z, d.y));
        t.Add(i); t.Add(i + 1); t.Add(i + 2);
    }

    public void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Color col, Vector3 inside)
    {
        Tri(a, b, d, col, inside);
        Tri(a, d, e, col, inside);
    }

    // Perfil lateral (z, y) convexo extruido a lo ancho (x). La base de casi toda carrocería.
    public void Prism(Vector2[] profile, float x0, float x1, Color col)
    {
        var mid = Vector2.zero;
        foreach (var p in profile) mid += p;
        mid /= profile.Length;
        var inside = new Vector3((x0 + x1) * 0.5f, mid.y, mid.x);
        for (int i = 0; i < profile.Length; i++)
        {
            var p = profile[i];
            var q = profile[(i + 1) % profile.Length];
            var a = new Vector3(x0, p.y, p.x); var b = new Vector3(x1, p.y, p.x);
            var d = new Vector3(x1, q.y, q.x); var e = new Vector3(x0, q.y, q.x);
            Quad(a, b, d, e, col, inside);
            Tri(new Vector3(x0, mid.y, mid.x), a, e, col, inside);
            Tri(new Vector3(x1, mid.y, mid.x), b, d, col, inside);
        }
    }

    // Caja con cantos biselados.
    public void Box(Vector3 center, Vector3 size, Color col, float bevel = 0.08f)
    {
        var h = size * 0.5f;
        bevel = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.8f);
        var profile = new[]
        {
            new Vector2(center.z - h.z + bevel, center.y - h.y), new Vector2(center.z + h.z - bevel, center.y - h.y),
            new Vector2(center.z + h.z, center.y - h.y + bevel), new Vector2(center.z + h.z, center.y + h.y - bevel),
            new Vector2(center.z + h.z - bevel, center.y + h.y), new Vector2(center.z - h.z + bevel, center.y + h.y),
            new Vector2(center.z - h.z, center.y + h.y - bevel), new Vector2(center.z - h.z, center.y - h.y + bevel),
        };
        Prism(profile, center.x - h.x, center.x + h.x, col);
    }

    // Barra de sección cuadrada entre dos puntos (brazos, hidráulicos, barandillas).
    public void Beam(Vector3 a, Vector3 b, float thick, Color col)
    {
        var dir = (b - a).normalized;
        var side = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up).normalized * thick * 0.5f;
        var up = Vector3.Cross(side, dir).normalized * thick * 0.5f;
        var o = new[] { side + up, -side + up, -side - up, side - up };
        var inside = (a + b) * 0.5f;
        for (int i = 0; i < 4; i++) Quad(a + o[i], a + o[(i + 1) % 4], b + o[(i + 1) % 4], b + o[i], col, inside);
        Quad(a + o[0], a + o[1], a + o[2], a + o[3], col, inside);
        Quad(b + o[0], b + o[1], b + o[2], b + o[3], col, inside);
    }

    // Tronco de cono a lo largo de un eje.
    public void Cylinder(Vector3 a, Vector3 b, float r0, float r1, int sides, Color col)
    {
        var dir = (b - a).normalized;
        var x = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
        var y = Vector3.Cross(dir, x);
        var inside = (a + b) * 0.5f;
        for (int i = 0; i < sides; i++)
        {
            float t0 = i * Mathf.PI * 2 / sides, t1 = (i + 1) * Mathf.PI * 2 / sides;
            var d0 = x * Mathf.Cos(t0) + y * Mathf.Sin(t0);
            var d1 = x * Mathf.Cos(t1) + y * Mathf.Sin(t1);
            Quad(a + d0 * r0, a + d1 * r0, b + d1 * r1, b + d0 * r1, col, inside);
            Tri(a, a + d0 * r0, a + d1 * r0, col, inside);
            Tri(b, b + d0 * r1, b + d1 * r1, col, inside);
        }
    }

    // Roca facetada: icosaedro deformado.
    public void Rock(Vector3 center, Vector3 radius, int seed, Color col, Color alt)
    {
        var rnd = new System.Random(seed);
        float g = 1.618f;
        var p = new[]
        {
            new Vector3(-1,g,0), new Vector3(1,g,0), new Vector3(-1,-g,0), new Vector3(1,-g,0),
            new Vector3(0,-1,g), new Vector3(0,1,g), new Vector3(0,-1,-g), new Vector3(0,1,-g),
            new Vector3(g,0,-1), new Vector3(g,0,1), new Vector3(-g,0,-1), new Vector3(-g,0,1)
        };
        for (int i = 0; i < p.Length; i++)
            p[i] = center + Vector3.Scale(p[i].normalized * (0.7f + (float)rnd.NextDouble() * 0.55f), radius);
        int[] f = { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                    3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
        for (int i = 0; i < f.Length; i += 3)
            Tri(p[f[i]], p[f[i + 1]], p[f[i + 2]], rnd.NextDouble() < 0.35 ? alt : col, center);
    }

    // Caja con todas las aristas y esquinas achaflanadas, con giro opcional.
    public void Block(Vector3 center, Vector3 size, Color col, float bevel, Quaternion rot)
    {
        var h = size * 0.5f;
        bevel = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.8f);
        var p = new Vector3[8, 3];
        for (int i = 0; i < 8; i++)
        {
            float sx = (i & 1) == 0 ? -1 : 1, sy = (i & 2) == 0 ? -1 : 1, sz = (i & 4) == 0 ? -1 : 1;
            p[i, 0] = center + rot * new Vector3(sx * h.x, sy * (h.y - bevel), sz * (h.z - bevel));
            p[i, 1] = center + rot * new Vector3(sx * (h.x - bevel), sy * h.y, sz * (h.z - bevel));
            p[i, 2] = center + rot * new Vector3(sx * (h.x - bevel), sy * (h.y - bevel), sz * h.z);
            Tri(p[i, 0], p[i, 1], p[i, 2], col, center);
        }
        for (int axis = 0; axis < 3; axis++)
        {
            int bit = 1 << axis, b1 = 1 << ((axis + 1) % 3), b2 = 1 << ((axis + 2) % 3);
            // caras
            foreach (int side in new[] { 0, bit })
                Quad(p[side, axis], p[side | b1, axis], p[side | b1 | b2, axis], p[side | b2, axis], col, center);
            // aristas paralelas a este eje
            int a1 = (axis + 1) % 3, a2 = (axis + 2) % 3;
            foreach (int c in new[] { 0, b1, b2, b1 | b2 })
                Quad(p[c, a1], p[c | bit, a1], p[c | bit, a2], p[c, a2], col, center);
        }
    }

    public void Block(Vector3 center, Vector3 size, Color col, float bevel = 0.08f) { Block(center, size, col, bevel, Quaternion.identity); }

    // Pieza de revolución alrededor del eje X. Perfil: (x, radio).
    public void Revolve(Vector3 center, Vector2[] profile, int sides, Color col)
    {
        for (int j = 0; j < profile.Length - 1; j++)
        {
            Vector2 a = profile[j], b = profile[j + 1];
            for (int i = 0; i < sides; i++)
            {
                float t0 = i * Mathf.PI * 2 / sides, t1 = (i + 1) * Mathf.PI * 2 / sides;
                var d0 = new Vector3(0, Mathf.Sin(t0), Mathf.Cos(t0));
                var d1 = new Vector3(0, Mathf.Sin(t1), Mathf.Cos(t1));
                var p0 = center + new Vector3(a.x, 0, 0) + d0 * a.y; var p1 = center + new Vector3(a.x, 0, 0) + d1 * a.y;
                var q0 = center + new Vector3(b.x, 0, 0) + d0 * b.y; var q1 = center + new Vector3(b.x, 0, 0) + d1 * b.y;
                var inside = center + new Vector3((a.x + b.x) * 0.5f, 0, 0);
                Quad(p0, p1, q1, q0, col, inside);
            }
        }
    }

    // Triángulo que respeta el orden original (para mallas importadas).
    public void Raw(Vector3 a, Vector3 b, Vector3 d, Color col)
    {
        var normal = Vector3.Cross(b - a, d - a);
        if (normal.sqrMagnitude < 1e-12f) return;
        normal.Normalize();
        int i = v.Count;
        v.Add(a); v.Add(b); v.Add(d);
        for (int k = 0; k < 3; k++) { n.Add(normal); c.Add(col); }
        uv.Add(new Vector2(a.x, a.z)); uv.Add(new Vector2(b.x, b.z)); uv.Add(new Vector2(d.x, d.z));
        t.Add(i); t.Add(i + 1); t.Add(i + 2);
    }

    public Mesh ToMesh(string name)
    {
        var m = new Mesh { name = name };
        m.SetVertices(v);
        m.SetNormals(n);
        m.SetColors(c);
        m.SetUVs(0, uv);
        m.SetTriangles(t, 0);
        m.RecalculateBounds();
        return m;
    }
}

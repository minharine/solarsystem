using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SolarSystem
{
    public static class MeshFactory
    {
        static readonly Bounds Everywhere = new Bounds(Vector3.zero, Vector3.one * 1e5f);
        static readonly Vector2[] Corners = { new Vector2(-1, -1), new Vector2(-1, 1), new Vector2(1, 1), new Vector2(1, -1) };

        /// <summary>Unit sphere; u grows eastward (counter-clockwise seen from north).</summary>
        public static Mesh Sphere(int lon = 128, int lat = 64)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int j = 0; j <= lat; j++)
                for (int i = 0; i <= lon; i++)
                {
                    float t = Mathf.PI * (j / (float)lat - 0.5f), p = 2 * Mathf.PI * i / lon;
                    v.Add(new Vector3(Mathf.Cos(t) * Mathf.Cos(p), Mathf.Sin(t), Mathf.Cos(t) * Mathf.Sin(p)));
                    uv.Add(new Vector2(i / (float)lon, j / (float)lat));
                    if (i == lon || j == lat) continue;
                    int a = j * (lon + 1) + i, c = a + lon + 1;
                    tri.AddRange(new[] { a, c, c + 1, a, c + 1, a + 1 });
                }
            var m = new Mesh { name = "Body sphere" };
            m.SetVertices(v); m.SetNormals(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
            return m;
        }

        public static Mesh Ring(float inner, float outer, int seg = 192)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float p = 2 * Mathf.PI * i / seg;
                var d = new Vector3(Mathf.Cos(p), 0, Mathf.Sin(p));
                v.Add(d * inner); v.Add(d * outer);
                uv.Add(new Vector2(0, 0.5f)); uv.Add(new Vector2(1, 0.5f));
                if (i < seg) tri.AddRange(new[] { i * 2, i * 2 + 1, i * 2 + 2, i * 2 + 2, i * 2 + 1, i * 2 + 3 });
            }
            var m = new Mesh { name = "Ring" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0); m.RecalculateBounds();
            return m;
        }

        public static Mesh Quad()
        {
            var m = new Mesh { name = "Billboard" };
            m.SetVertices(new List<Vector3> { Corners[0], Corners[1], Corners[2], Corners[3] });
            m.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            m.bounds = Everywhere;
            return m;
        }

        /// <summary>Closed ribbon for OrbitLine.shader. Call again with the same mesh to move it.</summary>
        public static void OrbitRibbon(Mesh m, Vector3[] pts)
        {
            int n = pts.Length;
            var v = new Vector3[(n + 1) * 2]; var t = new Vector3[v.Length];
            for (int i = 0; i <= n; i++)
            {
                var tan = (pts[(i + 1) % n] - pts[(i + n - 1) % n]).normalized;
                v[i * 2] = v[i * 2 + 1] = pts[i % n];
                t[i * 2] = t[i * 2 + 1] = tan;
            }
            m.vertices = v; m.normals = t;
            if (m.uv.Length != v.Length)
            {
                var uv = new Vector2[v.Length]; var tri = new int[n * 6];
                for (int i = 0; i <= n; i++) { uv[i * 2] = new Vector2(-1, i / (float)n); uv[i * 2 + 1] = new Vector2(1, i / (float)n); }
                for (int i = 0; i < n; i++)
                {
                    int a = i * 2, k = i * 6;
                    tri[k] = a; tri[k + 1] = a + 1; tri[k + 2] = a + 2; tri[k + 3] = a + 2; tri[k + 4] = a + 1; tri[k + 5] = a + 3;
                }
                m.uv = uv; m.triangles = tri;
            }
            m.bounds = Everywhere;
        }

        public static Mesh Belt(int count, float minAu, float maxAu, float thickness, float size, int seed, bool kirkwoodGaps)
        {
            var rnd = new System.Random(seed);
            float R() => (float)rnd.NextDouble();
            var uv1 = new List<Vector2>(); var uv2 = new List<Vector2>();
            for (int i = 0; i < count; i++)
            {
                float a;
                do a = Mathf.Lerp(minAu, maxAu, (R() + R()) / 2);
                while (kirkwoodGaps && (Mathf.Abs(a - 2.50f) < 0.03f || Mathf.Abs(a - 2.82f) < 0.025f || Mathf.Abs(a - 2.95f) < 0.02f));
                uv1.Add(new Vector2(a, R() * Mathf.PI * 2));
                uv2.Add(new Vector2((R() + R() + R() - 1.5f) * thickness * a, size * (0.4f + R() * R() * 1.6f)));
            }
            var m = Quads("Belt", new Vector3[count], uv1);
            var all = new List<Vector2>();
            foreach (var u in uv2) for (int k = 0; k < 4; k++) all.Add(u);
            m.SetUVs(2, all);
            return m;
        }

        public static Mesh Stars(int count, int seed)
        {
            var rnd = new System.Random(seed);
            float R() => (float)rnd.NextDouble();
            var dir = new Vector3[count]; var size = new List<Vector2>(); var colors = new List<Color>();
            var cool = new Color(0.7f, 0.82f, 1f); var warm = new Color(1f, 0.82f, 0.62f);
            for (int i = 0; i < count; i++)
            {
                float y = R() * 2 - 1, p = R() * Mathf.PI * 2, s = Mathf.Sqrt(1 - y * y), mag = Mathf.Pow(R(), 8);
                dir[i] = new Vector3(s * Mathf.Cos(p), y, s * Mathf.Sin(p));
                size.Add(new Vector2(1.2f + mag * 1.8f, 0));
                var c = Color.Lerp(Color.Lerp(cool, Color.white, R()), warm, R() * R()) * (0.25f + 0.75f * mag);
                for (int k = 0; k < 4; k++) colors.Add(c);
            }
            var m = Quads("Stars", dir, size);
            m.SetColors(colors);
            return m;
        }

        static Mesh Quads(string name, Vector3[] centers, List<Vector2> perQuad)
        {
            var v = new List<Vector3>(); var uv0 = new List<Vector2>(); var uv1 = new List<Vector2>(); var tri = new List<int>();
            for (int i = 0; i < centers.Length; i++)
            {
                int b = i * 4;
                for (int k = 0; k < 4; k++) { v.Add(centers[i]); uv0.Add(Corners[k]); uv1.Add(perQuad[i]); }
                tri.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            }
            var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            m.SetVertices(v); m.SetUVs(0, uv0); m.SetUVs(1, uv1); m.SetTriangles(tri, 0);
            m.bounds = Everywhere;
            return m;
        }
    }
}

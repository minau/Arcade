using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Arcade.Editor
{
    // One vertex-painted mesh per reusable part. UV0 holds emission strength and phase.
    internal sealed partial class Sculpt
    {
        readonly List<Vector3> vertices = new(), normals = new();
        readonly List<Color32> colors = new();
        readonly List<Vector2> lights = new();
        readonly List<int> indices = new();
        public Quaternion rotation = Quaternion.identity;
        public Vector3 origin;
        public float phase;
        public byte alpha = 255;

        public Mesh Bake()
        {
            var mesh = new Mesh();
            if (vertices.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0, lights);
            mesh.SetTriangles(indices, 0);
            return mesh;
        }

        public static Color32 ColorOf(int c, byte a = 255) =>
            new((byte)(c >> 16), (byte)(c >> 8), (byte)c, a);

        int Vertex(Vector3 p, Vector3 n, int color, float emission)
        {
            vertices.Add(origin + rotation * p);
            normals.Add(rotation * n.normalized);
            colors.Add(ColorOf(color, alpha));
            lights.Add(new Vector2(emission, phase));
            return vertices.Count - 1;
        }

        void Triangle(int a, int b, int c)
        {
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
        }

        void Quad(int a, int b, int c, int d)
        {
            Triangle(a, b, c);
            Triangle(a, c, d);
        }

        public void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int color, float glow = 0)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            Quad(Vertex(a, n, color, glow), Vertex(b, n, color, glow), Vertex(c, n, color, glow), Vertex(d, n, color, glow));
        }

        // Project a subdivided box onto an inset box plus a spherical bevel.
        public void Box(Vector3 p, Vector3 size, int color, float radius = 0, float glow = 0, Quaternion tilt = default)
        {
            if (tilt == default) tilt = Quaternion.identity;
            Vector3 half = size * .5f;
            float r = Min(radius, Min(half.x, Min(half.y, half.z)) * .98f);
            Vector3 inner = half - Vector3.one * r;
            int k = r > 0 ? 4 : 2;
            for (int axis = 0; axis < 3; axis++)
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    int u = (axis + 1) % 3, v = (axis + 2) % 3;
                    for (int j = 0; j < k; j++)
                        for (int i = 0; i < k; i++)
                        {
                            Vector3 q = default, n = default;
                            n[axis] = sign;
                            q[axis] = sign * half[axis];
                            q[u] = sign * (i < k / 2 ? -1 : 1) * (i == 0 || i == k - 1 ? half[u] : inner[u]);
                            q[v] = (j < k / 2 ? -1 : 1) * (j == 0 || j == k - 1 ? half[v] : inner[v]);
                            if (r > 0)
                            {
                                Vector3 core = Vector3.Min(inner, Vector3.Max(-inner, q));
                                n = (q - core).normalized;
                                q = core + r * n;
                            }
                            int h = Vertex(p + tilt * q, tilt * n, color, glow);
                            if (i * j > 0) Quad(h - k - 1, h - k, h, h - 1);
                        }
                }
        }

        public void Ball(Vector3 p, Vector3 radii, int color, float glow = 0, int sides = 14, Quaternion tilt = default)
        {
            if (tilt == default) tilt = Quaternion.identity;
            int rows = sides / 2;
            for (int j = 0; j <= rows; j++)
                for (int i = 0; i <= sides; i++)
                {
                    float a = PI * j / rows, b = 2 * PI * i / sides;
                    Vector3 n = new(Sin(a) * Cos(b), Cos(a), Sin(a) * Sin(b));
                    int h = Vertex(p + tilt * Vector3.Scale(n, radii), tilt * new Vector3(n.x / radii.x, n.y / radii.y, n.z / radii.z), color, glow);
                    if (i * j > 0) Quad(h - sides - 2, h - sides - 1, h, h - 1);
                }
        }

        public void Rod(Vector3 a, Vector3 b, float radius, int color, float glow = 0, int sides = 10, float endRadius = -1)
        {
            if (endRadius < 0) endRadius = radius;
            var axis = (b - a).normalized;
            var x = Vector3.Cross(axis, Abs(axis.y) < .9f ? Vector3.up : Vector3.right).normalized;
            var y = Vector3.Cross(axis, x);
            int start = Vertex(a, -axis, color, glow), end = Vertex(b, axis, color, glow);
            for (int i = 0; i <= sides; i++)
            {
                float t = 2 * PI * i / sides;
                var n = x * Cos(t) + y * Sin(t);
                var normal = n * (b - a).magnitude + axis * (radius - endRadius);
                Vertex(a + n * radius, normal, color, glow);
                Vertex(b + n * endRadius, normal, color, glow);
                Vertex(a + n * radius, -axis, color, glow);
                int h = Vertex(b + n * endRadius, axis, color, glow);
                if (i == 0) continue;
                Quad(h - 7, h - 3, h - 2, h - 6);
                Triangle(start, h - 1, h - 5);
                Triangle(end, h - 4, h);
            }
        }

        public void Tube(float r, int color, float glow, params Vector3[] points)
        {
            for (int i = 1; i < points.Length; i++) Rod(points[i - 1], points[i], r, color, glow, 7);
        }

        public void Ring(Vector3 center, Vector3 x, Vector3 y, float r, int color, float glow = 0, int sides = 28, float arc = 360)
        {
            var last = center + x;
            for (int i = 1; i <= sides; i++)
            {
                float t = arc * Deg2Rad * i / sides;
                var next = center + x * Cos(t) + y * Sin(t);
                Rod(last, next, r, color, glow, 6);
                last = next;
            }
        }

        public void Star(Vector3 p, Vector3 x, Vector3 y, int color, float glow = 0, int rays = 5)
        {
            Vector3 normal = Vector3.Cross(x, y);
            int center = Vertex(p, normal, color, glow);
            for (int i = 0; i <= rays * 2; i++)
            {
                float t = PI * i / rays;
                int h = Vertex(p + (x * Cos(t) + y * Sin(t)) * (i % 2 == 0 ? 1 : .45f), normal, color, glow);
                if (i > 0) Triangle(center, h - 1, h);
            }
        }

        public void Pool(Vector3 center, float rx, float rz, int color, byte opacity, float glow = 0)
        {
            alpha = opacity;
            int first = Vertex(center, Vector3.up, color, glow);
            alpha = 0;
            for (int i = 0; i <= 32; i++)
            {
                var t = PI * i / 16;
                int h = Vertex(center + new Vector3(rx * Cos(t), 0, rz * Sin(t)), Vector3.up, color, glow);
                if (i > 0) Triangle(first, h, h - 1);
            }
            alpha = 255;
        }

        public void Letters(string text, Vector3 center, float unit, int color, float glow)
        {
            for (int i = 0; i < text.Length; i++)
            {
                var rows = Shared.Glyphs.Rows(text[i]);
                for (int j = 0; j < 7; j++)
                {
                    int row = rows[j];
                    for (int x = 0; x < 5; x++)
                    {
                        if ((row & (16 >> x)) == 0) continue;
                        int left = x;
                        while (x < 4 && (row & (8 >> x)) != 0) x++;
                        var offset = new Vector3((i - (text.Length - 1) * .5f) * 6 + (left + x) * .5f - 2, 3 - j, 0);
                        Box(center + offset * unit, new Vector3(x - left + .98f, .97f, .55f) * unit, color, 0, glow);
                    }
                }
            }
        }
    }
}

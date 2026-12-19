using UnityEngine;
using static UnityEngine.Mathf;

namespace Arcade.Editor
{
    internal sealed partial class Sculpt
    {
        // Cross sections follow a cubic spline along Z. Compute surface normals
        // from both parametric tangents, including curved and asymmetric volumes.
        public void Loft(int tint, int count, params (float z, float x, float y, float w, float h)[] rings)
        {
            int steps = (rings.Length - 1) * 3;
            Vector3 At(int r, float a)
            {
                var point = rings[Clamp(r, 0, rings.Length - 1)];
                return new Vector3(point.x + Cos(a) * point.w, point.y + Sin(a) * point.h, point.z);
            }
            Vector3 Sample(float t, float a)
            {
                t = Clamp(t, 0, steps) / 3;
                int n = (int)t;
                float f = t - n;
                var p = At(n - 1, a);
                var q = At(n, a);
                var r = At(n + 1, a);
                var s = At(n + 2, a);
                return q + .5f * f * (r - p + f * (2 * p - 5 * q + 4 * r - s + f * (3 * (q - r) + s - p)));
            }
            for (int j = 0; j <= steps; j++)
            {
                for (int i = 0; i <= count; i++)
                {
                    float a = i * 2 * PI / count;
                    var tangent = Sample(j, a + .04f) - Sample(j, a - .04f);
                    var along = Sample(j + .18f, a) - Sample(j - .18f, a);
                    int k = Vertex(Sample(j, a), Vector3.Cross(tangent, along), tint, 0);
                    if (j > 0 && i > 0) Quad(k - count - 2, k - count - 1, k, k - 1);
                }
            }
        }
    }
}

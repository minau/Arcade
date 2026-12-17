using Arcade.Shared;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace Arcade.UI
{
    // Resolution-independent HUD artwork. Geometry is rebuilt only on UI changes.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ArcadeGraphic : MaskableGraphic
    {
        public enum Shape { Panel, Gear, Focus, Arrow, Logo, Spark }
        public Shape shape;
        public float radius;
        VertexHelper vh;

        void Point(Vector2 p, Color32 c) => vh.AddVert(p, c, Vector2.zero);
        void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 tint)
        {
            int n = vh.currentVertCount;
            Point(a, tint); Point(b, tint); Point(c, tint); Point(d, tint);
            vh.AddTriangle(n, n + 1, n + 2);
            vh.AddTriangle(n, n + 2, n + 3);
        }

        void Line(Vector2 a, Vector2 b, float thickness, Color32 tint)
        {
            var edge = Vector2.Perpendicular((b - a).normalized) * thickness * .5f;
            Quad(a + edge, b + edge, b - edge, a - edge, tint);
        }

        static Vector2 Polar(float angle) => new(Cos(angle), Sin(angle));

        void Disk(Vector2 center, float outer, float inner, Color32 tint)
        {
            for (int i = 0; i < 32; i++)
            {
                var a = Polar(i * PI / 16);
                var b = Polar((i + 1) * PI / 16);
                Quad(center + a * outer, center + b * outer, center + b * inner, center + a * inner, tint);
            }
        }

        void Rounded(Rect rect)
        {
            float r = Min(radius, Min(rect.width, rect.height) / 2);
            int start = vh.currentVertCount;
            Point(rect.center, color);
            for (int corner = 0; corner < 4; corner++)
            {
                var v = Polar((corner + .5f) * PI / 2);
                var c = rect.center + Vector2.Scale(new Vector2(Sign(v.x), Sign(v.y)), rect.size / 2 - Vector2.one * r);
                for (int i = 0; i <= 8; i++)
                {
                    Point(c + Polar((corner + i / 8f) * PI / 2) * r, color);
                    int n = vh.currentVertCount - 1;
                    if (n > start + 1) vh.AddTriangle(start, n - 1, n);
                }
            }
            vh.AddTriangle(start, vh.currentVertCount - 1, start + 1);
        }

        public string logoText = Copy.Title;

        void Logo()
        {
            var violet = new Color32(93, 49, 183, 255);
            var pink = new Color32(255, 66, 156, 255);
            var gold = new Color32(255, 209, 102, 255);
            for (int i = 0; i < logoText.Length; i++)
            {
                var rows = Glyphs.Rows(logoText[i]);
                for (int layer = 0; layer < 3; layer++)
                    for (int j = 0; j < 7; j++)
                        for (int k = 0; k < 5; k++)
                        {
                            if ((rows[j] & (16 >> k)) == 0) continue;
                            float x = (i * 6 + k - (logoText.Length * 3 - .5f)) * 5.5f;
                            float y = (3.5f - j) * 5.5f;
                            float thickness = layer == 0 ? 1.38f : .18f;
                            Vector2 P(float dx, float dy) => new(x + dx + .14f * (y + dy), y + dy + layer * 3 - 2);
                            Color32 tint = layer == 0 ? violet : layer == 1 ? pink : Color32.Lerp(Color.white, gold, j / 6f);
                            Quad(P(-thickness, thickness), P(5.5f + thickness, thickness),
                                P(5.5f + thickness, -5.5f - thickness), P(-thickness, -5.5f - thickness), tint);
                        }
            }
            if (logoText != Copy.Title) return;
            for (int sign = -1; sign <= 1; sign += 2)
                for (int i = 0; i < 3; i++)
                    Line(new Vector2(sign * (105 - i), 8 - 7 * i), new Vector2(sign * (130 - 6 * i), 8 - 7 * i), 4, i == 0 ? gold : pink);
        }

        protected override void OnPopulateMesh(VertexHelper helper)
        {
            vh = helper;
            vh.Clear();
            switch (shape)
            {
                case Shape.Panel: Rounded(rectTransform.rect); break;
                case Shape.Logo: Logo(); break;
                case Shape.Gear:
                    Disk(default, 10.4f, 6, color);
                    for (int i = 0; i < 8; i++)
                    {
                        var v = Polar(i * PI / 4);
                        Line(v * 9, v * 13, 5, color);
                    }
                    break;
                case Shape.Focus:
                    Disk(default, 9, 7, color);
                    Disk(default, 3, 0, color);
                    for (int i = 0; i < 4; i++)
                    {
                        var v = Polar(i * PI / 2);
                        Line(v * 7, v * 12, 2.4f, color);
                    }
                    break;
                case Shape.Arrow:
                    Line(new Vector2(-9, 0), new Vector2(10, 0), 2.6f, color);
                    Line(new Vector2(-9.8f, -.5f), new Vector2(-1, 8), 2.6f, color);
                    Line(new Vector2(-9.8f, .5f), new Vector2(-1, -8), 2.6f, color);
                    break;
                case Shape.Spark:
                    for (int i = 0; i < 4; i++)
                        Quad(Vector2.zero, Polar(i * PI / 2) * 9, Polar((i + .5f) * PI / 2) * 3, Polar((i + 1) * PI / 2) * 9, color);
                    break;
            }
        }
    }
}

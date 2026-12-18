using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Arcade.Pinball
{
    public enum ContactKind { Rail, Gate, Bat, Bumper, Sling, Target, Lane }

    // One source of truth for the solver and the baked geometry, independent of the skin.
    public sealed class PinballLayout
    {
        public const float Wall = .065f, Pop = .47f, Pivot = 1.68f, BatY = 1.54f, BatLength = 1.11f, BatRadius = .138f;
        public const float Outlane = 2.58f;
        public static Vector2 SlingTop(int side) => new(side * 1.98f, 3.99f);
        public static Vector2 SlingOuter(int side) => new(side * 1.89f, 2.98f);
        public static Vector2 SlingInner(int side) => new(side * 1.22f, 2.57f);
        public const float Shooter = 3.47f, ServeY = 1.39f, Drain = .51f;
        public static readonly Vector2 Start = new(Shooter, ServeY);
        public static Vector2 Hinge(int side) => new(side * Pivot, BatY);
        public static Vector2 Direction(int side, float angle) => new(-side * Cos(angle), Sin(angle));

        public readonly struct Segment
        {
            public readonly Vector2 a, b, delta, low, high;
            public readonly float radius, invLength2;
            public readonly ContactKind kind;
            public readonly int id;
            public Segment(Vector2 a, Vector2 b, float r, ContactKind kind, int id)
            {
                this.a = a;
                this.b = b;
                radius = r;
                this.kind = kind;
                this.id = id;
                delta = b - a;
                invLength2 = 1 / Max(.000001f, delta.sqrMagnitude);
                var extent = Vector2.one * (r + .19f);
                low = Vector2.Min(a, b) - extent;
                high = Vector2.Max(a, b) + extent;
            }
        }

        public readonly Segment[] parts;
        public readonly Vector2[] lanes =
        {
            new(-1, 9.91f), new(0, 9.91f), new(1, 9.91f), new(-2.29f, 3.58f), new(2.29f, 3.58f)
        };

        public PinballLayout()
        {
            var list = new List<Segment>();
            void Rail(Vector2 a, Vector2 b, float r = Wall, ContactKind kind = ContactKind.Rail, int id = 0)
                => list.Add(new Segment(a, b, r, kind, id));
            void Arc(Vector2 center, float radius, float from)
            {
                Vector2 Point(int i)
                {
                    float t = (from + i * 7.5f) * Deg2Rad;
                    return center + new Vector2(Cos(t), Sin(t)) * radius;
                }
                for (int i = 0; i < 12; i++) Rail(Point(i), Point(i + 1));
            }
            Rail(new(3.86f, .25f), new(3.86f, 9.36f));
            Arc(new(1.41f, 9.36f), 2.45f, 0);
            Rail(new(1.41f, 11.81f), new(-.78f, 11.81f));
            Arc(new(-.78f, 9.51f), 2.3f, 90);
            Rail(new(3.08f, 9.36f), new(3.86f, 9.36f), .04f, ContactKind.Gate);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 At(float x, float y) => new(side * x, y);
                // The divider separates the return path to the bat from an open side drain.
                Rail(At(3.08f, .25f), At(3.08f, side < 0 ? 9.51f : 9.36f));
                Rail(At(3.08f, 4.12f), At(2.55f, 3.74f), .076f);
                var fork = At(Outlane, 2.16f);
                Rail(At(Outlane, 3.15f), fork, .074f);
                Rail(fork, Hinge(side), .091f);
                Rail(fork, At(Outlane, .29f));
                Rail(fork, At(1.34f, .29f), .085f);
                Rail(At(2.18f, 5.02f), At(2.24f, 5.52f));
                Rail(At(2.24f, 5.52f), At(2.24f, 8.44f));
                Rail(At(2.24f, 8.44f), At(1.78f, 9.03f));
                Rail(At(.5f, 9.62f), At(.5f, 10.33f), .084f);
                Rail(At(1.5f, 9.62f), At(1.5f, 10.33f), .084f);
                int pair = side < 0 ? 0 : 1;
                var top = SlingTop(side);
                var outer = SlingOuter(side);
                var inner = SlingInner(side);
                Rail(inner, top, .093f, ContactKind.Sling, pair);
                Rail(top, outer, .08f);
                Rail(outer, inner, .08f);
                for (int j = 0; j < 3; j++)
                {
                    float y = 5.62f + j * .68f;
                    Rail(At(2.09f, y - .211f), At(2.09f, y + .211f), .093f, ContactKind.Target, pair * 3 + j);
                }
            }
            for (int i = 0; i < 3; i++)
            {
                Vector2 p = new((i - 1) * 1.026f, i == 1 ? 7.19f : 8.49f);
                Rail(p, p, Pop, ContactKind.Bumper, i);
            }
            parts = list.ToArray();
        }
    }
}

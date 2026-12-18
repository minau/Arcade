using System;
using Arcade.Pinball;
using UnityEngine;
using static UnityEngine.Mathf;
using static Arcade.Pinball.PinballLayout;

namespace Arcade.Editor
{
    public sealed partial class RoomGenerator
    {
        static void SculptGalaxy(Action<string, Sculpt, string> save)
        {
            var field = new Sculpt();
            field.Face(V(-3.16f, 0, -.05f), V(-3.16f, 0, 11.96f), V(3.96f, 0, 11.96f), V(3.96f, 0, -.05f), Ink);
            save("nebula", field, "Galaxy");
            var deck = new Sculpt();
            deck.Box(V(.39f, -.26f, 5.94f), V(7.43f, .51f, 12.38f), Shell, .2f);
            deck.Box(V(.39f, -.16f, 5.94f), V(7.49f, .078f, 12.41f), Lilac, .036f, 1.45f);
            for (int i = -1; i <= 1; i += 2)
            {
                float x = .39f + 3.575f * i;
                int neon = i < 0 ? Ice : Pink;
                deck.Box(V(x, .05f, 5.94f), V(.205f, .245f, 12.16f), Plum, .09f);
                deck.Box(V(x, .177f, 5.94f), V(.064f, .032f, 11.96f), neon, .015f, 1.35f);
                deck.Box(V(.39f, .039f, 5.94f + i * 6.01f), V(7.28f, .23f, .21f), Plum, .09f);
                deck.Box(V(.39f, .167f, 5.94f + i * 6.01f), V(7.06f, .03f, .055f), Pink, .012f, 1.23f);
                for (int j = 0; j < 5; j++)
                {
                    float z = .15f + j * 2.89f;
                    deck.Rod(V(x, .164f, z), V(x, .219f, z), .088f, Steel, .13f, 10);
                    deck.Box(V(x, .22f, z), V(.084f, .014f, .024f), Ink);
                }
                deck.Box(V(i * 2.04f, .026f, .545f), V(.91f, .09f, .94f), Shell, .04f);
                for (int j = 0; j < 2; j++)
                    deck.Box(V(i * (1.93f + j * .249f), .082f, .57f), V(.115f, .023f, .45f),
                        j == 0 ? Milk : neon, 0, .85f, Q(0, -i * 34, 0));
                for (int j = 0; j < 3; j++)
                {
                    var p = V(i * (Outlane + 3.08f) * .5f, .032f, .68f + j * .42f);
                    deck.Tube(.023f, Red, 1.04f, p - X * .114f, p - Z * .119f, p + X * .114f);
                }
                for (int j = 0; j < 7; j++)
                {
                    float z = 4.65f + .595f * j;
                    var point = V(2.69f * i, .018f, z);
                    deck.phase = j * .68f;
                    deck.Rod(point - X * .117f, point + Z * .119f, .022f, neon, 1.1f, 5);
                    deck.Rod(point + X * .117f, point + Z * .119f, .022f, neon, 1.1f, 5);
                }
                var head = V(i * 2.79f + .36f, .026f, 11.49f);
                deck.Star(head, .235f * Z, .235f * X, Gold, 1.41f, 4);
                deck.Star(head + .245f * i * X - .36f * Z, .122f * Z, .122f * X, Milk, 1.2f, 4);
                // The two lower triangular rubber assemblies share the same collision vertices.
                var a = P(SlingTop(i), .046f);
                var b = P(SlingOuter(i), .046f);
                var d = P(SlingInner(i), .046f);
                if (i < 0) (b, d) = (d, b);
                deck.Face(a, b, d, d, Plum, .42f);
                deck.Face(a, d, b, b, Plum, .42f);
                deck.Star(V(1.726f * i, .059f, 3.13f), Z * .185f, X * .185f, Gold, 1.25f);
            }
            deck.phase = 0;
            deck.Box(V(0, .014f, .299f), V(2.71f, .052f, .41f), Ink, .024f);
            for (int k = -6; k <= 6; k++)
                deck.Box(V(.194f * k, .046f, .301f), V(.074f, .012f, .219f), Red, 0, .64f);
            deck.Box(V(Shooter, .012f, 5.32f), V(.57f, .019f, 8.44f), Ink);
            for (int k = 0; k < 13; k++)
            {
                deck.phase = .51f * k;
                var p = V(Shooter, .036f, 2.28f + k * .5f);
                deck.Tube(.023f, k % 3 == 0 ? Gold : Pink, 1.36f, p - X * .117f, p + Z * .14f, p + X * .117f);
            }
            save("frame", deck, "Enamel");

            var rails = new Sculpt();
            var stars = new Sculpt();
            var rings = new Sculpt();
            var layout = new PinballLayout();
            Vector3 P(Vector2 p, float y) => V(p.x, y, p.y);
            foreach (var s in layout.parts)
            {
                if (s.kind == ContactKind.Bumper || s.kind == ContactKind.Target || s.kind == ContactKind.Gate) continue;
                int color = s.kind == ContactKind.Sling ? Gold : s.a.x < 0 ? Ice : Pink;
                float r = s.radius;
                var a = P(s.a, .113f);
                var b = P(s.b, .113f);
                rails.Rod(a, b, r, Steel, .21f, 9);
                rails.Rod(a + Y * r, b + Y * r, .026f, color, 1.28f, 7);
                foreach (var point in new[] { a, b })
                {
                    rails.Rod(point - Y * .11f, point + Y * .058f, r, Shell, .18f);
                    rails.Rod(point + Y * .059f, point + Y * .085f, r * .79f, color, .98f);
                }
            }
            save("rails", rails, "Enamel");
            for (int j = 0; j < layout.lanes.Length; j++)
            {
                var point = P(layout.lanes[j], .018f);
                rings.Ring(point, X * .244f, Z * .293f, .026f, Gold, .92f, 22);
                rings.Star(point, Z * .177f, X * .166f, Milk, .58f);
            }
            for (int i = -1; i <= 1; i += 2)
            {
                var planet = V(1.52f * i, .02f, i < 0 ? 6.59f : 4.61f);
                rings.Ball(planet, V(.237f, .031f, .237f), i < 0 ? Lilac : Ice, .65f, 20);
                rings.Ring(planet + Y * .034f, X * .336f + Z * (.119f * i), Z * .068f, .014f, Milk, .71f, 26);
                stars.Star(V(i * 1.57f, .025f, 5.61f), .136f * Z, .136f * X, Milk, 1.4f, 4);
                stars.Star(V(i * 1.29f, .025f, 6.09f), .079f * Z, .079f * X, Gold, 1.7f, 4);
            }
            var logo = new Sculpt { rotation = Q(90, 0, 0) };
            logo.Letters("NEON", V(0, 4.111f, -.019f), .064f, Ice, 1.18f);
            logo.Letters("GALAXY", V(0, 3.5f, -.019f), .079f, Pink, 1.01f);
            save("logo", logo, "Enamel");
            save("inserts", rings, "Enamel");
            save("lights", stars, "Enamel");

            var gate = new Sculpt();
            gate.Rod(-X * .37f, X * .37f, .04f, Gold, 1.05f);
            save("gate", gate, "Enamel");
            var plunger = new Sculpt();
            plunger.Rod(-Z * 1.08f, Vector3.zero, .058f, Steel, .27f);
            for (int i = 0; i < 8; i++)
                plunger.Ring(-Z * (.115f + .093f * i), X * .121f, Y * .121f, .021f, Gold, .69f, 12);
            plunger.Rod(-Z * .091f, Vector3.zero, .191f, Pink, .88f, 20);
            save("spring", plunger, "Enamel");

            int[] colors = { Ice, Gold, Pink };
            for (int j = 0; j < 3; j++)
            {
                int tint = colors[j];
                var pop = new Sculpt();
                pop.Rod(Vector3.zero, Y * .12f, Pop, Ink, .14f, 32);
                pop.Ring(.072f * Y, Pop * X, Pop * Z, .045f, tint, 1.52f, 36);
                pop.Rod(.133f * Y, .245f * Y, .44f, Steel, .27f, 32, .39f);
                pop.Rod(.246f * Y, .28f * Y, .394f, tint, .92f, 32);
                pop.Rod(.281f * Y, .31f * Y, .3f, Plum, .16f, 32);
                pop.Ring(.309f * Y, .288f * X, .288f * Z, .017f, tint, .93f, 32);
                pop.Star(.321f * Y, .22f * Z, .22f * X, Milk, 1.41f);
                save("bumper" + j, pop, "Enamel");
                var pad = new Sculpt();
                pad.Box(Y * .11f, V(.202f, .206f, .566f), Shell, .06f);
                pad.Box(Y * .224f, V(.169f, .061f, .488f), tint, .029f, 1.48f);
                pad.Box(Y * .261f, V(.048f, .017f, .29f), Milk, .006f, .71f);
                save("target" + j, pad, "Enamel");
            }
            for (int i = -1; i <= 1; i += 2)
            {
                var f = new Sculpt();
                int tint = i < 0 ? Ice : Pink;
                var tip = X * BatLength;
                f.Rod(Vector3.zero, tip, BatRadius, tint, .85f, 16);
                f.Ball(tip, R(BatRadius), tint, .85f, 16);
                f.Rod(.088f * Y, tip + .088f * Y, .09f, Milk, .61f, 12, .071f);
                f.Ball(tip + .088f * Y, R(.071f), Milk, .61f, 14);
                f.Rod(-Y * .116f, Y * .159f, .174f, Steel, .22f, 20);
                f.Rod(.16f * Y, Y * .187f, .142f, Ink, .36f, 20);
                f.Rod(.189f * Y, Y * .207f, .089f, Gold, 1.03f, 20);
                save(i < 0 ? "left" : "right", f, "Enamel");
            }
            var orb = new Sculpt();
            orb.Ball(Vector3.zero, R(1), Milk, 0, 32);
            save("ball", orb, "Chrome");
            var halo = new Sculpt();
            halo.Ring(Vector3.zero, X, Z, .064f, Gold, 2.24f, 32);
            save("halo", halo, "Enamel");
            var spark = new Sculpt();
            spark.Star(Vector3.zero, Z, X, Milk, 2.6f, 4);
            save("spark", spark, "Enamel");
            var shadow = new Sculpt();
            shadow.Pool(Vector3.zero, 1, 1, Ink, 236);
            save("shadow", shadow, "Veil");
        }
    }
}

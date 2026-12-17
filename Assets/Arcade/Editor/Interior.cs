using Arcade.Shared;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Arcade.Editor
{
    public sealed partial class RoomGenerator
    {
        void Interior(GameObject room)
        {
            var baseplate = new Sculpt();
            baseplate.Box(-Y * .57f, V(8.84f, .72f, 11.55f), Ink, .28f);
            baseplate.Box(-Y * .624f, V(8.86f, .086f, 11.57f), Lilac, .042f, 1.56f);
            baseplate.Box(-Y * .37f, V(8.98f, .354f, 11.7f), 0x43398B, .172f);
            baseplate.Box(-Y * .205f, V(8.94f, .065f, 11.66f), Pink, .031f, 1.16f);
            baseplate.Box(-Y * .12f, V(8.87f, .21f, 11.58f), Shell, .099f);
            var rng = new System.Random(756);
            for (int x = 0; x < 10; x++)
                for (int z = 0; z < 13; z++)
                {
                    var p = V((x - 4.5f) * .866f, -.044f, (z - 6) * .867f);
                    int color = (x + z) % 2 == 0 ? 0x392F68 : 0x2D2654;
                    baseplate.Box(p, V(.854f, .088f, .855f), color, .021f);
                    if (rng.Next(3) != 0) continue;
                    int accent = rng.Next(3) switch { 0 => 0xAF579C, 1 => 0x596ACA, _ => 0x5494B7 };
                    if (rng.Next(2) == 0)
                        baseplate.Star(p + Y * .05f, Z * .153f, X * .153f, accent, .19f, 4);
                    else
                        for (int i = -1; i <= 1; i++)
                            baseplate.Box(p + V(i * .106f, .049f, 0), V(.034f, .009f, .173f), accent, 0, .14f, Q(0, 29, 0));
                }
            Part(room, "Parquet", baseplate);
            var walls = new Sculpt();
            Wall(walls, 8.86f, Pink, V(0, 0, 5.64f), Quaternion.identity);
            Wall(walls, 11.46f, Ice, V(-4.32f, 0, 0), Q(0, -90, 0));
            walls.origin = Vector3.zero;
            walls.rotation = Quaternion.identity;
            for (int i = -1; i <= 1; i += 2)
                walls.Box(V(i * 2.52f - .59f, 4.46f, 5.63f), V(.2f, .81f, .23f), Ink, .055f);
            Part(room, "Panelling", walls);
            var sign = new Sculpt { origin = V(-.59f, 5.045f, 5.32f), phase = .35f };
            sign.Box(Vector3.zero, V(6.7f, 1.55f, .364f), Plum, .172f);
            sign.Box(-Z * .141f, V(6.49f, 1.403f, .22f), Pink, .108f, 1.49f);
            sign.Box(-Z * .216f, V(6.349f, 1.27f, .16f), Ink, .076f);
            sign.Letters(Copy.Title, V(0, -.037f, -.31f), .14f, 0xF5327A, .83f);
            sign.Letters(Copy.Title, V(0, .04f, -.384f), .14f, 0xFFDD91, 1.08f);
            for (int i = -1; i <= 1; i += 2)
            {
                sign.Star(V(i * 2.801f, 0, -.322f), Y * .281f, X * .258f, Gold, 2.67f, 4);
                for (int j = 0; j < 15; j++)
                {
                    sign.phase = .5f + j * .512f;
                    sign.Ball(V((j - 7) * .4f, i * .716f, -.222f), R(.049f), Milk, 2.21f, 8);
                }
            }
            Part(room, "Marquee", sign);

            var mural = new Sculpt { origin = V(-4.099f, 0, 0), rotation = Q(0, -90, 0) };
            Planet(mural, V(-2.87f, 2.86f, -.045f), .88f);
            for (int i = 0; i < 20; i++)
            {
                float x = (float)rng.NextDouble() * 5.92f - 5.31f, y = (float)rng.NextDouble() * 2.39f + 1.53f;
                if (Abs(x + 2.87f) < 1.4f && Abs(y - 2.86f) < .9f) continue;
                float r = .084f + .115f * (float)rng.NextDouble();
                mural.Star(V(x, y, -.089f), Y * r, X * r, i % 2 == 0 ? Gold : Ice, 1.6f, 4);
            }
            for (int i = 0; i < 3; i++)
            {
                float x = -1.05f + i * .54f;
                mural.Tube(.076f, i == 1 ? Ice : Pink, 2.51f, V(x, 2.32f, -.118f), V(x + .325f, 2.82f, -.118f), V(x, 3.32f, -.118f));
            }
            // A striped sunset and a miniature skyline below the marquee.
            mural.origin = V(-1.32f, 2.745f, 5.39f);
            mural.rotation = Quaternion.identity;
            for (int i = 0; i < 15; i++)
            {
                float bottom = -.90f + .12f * i, top = bottom + .087f + i * .0017f;
                float a = Sqrt(Max(0, .81f - bottom * bottom)), b = Sqrt(Max(0, .81f - top * top));
                int c = i < 5 ? Pink : i < 10 ? 0xFF755C : Gold;
                mural.Face(V(-a, bottom, 0), V(-b, top, 0), V(b, top, 0), V(a, bottom, 0), c, .56f);
            }
            for (int i = -11; i <= 11; i++)
            {
                float x = i * .225f;
                float height = .43f + (float)rng.NextDouble() * .82f;
                mural.Box(V(x, -1.59f + height / 2, -.048f), V(.23f, height, .061f), Ink);
                for (int j = 0; j < 4; j++)
                {
                    if (j * .18f > height - .18f || rng.Next(4) == 0) continue;
                    mural.phase = 1 + i * .36f + j * .175f;
                    mural.Box(V(x, -1.45f + j * .18f, -.084f), V(.102f, .063f, .01f), i % 2 == 0 ? Gold : Lilac, .003f, .91f);
                }
            }
            for (int i = 0; i < 11; i++)
            {
                float x = (i % 2 == 0 ? 1 : -1) * (1.08f + .236f * (i % 6));
                float y = (float)rng.NextDouble() * 1.46f - .32f;
                mural.Star(V(x, y, -.021f), Y * .081f, X * .081f, i % 2 == 0 ? Ice : Gold, .9f, 4);
            }
            Part(room, "Orbit", mural);
            var glow = new Sculpt();
            for (int i = 0; i < 4; i++)
            {
                glow.Pool(V(-3.994f, .019f, i * 2.58f - 3.85f), 1.82f, 1.77f, Ice, 88, .43f);
                glow.Pool(V(-2.87f + i * 1.91f, .02f, 5.41f), 1.35f, 1.76f, Pink, 99, .31f);
            }
            Part(room, "Wall wash", glow, "Veil");
            Entrance(room);
            Counter(room);
            var plants = new Sculpt();
            Plant(plants, V(-3.46f, 0, -4.51f));
            Plant(plants, V(3.59f, 0, -4.87f));
            Plant(plants, V(3.73f, 0, -.58f));
            Part(room, "Palms", plants);
        }

        void Wall(Sculpt s, float length, int neon, Vector3 position, Quaternion orientation)
        {
            s.origin = position;
            s.rotation = orientation;
            s.Box(Y * 2.13f, V(length, 4.52f, .366f), Shell, .13f);
            s.Box(V(0, 2.57f, -.184f), V(length - .27f, 3.04f, .05f), 0x38265D, .023f);
            s.Box(Y * 4.31f, V(length + .016f, .289f, .497f), Lilac, .10f);
            s.Box(V(0, 4.425f, -.113f), V(length, .075f, .119f), neon, .035f, 1.89f);
            for (int i = 0; i < 3; i++)
            {
                s.Box(V(0, .23f + i * .424f, -.247f), V(length, .117f, .146f), Ink, .054f);
                s.Box(V(0, .23f + i * .424f, -.317f), V(length, .052f, .044f), neon, .019f, i == 1 ? .36f : 1.75f);
            }
            for (int j = 0; j < 2; j++)
                for (int i = 0; i < FloorToInt(length / .25f); i++)
                {
                    if ((i + j) % 2 == 0) s.Box(V(.18f - length * .5f + i * .25f, .522f + j * .25f, -.265f), V(.247f, .238f, .044f), 0x9762CA);
                }
            for (int i = -1; i <= 1; i += 2)
            {
                s.Box(V(i * (length / 2 - .138f), 2.121f, -.023f), V(.352f, 4.512f, .54f), Blue, .118f);
                s.Box(V(i * (length / 2 - .131f), 2.172f, -.294f), V(.11f, 4.16f, .075f), neon, .036f, 2.12f);
                s.Box(V(i * (length / 2 + .037f), 2.172f, -.026f), V(.067f, 4.16f, .087f), neon, .032f, 1.7f);
            }
        }

        void Entrance(GameObject room)
        {
            var s = new Sculpt { origin = V(-1.41f, 0, -5.51f) };
            for (int i = 0; i < 3; i++)
            {
                s.Box(V(0, -.162f - i * .197f, -.30f - i * .343f), V(2.84f + i * .19f, .32f, .676f), Shell, .092f);
                s.Box(V(0, -.12f - i * .197f, -.631f - i * .343f), V(2.62f + i * .20f, .052f, .041f), Ice, .018f, 1.81f);
            }
            s.Box(V(0, .014f, .92f), V(2.58f, .024f, 2.13f), Pink, .011f, .25f);
            s.Box(V(0, .031f, .92f), V(2.42f, .019f, 1.98f), 0x74246C);
            for (int i = 0; i < 3; i++)
            {
                float z = .29f + i * .439f;
                for (int j = -1; j <= 1; j += 2)
                    s.Box(V(j * .275f, .055f, z), V(.662f, .02f, .123f), i == 2 ? Gold : Pink, 0, 1.04f, Q(0, j * 32, 0));
            }
            for (int i = -1; i <= 1; i += 2)
            {
                var p = V(i * 1.471f, 0, 0);
                s.Box(p + Y * .525f, V(.43f, 1.15f, .46f), Plum, .102f);
                s.Box(p + Y * .948f, V(.447f, .094f, .477f), Gold, .041f, 1.36f);
                s.Ball(p + Y * 1.206f, R(.214f), Pink, 1.66f);
            }
            Part(room, "Entrance", s);
        }

        void Counter(GameObject room)
        {
            var s = new Sculpt { origin = V(-3.96f, 0, 3.51f), rotation = Q(0, -90, 0) };
            s.Box(V(0, 1.36f, 0), V(3.27f, 2.601f, .298f), Plum, .12f);
            for (int j = 0; j < 2; j++)
            {
                float h = 1.36f + j * .726f;
                s.Box(V(0, h, -.249f), V(3.32f, .113f, .667f), Gold, .05f, .52f);
                for (int i = -2; i <= 2; i++)
                {
                    var p = V(i * .59f, h + .33f, -.304f);
                    int c = ((i + j + 2) % 3) switch { 0 => Pink, 1 => Ice, _ => Gold };
                    s.Ball(p, R(.251f), c);
                    s.Ball(p - Z * .22f, V(.128f, .083f, .06f), Milk);
                    for (int k = -1; k <= 1; k += 2)
                    {
                        s.Ball(p + V(k * .163f, .183f, 0), R(.113f), c, 0, 10);
                        s.Ball(p + V(k * .105f, .066f, -.222f), R(.03f), Ink, 0, 8);
                    }
                }
            }
            s.Box(V(0, 3.12f, -.175f), V(3.57f, .746f, .366f), Ink, .129f);
            s.Letters(Copy.Prizes, V(0, 3.12f, -.381f), .081f, Gold, 1.1f);
            s.Box(V(0, .562f, -1.041f), V(3.48f, 1.12f, .982f), Red, .14f);
            s.Box(V(0, 1.128f, -1.041f), V(3.662f, .196f, 1.173f), Gold, .094f, .32f);
            s.Box(V(0, .25f, -1.52f), V(3.351f, .074f, .06f), Pink, .029f, 1.3f);
            for (int i = -1; i <= 1; i++)
                s.Star(V(i * .753f, .666f, -1.54f), Y * .285f, X * .285f, Gold, 1.1f);
            for (int i = 0; i < 2; i++)
            {
                var p = V(-1.23f + i * .7f, 1.49f, -1.042f);
                s.Box(p, R(.537f), i == 1 ? Pink : Ice, .043f);
                s.Box(p, V(.105f, .56f, .56f), Gold, .022f);
                s.Box(p, V(.56f, .105f, .56f), Gold, .022f);
            }
            Part(room, "Prizes", s);
            var star = new Sculpt();
            star.Ball(Vector3.zero, R(.273f), Gold, .6f);
            for (int i = 0; i < 5; i++)
            {
                var d = Q(0, 0, i * 72) * Y;
                star.Rod(d * .17f, d * .486f, .174f, Gold, .52f, 10, .031f);
            }
            var trophy = Part(room, "Floating star", star);
            trophy.transform.localPosition = V(-2.943f, 1.94f, 4.39f);
            trophy.AddComponent<FloatProp>();
        }

        void Plant(Sculpt s, Vector3 p)
        {
            s.Rod(p, p + Y * .601f, .275f, Plum, 0, 16, .404f);
            s.Rod(p + Y * .501f, p + Y * .59f, .42f, Gold, .51f, 16);
            s.Rod(p + Y * .59f, p + Y * .627f, .368f, Ink, 0, 16);
            for (int i = 0; i < 10; i++)
            {
                var q = Q(0, i * 137, 0) * Q(18 + i * 5, 0, 0);
                s.Ball(p + Y * .533f + q * Y * .51f, V(.13f, .61f, .083f), i % 2 == 0 ? 0x29C9BB : 0x158698, .24f, 10, q);
            }
        }

        void Planet(Sculpt s, Vector3 p, float r)
        {
            s.Ball(p, V(r * .83f, r * .83f, r * .25f), Lilac, .94f, 22);
            s.Ring(p, (X + .25f * Y) * r * 1.52f, (Y * .35f + Z * .45f) * r, r * .098f, Pink, 2.45f);
            s.Ball(p + V(-.245f, .39f, -.22f) * r, R(r * .128f), Milk, 1.4f);
        }
    }
}

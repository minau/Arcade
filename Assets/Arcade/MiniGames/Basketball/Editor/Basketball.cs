using UnityEngine;
using static UnityEngine.Mathf;

namespace Arcade.Editor
{
    public sealed partial class RoomGenerator
    {
        const int Orange = 0xFF692E, Red = 0xC52754;
        void Basketball(GameObject root)
        {
            Collider(root, V(0, 2.75f, 1.73f), V(2.6f, 2.55f, .61f));
            var body = new Sculpt();
            body.Box(Y * .61f, V(2.5f, 1.14f, 4.02f), Shell, .14f);
            body.Box(Y * .2f, V(2.55f, .092f, 4.05f), Gold, .042f, 1);
            body.Box(V(0, .79f, -1.98f), V(2.43f, .92f, .16f), Red, .078f);
            body.Box(V(0, .82f, -2.07f), V(1.26f, .64f, .09f), Ink, .043f);
            body.Star(V(0, .82f, -2.123f), Y * .271f, X * .271f, Gold, 1.1f);
            body.Box(V(0, 1.31f, 0), V(2.42f, .145f, 3.91f), 0xE66034, .057f, 0, Q(-6, 0, 0));
            for (int i = -2; i <= 2; i++)
                body.Box(V(.44f * i, 1.39f, 0), V(.016f, .01f, 3.8f), 0x923851, 0, 0, Q(-6, 0, 0));
            body.Box(V(0, 1.29f, -1.96f), V(2.61f, .41f, .27f), Orange, .093f);
            body.Box(V(0, 1.5f, -1.96f), V(2.35f, .036f, .16f), Gold, .016f, 1.31f);
            for (int i = -1; i <= 1; i += 2)
            {
                float x = i * 1.187f;
                body.Box(V(x, 1.38f, 0), V(.21f, .54f, 4), Red, .087f, 0, Q(-6, 0, 0));
                body.Box(V(x, 1.13f, 0), V(.245f, .09f, 3.99f), Gold, .04f, 1.31f, Q(-6, 0, 0));
                body.Box(V(x, 2.6f, 1.81f), V(.26f, 3.13f, .29f), Orange, .09f);
                body.Tube(.074f, Orange, .38f, V(x, 1.26f, -1.86f), V(x, 2, -1.86f), V(x, 3.49f, .65f), V(x, 3.49f, 1.8f));
                body.Tube(.026f, Gold, 1.8f, V(x, 2.06f, -1.86f), V(x, 3.56f, .65f), V(x, 3.56f, 1.8f));
                for (int j = 0; j < 13; j++)
                {
                    float z = -1.72f + j * .269f;
                    body.Rod(V(x, 1.58f + .105f * z, z), V(x, Min(3.49f, 2 + .594f * (z + 1.86f)), z), .018f, Steel, 0, 6);
                }
                for (int j = 0; j < 6; j++)
                {
                    float h = 1.94f + j * .267f;
                    body.Rod(V(x, h, Max(-1.85f, (h - 2) / .594f - 1.86f)), V(x, h, 1.72f), .015f, Steel, 0, 5);
                }
                for (int j = 0; j < 5; j++)
                    body.Box(V(1.25f * i, .65f, -1.51f + j * .34f), V(.032f, .5f, .14f), j % 2 == 0 ? Orange : Gold, 0, .3f, Q(25, 0, 0));
            }
            Part(root, "Cage", body);
            var board = new Sculpt();
            board.Box(V(0, 2.72f, 1.79f), V(2.44f, 2.4f, .31f), Ink, .14f);
            board.Box(V(0, 2.96f, 1.57f), V(2.28f, 1.46f, .19f), Milk, .087f);
            board.Box(V(0, 2.96f, 1.47f), V(2.11f, 1.29f, .07f), Orange, .034f);
            board.Box(V(0, 2.96f, 1.424f), V(1.94f, 1.12f, .04f), Milk, .02f);
            board.Box(V(0, 2.94f, 1.395f), V(.95f, .71f, .032f), Red);
            board.Box(V(0, 2.94f, 1.375f), V(.79f, .55f, .018f), Milk);
            board.Box(V(0, 4.04f, 1.73f), V(2.72f, .81f, .5f), Red, .16f);
            board.Box(V(0, 4.04f, 1.49f), V(2.51f, .64f, .15f), Ink, .07f);
            board.phase = 3;
            board.Letters("048", V(0, 4.04f, 1.39f), .062f, Gold, 2);
            for (int i = -1; i <= 1; i += 2)
            {
                board.Star(V(.89f * i, 4.04f, 1.40f), Y * .206f, X * .206f, Orange, 2);
                board.Box(V(i * 1.24f, 2.76f, 1.56f), V(.081f, 1.78f, .10f), Gold, .039f, 1.95f);
            }
            Part(root, "Backboard", board);
            var hoop = new Sculpt();
            hoop.Box(V(0, 2.64f, 1.29f), V(.38f, .135f, .32f), Red, .04f);
            var rim = V(0, 2.68f, .759f);
            hoop.Ring(rim, X * .478f, Z * .478f, .063f, 0xF32C15, .56f, 32);
            for (int i = 0; i < 12; i++)
            {
                float a = i * PI / 6;
                Vector3 Point(float t, float depth, float r) => rim + V(Cos(t) * r, -depth, Sin(t) * r);
                for (int j = -1; j <= 1; j += 2)
                    hoop.Tube(.014f, Milk, .32f, Point(a, .027f, .468f), Point(a + j * .52f, .36f, .33f), Point(a + j * 1.04f, .636f, .278f));
            }
            hoop.Ring(rim - Y * .636f, X * .278f, Z * .278f, .014f, Milk, .32f);
            Part(root, "Hoop", hoop);
            for (int i = 0; i < 4; i++)
            {
                var ball = new Sculpt();
                ball.Ball(Vector3.zero, R(.32f), Orange, .14f, 24);
                ball.Ring(Vector3.zero, X * .322f, Y * .322f, .014f, Ink);
                ball.Ring(Vector3.zero, Z * .322f, Y * .322f, .014f, Ink);
                ball.Ring(Vector3.zero, X * .322f, Z * .322f, .014f, Ink);
                for (int j = -1; j <= 1; j += 2) ball.Ring(Y * j * .216f, X * .238f, Z * .238f, .013f, Ink);
                var t = Part(root, "Ball " + i, ball).transform;
                t.localPosition = i == 3 ? V(.34f, 1.62f, -.91f) : V((i - 1) * .719f, 1.54f, -1.52f);
                t.localRotation = Q(34 * i, 25, 26 - i * 41);
            }
        }
    }
}

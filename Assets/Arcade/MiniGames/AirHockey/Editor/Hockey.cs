using UnityEngine;
using static UnityEngine.Mathf;

namespace Arcade.Editor
{
    public sealed partial class RoomGenerator
    {
        void Hockey(GameObject root)
        {
            var body = new Sculpt();
            for (int i = -1; i <= 1; i += 2)
            {
                for (int j = -1; j <= 1; j += 2)
                {
                    Vector3 foot = V(i * .94f, 0, j * 1.52f);
                    body.Box(foot + Y * .42f, V(.43f, .78f, .52f), Blue, .08f);
                    body.Box(foot + Y * .12f, V(.48f, .19f, .57f), Ink, .07f);
                    body.Box(foot + Y * .22f, V(.45f, .052f, .54f), Ice, .02f, 1.8f);
                }
            }
            body.Box(Y * .79f, V(2.46f, .49f, 3.98f), Ink, .19f);
            body.Box(Y * .91f, V(2.57f, .44f, 4.12f), Blue, .17f);
            body.Box(Y * 1.09f, V(2.62f, .09f, 4.15f), Ice, .044f, 1.8f);
            body.Box(Y * 1.16f, V(2.67f, .14f, 4.21f), Shell, .068f);
            body.Box(Y * 1.229f, V(2.42f, .04f, 3.99f), 0x92EBFF, .019f, .23f);
            for (int i = -1; i <= 1; i += 2)
            {
                int team = i > 0 ? Pink : Ice;
                body.Box(V(1.23f * i, 1.31f, 0), V(.20f, .22f, 4.15f), Milk, .08f);
                body.Box(V(1.23f * i, 1.421f, 0), V(.072f, .016f, 3.77f), Ice, 0, 1.55f);
                body.Box(V(0, 1.30f, i * 1.994f), V(2.56f, .2f, .21f), team, .08f, .48f);
                body.Box(V(0, 1.29f, i * 1.94f), V(.89f, .17f, .26f), Ink, .04f);
                body.Box(V(0, 1.40f, i * 1.94f), V(1, .08f, .31f), Shell, .035f);
                body.Box(V(0, 1.445f, i * 1.94f), V(.76f, .018f, .08f), team, 0, 2);
                for (int j = -1; j <= 1; j += 2)
                {
                    body.Box(V(j * 1.19f, 1.322f, i * 1.93f), V(.32f, .242f, .36f), team, .09f, .42f);
                    for (int k = 0; k < 4; k++)
                        body.Box(V(i * 1.285f, .90f, j * (1.55f - .21f * k)), V(.025f, .23f, .10f), team, 0, .81f, Q(27, 0, 0));
                }
                body.Box(V(0, .87f, i * 2.06f), V(.94f, .205f, .045f), Ink, .02f);
                body.Box(V(0, .87f, i * 2.09f), V(.78f, .045f, .025f), team, 0, 1);
            }
            Part(root, "Chassis", body);

            var ice = new Sculpt();
            const int red = 0xE32472, blue = 0x2353CE;
            ice.Box(Y * 1.256f, V(2.25f, .008f, .034f), red);
            ice.Ring(Y * 1.26f, X * .41f, Z * .41f, .024f, red);
            ice.Rod(Y * 1.255f, Y * 1.267f, .075f, red);
            for (int i = -1; i <= 1; i += 2)
            {
                int c = i > 0 ? red : blue;
                ice.Box(V(0, 1.256f, i * .87f), V(2.23f, .009f, .035f), blue);
                ice.Ring(V(0, 1.26f, i * 1.87f), X * .68f, -i * Z * .56f, .023f, c, 0, 24, 180);
                for (int j = -1; j <= 1; j += 2)
                {
                    var p = V(j * .69f, 1.26f, i * 1.12f);
                    ice.Ring(p, X * .147f, Z * .147f, .014f, c, 0, 16);
                    ice.Rod(p, p + Y * .01f, .044f, c);
                }
                var mallet = new Sculpt();
                mallet.Rod(Vector3.zero, Y * .072f, .22f, Ink, 0, 24);
                mallet.Rod(Y * .05f, Y * .12f, .217f, c, .25f, 24, .185f);
                mallet.Rod(Y * .12f, Y * .245f, .107f, c, .22f, 18, .086f);
                mallet.Ball(Y * .25f, V(.105f, .068f, .105f), c, .45f);
                Part(root, i > 0 ? "Striker Red" : "Striker Blue", mallet).transform.localPosition = V(i * .25f, 1.27f, i * 1.32f);
            }
            Part(root, "Rink", ice);
            var puck = new Sculpt();
            puck.Rod(Vector3.zero, Y * .075f, .128f, Ink, 0, 24);
            puck.Ring(Y * .077f, X * .076f, Z * .076f, .013f, Gold, .8f);
            Part(root, "Puck", puck).transform.localPosition = V(.42f, 1.27f, -.27f);

            var score = new Sculpt();
            score.Rod(V(-1.23f, 1.40f, 0), V(-1.23f, 1.72f, 0), .067f, Ink);
            score.rotation = Q(26, -68, 0);
            score.origin = V(-1.23f, 1.765f, 0);
            score.phase = 1;
            score.Box(Vector3.zero, V(1.23f, .46f, .145f), Blue, .066f);
            score.Box(-Z * .065f, V(1.15f, .39f, .08f), Ink, .037f);
            score.Letters("02-01", -Z * .113f, .035f, Gold, 2.1f);
            Part(root, "Score", score);
        }
    }
}

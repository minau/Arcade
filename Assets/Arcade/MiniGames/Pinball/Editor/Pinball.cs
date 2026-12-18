using Arcade.Pinball;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Arcade.Editor
{
    public sealed partial class RoomGenerator
    {
        void Pinball(GameObject root)
        {
            Collider(root, V(0, 2.1f, 1.48f), V(2, 1.49f, .5f));
            var theme = AssetDatabase.LoadAssetAtPath<PinballTheme>(GalaxyTheme);
            if (theme && theme.cabinet && AssetDatabase.GetAssetPath(theme.cabinet) != DefaultOutput + "/Pinball.prefab")
            {
                CopyCabinetArt(theme.cabinet.transform, root.transform);
                return;
            }
            Part(root, "Cosmos", Fronton());
            Deck(root);
        }

        // Import geometry only. The room owns all interaction, colliders and selection.
        static void CopyCabinetArt(Transform source, Transform parent)
        {
            var art = new GameObject(source.name);
            art.transform.SetParent(parent, false);
            art.transform.SetLocalPositionAndRotation(source.localPosition, source.localRotation);
            art.transform.localScale = source.localScale;
            art.SetActive(source.gameObject.activeSelf);
            if (source.TryGetComponent(out MeshFilter mesh) && source.TryGetComponent(out MeshRenderer renderer))
            {
                art.AddComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
                art.AddComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
            }
            foreach (Transform child in source) CopyCabinetArt(child, art.transform);
        }

        Sculpt Fronton()
        {
            var body = new Sculpt();
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                {
                    var foot = V(i * .84f, .06f, j * 1.48f);
                    body.Rod(foot, V(i * .73f, 1.13f, j * 1.36f), .083f, Steel, 0, 10, .126f);
                    body.Rod(foot - Y * .053f, foot + Y * .077f, .137f, Ink);
                    body.Rod(foot + Y * .077f, foot + Y * .119f, .115f, Pink, 1.28f);
                }
            body.Box(V(0, 2.13f, 1.53f), V(2.07f, 1.53f, .44f), Plum, .149f);
            body.Box(V(0, 2.18f, 1.31f), V(1.95f, 1.32f, .16f), Pink, .075f, 1);
            body.Box(V(0, 2.18f, 1.233f), V(1.825f, 1.18f, .109f), Ink, .047f);
            body.phase = 2;
            body.Letters(Shared.Copy.Galaxy, V(0, 1.9f, 1.155f), .024f, Ice, 1.78f);
            Planet(body, V(0, 2.435f, 1.15f), .268f);
            for (int i = -1; i <= 1; i += 2)
            {
                body.Star(V(i * .619f, 2.38f, 1.16f), Y * .16f, X * .16f, Gold, 2);
                body.Star(V(i * .745f, 2.61f, 1.16f), Y * .069f, X * .069f, Milk, 2, 4);
            }
            return body;
        }

        void Deck(GameObject root)
        {
            var deck = new GameObject("Playfield");
            deck.transform.SetParent(root.transform, false);
            deck.transform.localPosition = Y * 1.31f;
            deck.transform.localRotation = Q(-7, 0, 0);
            var shell = new Sculpt();
            shell.Box(-Y * .304f, V(1.96f, .60f, 3.47f), Plum, .134f);
            shell.Box(-Y * .432f, V(1.979f, .06f, 3.37f), Pink, .028f, 1.25f);
            shell.Box(-Y * .076f, V(1.97f, .15f, 3.44f), Lilac, .07f);
            shell.Box(Vector3.zero, V(1.79f, .045f, 3.3f), 0x212261, .018f);
            shell.Box(V(0, .098f, -1.62f), V(1.944f, .29f, .235f), Plum, .085f);
            shell.Box(V(0, -.225f, -1.734f), V(.528f, .324f, .04f), Ink, .018f);
            shell.Box(V(0, -.20f, -1.765f), V(.267f, .08f, .035f), Gold, 0, 1);
            for (int i = -1; i <= 1; i += 2)
            {
                shell.Box(X * i * .911f + Y * .1f, V(.143f, .285f, 3.31f), Pink, .056f, .46f);
                shell.Box(X * i * .911f + Y * .244f, V(.052f, .023f, 3.18f), Milk, .01f, 1.5f);
                shell.Rod(V(i * .958f, -.175f, -1.29f), V(i * 1.027f, -.175f, -1.29f), .089f, Gold, .64f);
                for (int j = 0; j < 4; j++) shell.Star(V(.995f * i, -.268f, j * .72f - 1), Y * .126f, Z * i * .126f, j % 2 == 0 ? Gold : Ice, 1.3f);
            }
            Part(deck, "Cabinet", shell);

            var art = new Sculpt();
            art.Star(V(-.06f, .025f, -.32f), Z * .63f, X * .575f, Lilac, .23f, 8);
            art.Ring(V(-.06f, .049f, -.32f), Z * .394f, X * .394f, .012f, Ice, 1, 32);
            art.Star(V(-.06f, .031f, -.32f), Z * .324f, X * .324f, Pink, .56f);
            art.Star(V(-.06f, .035f, -.32f), Z * .18f, X * .18f, Gold, 1.45f);
            for (int i = 0; i < 13; i++)
            {
                art.phase = i * .76f + .1f;
                art.Rod(V(.57f, .028f, -1.28f + i * .183f), V(.57f, .053f, -1.28f + i * .183f), .039f, i % 2 == 0 ? Pink : Ice, 2);
                art.Rod(V(-.726f, .028f, -1.24f + i * .183f), V(-.726f, .053f, -1.24f + i * .183f), .039f, Gold, 1.85f);
            }
            Part(deck, "Stardust", art);
            for (int i = 0; i < 3; i++)
            {
                int c = i == 1 ? Gold : Pink;
                var bumper = new Sculpt { phase = 1 + i * 2 };
                bumper.Rod(Vector3.zero, Y * .123f, .148f, Steel, 0, 18);
                bumper.Rod(Y * .122f, Y * .176f, .177f, c, 1.4f, 22);
                bumper.Rod(Y * .176f, Y * .188f, .125f, Plum, 0, 18);
                bumper.Star(Y * .19f, Z * .09f, X * .09f, Milk, 1.9f);
                Part(deck, "Bumper " + i, bumper).transform.localPosition = V((i - 1) * .349f - .07f, .025f, i == 1 ? .808f : .399f);
            }
            for (int i = -1; i <= 1; i += 2)
            {
                var flipper = new Sculpt();
                flipper.Rod(Vector3.zero, X * (-i) * .37f, .087f, Milk, .5f, 14, .054f);
                flipper.Rod(-Y * .074f, Y * .094f, .099f, Pink, 1);
                flipper.Rod(Y * .09f, Y * .102f, .06f, Gold, 1);
                var t = Part(deck, "Flipper " + i, flipper).transform;
                t.localPosition = V(i * .462f - .074f, .112f, -1.127f);
                t.localRotation = Q(0, -i * 29, 0);
                var rail = new Sculpt();
                for (int j = 0; j < 2; j++)
                {
                    float x = -.078f + i * (.584f + j * .124f);
                    rail.Tube(.023f, j == 0 ? Ice : Gold, 1.16f, V(x - i * .107f, .06f, -.81f), V(x, .08f, -.64f),
                        V(x, .15f, .143f), V(x, .188f, .799f), V(x - i * .147f, .174f, 1.042f), V(-.074f, .066f, 1.16f + j * .117f));
                }
                for (int j = 0; j < 3; j++)
                    rail.Box(V(i * .55f - .08f, .086f, -.28f + .153f * j), V(.08f, .117f, .096f), Gold, .023f, 1);
                Part(deck, "Ramp and targets " + i, rail);
            }
            var launcher = new Sculpt();
            launcher.Box(V(.675f, .096f, -.28f), V(.047f, .155f, 2.46f), Steel, .02f);
            launcher.Rod(V(.758f, .118f, -1.968f), V(.758f, .118f, -1.15f), .037f, Steel);
            launcher.Ball(V(.758f, .118f, -1.962f), R(.119f), Gold, .43f);
            Part(deck, "Launcher", launcher);
            var orb = new Sculpt();
            orb.Ball(Vector3.zero, R(.078f), Milk, .44f, 18);
            Part(deck, "Ball", orb).transform.localPosition = V(.759f, .105f, -1.061f);
            var glass = new Sculpt { alpha = 29 };
            glass.Face(V(-.84f, .226f, -1.5f), V(-.84f, .226f, 1.29f), V(.84f, .226f, 1.29f), V(.84f, .226f, -1.5f), 0xBCEDFF);
            glass.alpha = 48;
            glass.Face(V(-.82f, .227f, .25f), V(-.82f, .227f, .58f), V(.45f, .227f, 1.29f), V(.81f, .227f, 1.29f), Milk);
            Part(deck, "Glass", glass, "Veil");
        }
    }
}

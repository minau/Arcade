using Arcade.Mascot;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arcade.Editor
{
    public sealed partial class RoomGenerator
    {
        public const string MascotOutput = "Assets/Arcade/Shared/Mascot/Generated";
        public const string MascotPrefab = MascotOutput + "/Moka.prefab";

        [MenuItem("Tools/Arcade/Generate Moka")]
        public static void GenerateMoka()
        {
            if (!AssetDatabase.IsValidFolder(MascotOutput)) AssetDatabase.CreateFolder("Assets/Arcade/Shared/Mascot", "Generated");
            new RoomGenerator(MascotOutput).BuildMoka();
            AssetDatabase.SaveAssets();
        }

        void BuildMoka()
        {
            MaterialFor("Toffee");
            const int coat = 0xA94C29, chestnut = 0x85341F, honey = 0xF9A04F, caramel = 0xDD6C2C;
            const int nose = 0x281829, yellow = 0xFFD21B, orange = 0xFF810F;
            var root = new GameObject("Moka", typeof(DachshundRig));
            var rig = root.GetComponent<DachshundRig>();
            Transform Bone(string name, Transform parent, Vector3 pos)
            {
                var joint = new GameObject(name).transform;
                joint.SetParent(parent, false);
                joint.localPosition = pos;
                return joint;
            }
            GameObject Skin(Transform bone, Sculpt geometry) => Part(bone.gameObject, "Skin", geometry, "Toffee");
            rig.spine = Bone("Spine", root.transform, Y * .46f);
            var torso = new Sculpt();
            torso.Loft(coat, 24, (-1,0,0,.005f,.005f), (-.93f,0,0,.191f,.18f), (-.74f,0,0,.298f,.286f),
                (-.42f,0,.017f,.276f,.257f), (.02f,0,.02f,.275f,.27f), (.48f,0,.042f,.32f,.326f),
                (.70f,0,.138f,.294f,.317f), (.815f,0,.19f,.15f,.219f), (.84f,0,.24f,.004f,.004f));
            torso.Ball(V(0,-.074f,.605f), V(.216f,.203f,.199f), honey, 0, 18);
            Skin(rig.spine, torso);
            rig.feet = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                float sign = i % 2 == 0 ? -1 : 1;
                var leg = rig.feet[i] = Bone("Paw" + i, rig.spine, V(sign * .197f, -.115f, i < 2 ? .54f : -.73f));
                var paw = new Sculpt { rotation = Q(90, 0, 0) };
                paw.Loft(coat, 12, (-.116f,0,0,.02f,.02f), (0,0,0,.135f,.15f), (.165f,0,0,.104f,.105f), (.28f,0,.025f,.09f,.09f));
                paw.rotation = Quaternion.identity;
                paw.Ball(V(0,-.257f,.066f), V(.127f,.103f,.177f), honey, 0, 12);
                for (int j = -1; j <= 1; j++) paw.Ball(V(j * .066f,-.27f,.198f), V(.052f,.055f,.059f), honey, 0, 9);
                Skin(leg, paw);
            }
            rig.tail = Bone("Tail", rig.spine, V(0,.09f,-.9f));
            var tail = new Sculpt { rotation = Q(0,180,0) };
            tail.Loft(chestnut, 12, (0,0,0,.071f,.072f), (.18f,0,.08f,.062f,.059f), (.32f,0,.31f,.046f,.059f),
                (.45f,.01f,.368f,.035f,.04f), (.49f,.022f,.35f,.004f,.004f));
            Skin(rig.tail, tail);

            rig.head = Bone("Head", rig.spine, V(0,.52f,.65f));
            var head = new Sculpt();
            head.Loft(coat, 28, (-.479f,0,.116f,.003f,.003f), (-.385f,0,.103f,.289f,.29f),
                (-.122f,0,.109f,.445f,.426f), (.108f,0,.089f,.458f,.41f), (.313f,0,.04f,.351f,.309f),
                (.431f,0,-.02f,.194f,.173f), (.444f,0,-.03f,.006f,.006f));
            head.Loft(caramel, 20, (.198f,0,-.036f,.085f,.059f), (.325f,0,-.044f,.274f,.139f),
                (.59f,0,-.046f,.224f,.112f), (.735f,0,-.006f,.159f,.092f), (.759f,0,.01f,.01f,.01f));
            head.Ball(V(0,.045f,.725f), V(.164f,.122f,.139f), nose, 0, 22);
            head.Ball(V(.043f,.109f,.831f), V(.048f,.025f,.015f), 0xFFEADF, .35f);
            for (int s = -1; s <= 1; s += 2)
            {
                head.Ball(V(s * .215f,.344f,.263f), V(.098f,.041f,.048f), honey, 0, 15, Q(0,s*21,-s*12));
                head.Ball(V(s * .34f,-.013f,.283f), V(.11f,.058f,.044f), 0xFF796A, 0, 12, Q(0,46*s,0));
                for (int k = 0; k < 3; k++)
                    head.Ball(V(s * (.246f - .010f*k),-.041f + (k%2)*.035f,.475f+k*.047f), R(.016f), chestnut, 0, 8);
                var ear = Bone(s < 0 ? "EarL" : "EarR", rig.head, V(.357f*s,.275f,-.04f));
                var flap = new Sculpt { rotation = Q(90,0,0) };
                flap.Loft(chestnut, 18, (-.056f,0,0,.02f,.041f), (0,.056f*s,0,.078f,.119f),
                    (.17f,.142f*s,-.022f,.078f,.172f), (.444f,.158f*s,-.09f,.081f,.201f),
                    (.625f,.135f*s,-.093f,.082f,.184f), (.731f,.099f*s,-.036f,.056f,.124f),
                    (.767f,.09f*s,-.01f,.005f,.007f));
                Skin(ear, flap);
                if (s < 0) rig.earsLeft = ear; else rig.earsRight = ear;
            }
            Skin(rig.head, head);
            rig.eyes = Bone("Blink", rig.head, Y * .148f);
            var eyes = new Sculpt();
            for (int s = -1; s <= 1; s += 2)
            {
                var p = V(s * .214f,0,.34f);
                eyes.Ball(p, V(.142f,.166f,.104f), 0xFFF9E8, 0, 18);
                eyes.Ball(p + V(-s * .008f,0,.058f), V(.112f,.139f,.074f), 0x301629, 0, 18);
                eyes.Ball(p + V(.019f,.057f,.126f), R(.043f), 0xFFFFFF, .44f, 10);
                eyes.Ball(p + V(-.052f,-.035f,.124f), R(.017f), 0xFFF1CF, .15f, 8);
            }
            Skin(rig.eyes, eyes);
            var grin = Bone("Grin", rig.head, Vector3.zero);
            rig.smile = grin.gameObject;
            var jaw = new Sculpt();
            // The smile sweeps up over both cheeks, visible from the side as well as head-on.
            jaw.Loft(0x441125, 22, (.18f,0,-.115f,.04f,.04f), (.329f,0,-.148f,.244f,.114f),
                (.467f,0,-.198f,.224f,.137f), (.605f,0,-.187f,.19f,.109f), (.677f,0,-.142f,.071f,.021f));
            jaw.Ball(V(0,-.293f,.401f), V(.189f,.072f,.217f), honey, 0, 19);
            for (int s = -1; s <= 1; s += 2)
            {
                jaw.Tube(.023f, nose, 0, V(.12f*s,-.174f,.614f), V(.202f*s,-.144f,.526f),
                    V(.248f*s,-.12f,.423f), V(.285f*s,-.087f,.322f), V(.298f*s,-.051f,.302f));
                jaw.Ball(V(.297f*s,-.057f,.298f),R(.029f),nose,0,10);
                jaw.Ball(V(.126f*s,-.095f,.546f), V(.117f,.07f,.147f), 0xF3883D,0,19,Q(0,13*s,0));
            }
            Skin(grin, jaw);
            rig.tongue = Bone("Tongue", grin, V(0,-.226f,.546f));
            var tongue = new Sculpt();
            tongue.Loft(0xFF596E, 18, (0,0,0,.119f,.043f), (.117f,0,.018f,.129f,.054f),
                (.179f,0,-.028f,.105f,.052f), (.207f,0,-.068f,.063f,.038f), (.215f,0,-.081f,.006f,.005f));
            tongue.Tube(.008f,0xCE3653,0,V(0,.066f,.108f),V(0,.05f,.155f),V(0,.019f,.19f));
            Skin(rig.tongue, tongue);
            var oh = Bone("Surprise", rig.head, Vector3.zero);
            rig.startled = oh.gameObject;
            var mouth = new Sculpt();
            mouth.Ball(V(0,-.226f,.408f), V(.096f,.111f,.13f), nose);
            Skin(oh, mouth);
            var hat = Bone("Snow", rig.head, Y * .485f);
            rig.snow = hat.gameObject;
            var snow = new Sculpt();
            for (int n = -2; n <= 2; n++) snow.Ball(V(n*.116f,-n*n*.02f,.025f),V(.14f,.132f,.242f), 0xF5FCFF);
            snow.Ball(V(.05f,.098f,.01f),V(.187f,.14f,.16f),0xFFFFFF);
            Skin(hat, snow);

            rig.scarf = Bone("Scarf", rig.spine, V(0,.272f,.612f));
            var knot = new Sculpt { rotation = Q(-9,0,0) };
            knot.Ring(-Y * .041f, X * .324f, Z * .319f, .098f, orange, .12f);
            knot.Ring(Y * .022f, X * .327f, Z * .344f, .112f, yellow, .16f);
            knot.Ball(V(.308f,.033f,-.198f), V(.139f,.142f,.137f), yellow, .1f);
            Skin(rig.scarf, knot);
            rig.pennant = Bone("ScarfRoot", rig.scarf, V(.32f,.055f,-.221f));
            var silk = new Sculpt { rotation = Q(0,180,0) };
            silk.Loft(yellow, 14, (0,0,0,.074f,.052f), (.22f,0,.062f,.134f,.037f),
                (.44f,0,.043f,.143f,.031f), (.632f,0,.003f,.138f,.035f));
            Skin(rig.pennant, silk);
            rig.fringe = Bone("ScarfTip", rig.pennant, -Z * .61f);
            var tip = new Sculpt { rotation = Q(0,180,0) };
            tip.Loft(yellow, 14, (0,0,0,.14f,.032f), (.193f,0,-.033f,.138f,.035f),
                (.386f,0,.01f,.147f,.027f), (.575f,0,.09f,.15f,.021f));
            tip.Box(V(0,.038f,.448f), V(.299f,.055f,.059f), orange, .012f, 0, Q(-21,0,0));
            for (int i = -3; i <= 3; i++) tip.Rod(V(i*.041f,.082f,.56f),V(i*.044f,.122f,.674f-.013f*(i%2)),.017f,yellow);
            Skin(rig.fringe, tip);
            rig.Pose(DogPose.Rest, 0);
            PrefabUtility.SaveAsPrefabAsset(root, MascotPrefab);
            Object.DestroyImmediate(root);
        }
    }
}

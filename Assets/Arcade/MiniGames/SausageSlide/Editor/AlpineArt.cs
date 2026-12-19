using Arcade.Core;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Arcade.Editor
{
    public sealed partial class RoomGenerator
    {
        const int Snow = 0xFBFDFF, Melt = 0x95BEEC, DeepPine = 0x19526A, Leaf = 0x18867D;
        const int Poppy = 0xF2343E, Flame = 0xFF7634, Oak = 0x934032, Cedar = 0xFFAD5A;

        // Alternate branch lengths and drooping tips give snow and needles the same silhouette.
        static void Fir(Sculpt m, Vector3 p, float h, int seed)
        {
            m.Rod(p - Y * .09f, p + Y * h * .5f, h * .068f, Oak, 0, 7, h * .043f);
            for (int j = 0; j < 4; j++)
            {
                float size = h * (.29f - .042f * j);
                var b = p + Y * h * (.21f + .157f * j);
                var apex = b + Y * h * (.29f + .03f * j);
                Vector3 Point(int i)
                {
                    float a = PI * i / 8 + j * 1.57f + seed;
                    float r = size * (i % 2 == 0 ? 1 : .72f) * (1 + Sin(4 * a + seed) * .08f);
                    return b + V(Cos(a) * r, i % 2 == 0 ? -.14f * size : .063f * size, Sin(a) * r);
                }
                for (int i = 0; i < 16; i++)
                {
                    Vector3 a = Point(i), c = Point(i + 1);
                    Vector3 u = Vector3.Lerp(a, apex, .38f), v = Vector3.Lerp(c, apex, .38f);
                    m.Face(c, a, u, v, j == 0 ? DeepPine : Leaf);
                    a = Vector3.Lerp(a, apex, .14f) + Y * .03f;
                    c = Vector3.Lerp(c, apex, .14f) + Y * .03f;
                    m.Face(c, a, u + Y * .13f, v + Y * .13f, i % 3 == 0 ? 0xDCEEFF : Snow);
                    m.Face(v + Y * .13f, u + Y * .13f, apex + Y * .055f, apex + Y * .055f, Snow);
                }
            }
        }

        static void Boulder(Sculpt m, Vector3 p, float r)
        {
            var tilt = Q(13, 30, -9);
            m.Ball(p + Y * .27f*r, V(.92f,.84f,.78f)*r, 0x494775, 0, 7, tilt);
            m.Ball(p + Y * .74f*r, V(.828f,.42f,.712f)*r, Snow, 0, 9, tilt);
            m.Ball(p + V(-.61f,.22f,-.41f)*r, V(.3f,.33f,.28f)*r, 0x757097, 0, 6);
        }

        static void Stripe(Sculpt m, Vector3 p, float size, int tint)
        {
            for (int s = -1; s <= 1; s += 2)
                m.Box(p + X * s * .37f * size, V(.86f,.026f,.22f)*size, tint, .009f, .14f, Q(0, -s * -26, 0));
        }

        static void JumpRamp(Sculpt m)
        {
            const float length = SlideCourse.RampLength, lip = SlideCourse.Lip;
            Vector3 At(float t) => V(0, lip*t*t + .04f, (t-1)*length);
            for (int i = 0; i < 12; i++)
            {
                var a = At(i/12f);
                var b = At((i+1)/12f);
                m.Face(a-X*1.52f, b-X*1.52f, b+X*1.52f, a+X*1.52f, i%2 == 0 ? Flame : 0xFF8A37);
                for (int j = -1; j <= 1; j += 2)
                {
                    Vector3 x = X * j * 1.5f;
                    m.Rod(a+x, b+x, .095f, 0xFFD43F, .12f, 7);
                    var bottom = V(x.x,-.12f,0);
                    m.Face(a+x, bottom+Z*a.z, bottom+Z*b.z, b+x, Oak);
                    m.Face(b+x, bottom+Z*b.z, bottom+Z*a.z, a+x, Oak);
                }
                if (i%3 != 1) continue;
                m.origin = At((i+.4f)/12) + Y * .035f;
                m.rotation = Q(-Atan(2 * lip * i / (12*length))*Rad2Deg,0,0);
                Stripe(m, Vector3.zero, 1.27f, Snow);
                m.origin = Vector3.zero;
                m.rotation = Quaternion.identity;
            }
        }

        static Sculpt Sled()
        {
            var m = new Sculpt();
            for (int sign = -1; sign <= 1; sign += 2)
            {
                m.origin = X * .435f * sign;
                m.Loft(Poppy, 14, (-1.24f,0,.123f,.023f,.024f), (-1.17f,0,.077f,.098f,.061f),
                    (-.91f,0,.05f,.091f,.059f), (.81f,0,.05f,.091f,.057f),
                    (1.14f,0,.136f,.088f,.063f), (1.29f,0,.321f,.073f,.073f), (1.24f,0,.486f,.042f,.032f));
                m.Rod(V(0,.077f,-1.07f), V(0,.077f,.98f), .031f, Milk);
                m.Rod(V(0,.051f,-.774f), V(0,.259f,-.625f), .067f, 0x553150);
                m.Rod(V(0,.051f,.774f), V(0,.259f,.625f), .067f, 0x553150);
                m.Box(Y*.291f,V(.152f,.149f,2.24f), Poppy,.071f);
                m.Box(Y*.315f,V(.165f,.034f,2.131f),Gold,.014f,.1f);
                m.Ball(V(0,.3f,-1.106f),V(.087f,.076f,.056f),Gold,.06f);
            }
            m.origin = Vector3.zero;
            m.Box(Y*.212f,V(.957f,.134f,2.164f),Oak,.065f);
            for (int i = -2; i <= 2; i++)
                m.Box(V(i*.156f,.299f,0),V(.143f,.09f,2.17f),i%2 == 0 ? Cedar : 0xE97C3E,.037f);
            m.Box(V(0,.317f,-1.085f), V(1.034f,.233f,.134f), Poppy,.062f);
            m.Star(V(0,.32f,-1.16f),Y*.119f,X*.119f,Gold,.25f);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Box(V(.264f*s,.328f,-1.16f),V(.183f,.065f,.022f),Milk,.009f,0,Q(0,0,20*s));
                m.Tube(.023f,Gold,0,V(.437f*s,.45f,1.24f), V(.369f*s,.519f,.9f),V(.22f*s,.448f,.682f));
            }
            return m;
        }

        static Sculpt SnowProp(int index)
        {
            var m = new Sculpt();
            switch (index)
            {
                case 0:
                    Fir(m, Vector3.zero, 3.78f, 1);
                    m.Rod(.23f*Y,.51f*Y,.278f,Poppy);
                    break;
                case 1:
                    Boulder(m,Vector3.zero,1.05f);
                    break;
                case 2:
                    m.Rod(X*-1.38f+Y*.42f,X*1.38f+Y*.42f,.46f,Oak,0,11);
                    m.Ball(Y*.756f,V(1.37f,.201f,.399f),Snow,0,12);
                    for (int s = -1; s <= 1; s+=2)
                    {
                        var a = X*1.381f*s+Y*.42f;
                        m.Rod(a,a+X*.017f*s,.365f,Cedar,0,12);
                        m.Ring(a+X*.026f*s,Y*.262f,Z*.262f,.022f,Oak,0,15);
                        m.Rod(a*.77f+Y*.01f,a*.77f-X*.141f*s+Y*.01f,.47f,Flame,0,11);
                    }
                    break;
                case 3:
                    for (int i = -1; i <= 1; i++) m.Ball(V(i*.47f,.09f,.05f*i),V(.61f,i==0?.64f:.43f,.48f),i==0?0xBCE7FD:Melt,0,9);
                    m.Ball(Y*.458f,V(.58f,.35f,.48f),Snow,0,10);
                    break;
                case 4:
                    for (int s = -1; s <= 1; s+=2)
                        m.Box(V(s*1.102f,.58f,0),V(.17f,1.45f,.23f),Oak,.04f);
                    m.Box(Y*.84f,V(2.93f,.69f,.19f),Poppy,.04f);
                    for (int i = -2; i <= 2; i++)
                        m.Box(V(i*.56f,.84f,-.107f),V(.232f,.652f,.036f),Snow,.012f,0,Q(0,0,-28));
                    m.Box(Y*1.225f,V(3,.19f,.31f),Snow,.082f);
                    break;
                case 5:
                    JumpRamp(m);
                    break;
                case 6:
                    m.Rod(-Y*.145f,Y*1.065f,.046f,0x35467F,0,7);
                    m.Rod(Y*.497f,Y*.74f,.052f,Snow,0,7);
                    m.Box(Y*1.025f,V(.165f,.48f,.157f),Poppy,.055f);
                    m.Ball(Y*1.264f,R(.102f),Snow,0,7);
                    break;
                case 7:
                    Fir(m,V(0,-.52f,0),6.8f,1);
                    Fir(m,V(2.24f,-.59f,2),5.24f,3);
                    Fir(m,V(1.6f,-.51f,-3.18f),4.21f,4);
                    Boulder(m,V(-.96f,-.141f,-1.77f),1.26f);
                    break;
                case 8:
                    for (int j = 0; j < 24; j++)
                    {
                        var t = j * 2 * PI / 24;
                        var p = V(Sin(t),0,Cos(t));
                        int tint = j%3 == 1 ? 0x7787C6 : 0x987EB5;
                        m.origin = p*(78 + j%4*6);
                        float h = 46 + Sin(j*71)*14;
                        var peak = V(Sin(j)*6,h,0);
                        for (int i = 0; i < 10; i++)
                        {
                            Vector3 Foot(int k) => V(30*Cos(k*PI/5),-11,28*Sin(k*PI/5));
                            Vector3 Cap(int k) => Vector3.Lerp(Foot(k),peak,.51f+.19f*(k%2));
                            var a = Foot(i); var b = Foot(i+1);
                            var u = Cap(i); var v = Cap(i+1);
                            m.Face(b,a,u,v,tint);
                            m.Face(v,u,peak,peak,Snow);
                        }
                    }
                    break;
                case 9:
                    m.Loft(Flame,18, (-.1f,0,0,.1f,.1f), (.9f,0,0,1.41f,1.41f),
                        (2.31f,0,0,2.265f,2.265f),(3.43f,0,0,2.09f,2.09f),(4.5f,0,0,1.26f,1.26f),(4.85f,0,0,.012f,.012f));
                    m.Ring(Z*2.7f,X*2.27f,Y*2.27f,.164f,Milk);
                    m.Ring(Z*2.14f,X*2.227f,Y*2.227f,.126f,Gold);
                    for (int s = -1; s <= 1; s+=2) m.Rod(V(s*.64f,0,.26f),V(s*.41f,0,-.86f),.048f,Oak);
                    m.Box(-Z*1.16f,V(1.06f,1.06f,.8f),Oak,.121f);
                    break;
                case 10:
                    m.Ball(Vector3.zero, V(.64f,.026f,1.23f),0x92ACDC,0,12);
                    break;
            }
            return m;
        }
    }
}

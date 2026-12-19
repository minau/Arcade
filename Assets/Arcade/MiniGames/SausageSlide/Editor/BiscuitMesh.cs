using UnityEngine;

namespace Arcade.Editor
{
    internal sealed partial class Sculpt
    {
        // A stamped, bevelled biscuit with four lobes. Each quadrant is a fan
        // around the lobe, so that the little notch between the ends stays open.
        public void Biscuit(int fill = 0xFFAD26, int crust = 0xC95A10)
        {
            Vector2[] rim = {
                new(0,.162f), new(.21f,.162f), new(.264f,.184f), new(.29f,.253f),
                new(.336f,.313f), new(.417f,.352f), new(.50f,.35f), new(.569f,.323f),
                new(.63f,.262f), new(.66f,.198f), new(.664f,.133f), new(.641f,.064f), new(.594f,0)
            };
            for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
            {
                var anchor = new Vector3(.39f*x,0,0);
                Vector3 Edge(int index, float scale, float z)
                {
                    Vector2 p = rim[index];
                    return new Vector3(p.x*x*scale,p.y*y*scale,z);
                }
                int center = Vertex(anchor - Vector3.forward*.14f,Vector3.back,fill,.16f);
                // Close the four inner wedges between each lobe and the bridge.
                int middle = Vertex(-Vector3.forward*.14f,Vector3.back,fill,.16f);
                int seam = Vertex(Edge(0,.83f,-.14f),Vector3.back,fill,.14f);
                if (x*y > 0) Triangle(middle,seam,center);
                else Triangle(middle,center,seam);
                for (int i = 0; i < rim.Length-1; i++)
                {
                    int a = x*y > 0 ? i : i+1, b = x*y > 0 ? i+1 : i;
                    Vector3 u = Edge(a,.83f,-.14f), v = Edge(b,.83f,-.14f);
                    int left = Vertex(u,Vector3.back,fill,.14f);
                    int right = Vertex(v,Vector3.back,fill,.14f);
                    Triangle(center,left,right);
                    Face(u,Edge(a,.93f,-.108f),Edge(b,.93f,-.108f),v,0xFFE36A,.24f);
                    Face(Edge(a,.93f,-.108f),Edge(a,1,-.052f),Edge(b,1,-.052f),Edge(b,.93f,-.108f),crust);
                    Face(Edge(a,1,-.052f),Edge(a,1,.086f),Edge(b,1,.086f),Edge(b,1,-.052f),0x843511);
                }
                Ball(new Vector3(x*.447f,y*.181f,-.145f),new Vector3(.029f,.029f,.009f),0xB34C0D,0,7);
            }
            if (fill != 0xFFAD26) return;
            Ball(new Vector3(0,-.041f,-.143f),new Vector3(.092f,.059f,.014f),0x8B380B,0,10);
            for (int k = -1; k <= 1; k++)
                Ball(new Vector3(k*.082f,k == 0 ? .071f : .042f,-.142f),new Vector3(.032f,.037f,.014f),0x8B380B,0,8);
            Star(new Vector3(.56f,.381f,-.13f),Vector3.up*.121f,Vector3.right*.092f,0xFFF9BD,.45f,4);
        }
    }
}

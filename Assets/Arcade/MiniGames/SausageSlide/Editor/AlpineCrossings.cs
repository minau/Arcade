using Arcade.Core;
using UnityEngine;

namespace Arcade.Editor
{
    public sealed partial class RoomGenerator
    {
        void BuildCrossings(Arcade.SausageSlide.SnowWorld world)
        {
            var branch = new Sculpt();
            Fir(branch,-X*9.2f,6.1f,2);
            Fir(branch,X*9.2f,5.7f,3);
            // Low, snow-covered branch with down chevrons readable against the sky.
            branch.Rod(V(-9.2f,1.34f,0),V(9.2f,1.34f,0),.27f,Oak,0,10,.23f);
            for (int i = -5; i <= 5; i++)
            {
                var p = V(i*1.63f,1.34f,0);
                branch.Rod(p,p+V(.74f,.51f,.11f),.131f,Oak,0,7,.037f);
                branch.Ball(p+Y*.213f,V(.941f,.17f,.238f),Snow,0,9);
                if (i%2 != 0) continue;
                branch.Box(p-Z*.22f,V(.91f,.72f,.164f),Poppy,.076f);
                for (int j = -1; j <= 1; j+=2)
                    branch.Box(p+V(j*.157f,0,-.32f),V(.487f,.147f,.034f),Snow,.01f,.26f,Q(0,0,32*j));
            }
            world.branch = Store("LowBranch.asset",branch.Bake());

            var trees = new Sculpt();
            Fir(trees,Vector3.zero,7.18f,2);
            trees.Box(V(0,5.25f,-1.08f),V(.92f,.89f,.154f),Poppy,.106f);
            for (int j = -1; j <= 1; j+=2)
                trees.Box(V(0,5.25f,-1.18f),V(.726f,.135f,.04f),Snow,.03f,.14f,Q(0,0,45*j));
            world.canopy = Store("Canopy.asset",trees.Bake());

            var gate = new Sculpt();
            gate.Ring(Vector3.zero,X*.69f,Y*.69f,.065f,0x047773,.13f);
            gate.Ring(-Z*.036f,X*.646f,Y*.646f,.041f,0x66FFEB,.3f);
            for (int j = -1; j <= 1; j+=2)
                gate.Box(V(.163f*j,0,0),V(.49f,.142f,.076f),0x07998A,.036f,.1f,Q(0,0,-36*j));
            world.passage = Store("ClearLane.asset",gate.Bake());

            var shot = new Sculpt();
            shot.Ball(Vector3.zero,V(.568f,.561f,.57f),0x80AEEC,0,13);
            shot.Ball(V(-.044f,.058f,-.044f),V(.523f,.521f,.53f),Snow,0,13);
            for (int i = 0; i < 10; i++)
            {
                float a = i * 2.4f;
                var p = V(Mathf.Cos(a),Mathf.Sin(a),.3f*(i%3-1));
                shot.Ball(p*.453f,Vector3.one*(.123f+.016f*(i%4)),i%2==0?Snow:0xD6EEFF,0,7);
            }
            world.snowball = Store("Snowball.asset",shot.Bake());
            var target = new Sculpt();
            for (int i = 0; i < 4; i++)
            {
                target.rotation = Q(0,0,90*i+11);
                target.Ring(Vector3.zero,X*.914f,Y*.914f,.069f,Poppy,.16f,10,68);
                target.Box(Y*.888f,V(.091f,.396f,.078f),Flame,.032f,.13f);
            }
            world.sight = Store("ShotTarget.asset",target.Bake());
            var track = new Sculpt();
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI/3;
                var p = V(Mathf.Cos(a),Mathf.Sin(a),0)*.34f;
                track.Rod(p,p*1.52f+Z*(1.12f+.141f*i),.072f,i%2==0?Snow:0x8FDBFF,.1f,6,.006f);
            }
            world.wake = Store("SnowStreak.asset",track.Bake());

            var caution = new Sculpt();
            caution.Rod(-Y*.1f,Y*1.43f,.064f,Ink);
            caution.Box(Y*1.22f,V(.95f,.95f,.14f),Ink,.066f,0,Q(0,0,45));
            caution.Box(Y*1.22f-Z*.094f,V(.813f,.813f,.09f),Gold,.052f,.13f,Q(0,0,45));
            caution.Box(Y*1.328f-Z*.158f,V(.122f,.424f,.035f),Ink,.016f);
            caution.Ball(Y*1.026f-Z*.164f,V(.078f,.078f,.017f),Ink);
            world.caution = Store("CliffSign.asset",caution.Bake());

            var stars = new Sculpt();
            for (int i = 0; i < 5; i++)
            {
                float angle = 2*i*Mathf.PI/5;
                Vector3 p = V(Mathf.Sin(angle),.19f*Mathf.Cos(2*angle),Mathf.Cos(angle))*.92f;
                stars.Star(p,Y*.206f,X*.206f,i%2==0?Gold:Flame,.34f);
                stars.Star(p,Y*.206f,-X*.206f,i%2==0?Gold:Flame,.34f);
            }
            world.dizzy = Store("DizzyStars.asset",stars.Bake());

            var warning = new Sculpt();
            for (int i = -11; i <= 11; i++)
                warning.Box(V(.774f*i,.065f,0),V(.777f,.11f,.68f),i%2 == 0 ? Ink : Gold,.018f);
            for (int i = -1; i <= 1; i+=2)
            {
                warning.Rod(X*i*6.2f,V(i*6.2f,1.63f,0),.067f,Ink);
                warning.Box(V(i*6.2f,1.37f,0),V(1.021f,.569f,.11f),Poppy,.038f);
                warning.Box(V(i*6.2f,1.37f,-.076f),V(.715f,.117f,.023f),Snow);
            }
            world.rim = Store("CliffRim.asset",warning.Bake());

            var ropes = new Sculpt();
            foreach (float x in new[] {0, 4.65f})
                ropes.Box(V(x,0,.5f),V(.077f,.077f,1.002f),0x263650);
            world.ropes = Store("LiftCable.asset",ropes.Bake());
            var tower = new Sculpt();
            tower.Rod(V(-6.28f,-8.6f,0),V(-6.28f,.72f,0),.248f,0x354A67,0,10,.185f);
            tower.Rod(V(-6.28f,-2.31f,0),V(-2.01f,.43f,0),.154f,Ink);
            tower.Box(V(-.52f,.5f,0),V(12.1f,.32f,.45f),0x345079,.081f);
            tower.Box(V(-.52f,.731f,0),V(12.2f,.17f,.47f),Snow,.071f);
            for (int j = 0; j < 2; j++)
            {
                var p = V(j*4.65f,.253f,0);
                tower.Rod(p-X*.233f,p+X*.233f,.222f,Gold);
                tower.Box(p,V(.714f,.21f,.73f),Poppy,.087f);
            }
            world.tower = Store("LiftMast.asset",tower.Bake());
            var chair = new Sculpt();
            chair.Rod(Vector3.zero,-Y*1.36f,.063f,Ink);
            chair.Rod(-Y*1.36f-X*1.13f,-Y*1.36f+X*1.13f,.069f,Ink);
            for (int j = -1; j <= 1; j+=2)
            {
                chair.Rod(V(j*1.08f,-1.32f,0),V(j*1.08f,-2.9f,0),.061f,Ink);
                chair.Rod(V(j*1.08f,-2.5f,0),V(j*1.08f,-2.5f,-.69f),.053f,Ink);
            }
            chair.Box(V(0,-2.57f,.303f),V(2.17f,.94f,.204f),Poppy,.094f);
            chair.Box(V(0,-2.96f,-.13f),V(2.27f,.253f,.956f),Flame,.113f);
            chair.Box(V(0,-2.1f,.31f),V(2.19f,.142f,.249f),Snow,.062f);
            chair.Rod(V(-1.08f,-2.5f,-.69f),V(1.08f,-2.5f,-.69f),.048f,Ink);
            world.chair = Store("Chairlift.asset",chair.Bake());
            var sash = new Sculpt();
            sash.Box(Z*.5f,V(.223f,.078f,1),Gold,.033f,.13f);
            for (int j = -1; j <= 1; j+=2)
                sash.Box(V(j*.086f,-.038f,.5f),V(.031f,.036f,1),Flame,.014f);
            world.sash = Store("FlyingScarf.asset",sash.Bake());
            var clasp = new Sculpt();
            clasp.Ring(Vector3.zero,X*.154f,Y*.154f,.077f,Gold,.12f,15);
            clasp.Ball(-Y*.19f,V(.16f,.13f,.125f),Flame);
            world.clasp = Store("ScarfLoop.asset",clasp.Bake());
            foreach (bool fast in new[] {true,false})
            {
                var m = new Sculpt();
                m.Biscuit(fast ? 0x11DEDF : 0xAA50FF,fast ? 0x007994 : 0x53229C);
                m.Ring(Vector3.zero,X*.854f,Y*.59f,.033f,fast ? 0x00DFDC : 0xBE57FF,.28f);
                if (fast)
                {
                    for (int i = -1; i <= 1; i+=2)
                        m.Box(V(-.032f*i,.084f*i,-.168f),V(.118f,.269f,.028f),Snow,.01f,.36f,Q(0,0,-35));
                }
                else m.Letters("X2",-Z*.166f,.041f,Snow,.49f);
                if (fast) world.turbo = Store("TurboBone.asset",m.Bake());
                else world.twice = Store("DoubleBone.asset",m.Bake());
            }
        }
    }
}

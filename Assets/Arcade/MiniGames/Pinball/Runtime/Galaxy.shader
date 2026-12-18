Shader "Arcade/Galaxy"
{
    Properties
    {
        _Sky ("Deep sky", Color) = (.062,.046,.2,1)
        _Gas ("Nebula", Color) = (.32,.1,.61,1)
        _Planet ("Sunrise", Color) = (1,.26,.56,1)
        _Art ("Alternate artwork", 2D) = "black" {}
        _Mix ("Artwork weight", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Data { float4 clip:SV_POSITION; float2 p:TEXCOORD0; };
            TEXTURE2D(_Art); SAMPLER(sampler_Art);
            CBUFFER_START(UnityPerMaterial)
                half4 _Sky, _Gas, _Planet;
                float _Mix;
            CBUFFER_END
            Data Vert(float3 v:POSITION)
            {
                Data o;
                o.clip = TransformObjectToHClip(v);
                o.p = v.xz;
                return o;
            }
            float hash(float2 p)
            {
                float3 h = frac(float3(p.xyx) * float3(.1031,.103,.0973));
                h += dot(h,h.yzx + 33.33);
                return frac((h.x + h.y)*h.z);
            }
            float edge(float x, float r, float w) { return 1 - smoothstep(w,w+.013,abs(x-r)); }
            half4 Frag(Data i):SV_Target
            {
                float2 p=i.p;
                float nebula = saturate(1 - abs(.49*p.x - .63*sin(p.y*.93)+.16*sin(p.x*3+p.y))*.85);
                half3 col = _Sky.rgb + _Gas.rgb * (.23 + .66*nebula*nebula);
                col += half3(.01,.058,.19) * saturate(1-abs(p.x+1.9+.68*sin(p.y))*.85);
                float2 cell = p*5.7;
                float seed = hash(floor(cell));
                float2 q = abs(frac(cell) - .17 - .66*float2(seed,frac(seed*43)));
                float star = seed>.93 ? saturate(1 - min(q.x,q.y)*21-max(q.x,q.y)*2.9) : saturate(1-length(q)*13)*.38;
                col += star*(.48+.38*sin(seed*200+_Time.y*1.6))*half3(.72,.79,1);
                float2 a=p-float2(0,5.32);
                float d=length(a);
                float2 orbit = float2(.953*a.x+.303*a.y, -.303*a.x+.953*a.y);
                float r=length(orbit*float2(.73,3.8));
                col += half3(.061,.053,.18)*(edge(d,1.52,.005)+edge(d,1.66,.005));
                col += half3(.47,.055,.22)*saturate(1.54-d);
                float bands=cos((a.y+.19*a.x+.11*a.x*a.x)*31);
                half3 sun=lerp(_Planet.rgb*.59,half3(1,.58,.095),saturate(.51+a.y*.74));
                sun*= .77 + .12*bands + .11*step(.23,bands) + .21*a.y - .15*a.x;
                sun=lerp(half3(.33,.045,.53),sun,smoothstep(-.74,-.32,a.y));
                col=lerp(col,sun,1-smoothstep(.787,.803,d));
                col+=half3(.9,.41,.42)*edge(d,.8,.012);
                float visible=step(.803,d)+step(d,.803)*step(orbit.y,0);
                col=lerp(col,half3(.095,.05,.29),visible*edge(r,1,.194));
                col+=visible*(edge(r,.96,.084)*half3(.29,1,1.6)+edge(r,1.19,.022)*half3(.81,.52,1.5));
                col+=half3(.08,.27,.39)*saturate(1-abs(abs(p.x)-2.69)*4);
                col=lerp(col,SAMPLE_TEXTURE2D(_Art,sampler_Art,(p+float2(3.2,0))/float2(7.16,12)).rgb,_Mix);
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}

Shader "Arcade/Rink"
{
    Properties { _Size ("Half width, length, mouth", Vector)=(3,5,1.3,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Size;
            CBUFFER_END
            struct Varyings { float4 clip:SV_POSITION; float2 p:TEXCOORD0; };
            Varyings Vert(float3 v:POSITION)
            {
                Varyings o;
                o.clip=TransformObjectToHClip(v);
                o.p=v.xz;
                return o;
            }
            float stripe(float d,float r,float aa) { return 1-smoothstep(r-aa,r+aa,abs(d)); }
            half4 Frag(Varyings i):SV_Target
            {
                float2 p=i.p;
                float2 q=abs(p);
                float2 edge=_Size.xy-q;
                float aa=max(fwidth(p.x),fwidth(p.y))*.68;
                half3 team=p.y>0 ? half3(1,.052,.30) : half3(.012,.62,1);
                half3 paint=p.y>0 ? half3(.64,.015,.22) : half3(.014,.19,.68);
                half3 ice=lerp(half3(.16,.71,.99),half3(.98,.34,.64),smoothstep(-5.0,7.0,p.y));
                ice=lerp(ice,half3(.61,.86,1),.49);
                ice*=.99+.019*cos((p.x+p.y)*7.5);
                float a=length(float2(q.x,edge.y));
                ice=lerp(ice,team,.29*(1-smoothstep(_Size.z+.1,_Size.z+.14,a)));
                float pores=length(frac(p*8+.5)-.5);
                ice*=1-.15*stripe(pores,.10,aa*5);
                float r=length(p);
                float face=length(float2(q.x-_Size.x*.63,q.y-_Size.y*.53));
                float paintMask=max(stripe(a-_Size.z-.12,.032,aa),stripe(face-.37,.022,aa));
                paintMask=max(paintMask, stripe(face,.074,aa));
                paintMask=max(paintMask,stripe(edge.y-1.92,.025,aa)*.73);
                paintMask=max(paintMask,stripe(min(edge.x,edge.y)-.12,.018,aa)*.5);
                ice=lerp(ice,paint,paintMask*.86);
                ice=lerp(ice,half3(.34,.08,.66),stripe(r-1.04,.04,aa));
                ice=lerp(ice,half3(.48,.04,.42),stripe(q.y,.04,aa)*step(1.05,r));
                ice=lerp(ice,half3(.22,.15,.58),.75*stripe(r-.81,.018,aa));
                float d=min(edge.x,edge.y);
                ice*=1-.52*exp(-max(0,d)*6.8);
                ice+=team*.29*exp(-max(0,d)*7);
                return half4(ice,1);
            }
            ENDHLSL
        }
    }
}

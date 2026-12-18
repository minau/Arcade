Shader "Arcade/Chrome"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Data { float4 clip:SV_POSITION; half3 n:TEXCOORD0; float3 world:TEXCOORD1; };
            Data Vert(float3 v:POSITION,float3 n:NORMAL)
            {
                Data o;
                o.clip=TransformObjectToHClip(v);
                o.n=TransformObjectToWorldNormal(n);
                o.world=TransformObjectToWorld(v);
                return o;
            }
            half4 Frag(Data i):SV_Target
            {
                half3 n=normalize(i.n);
                half3 eye=GetWorldSpaceNormalizeViewDir(i.world);
                half3 r=reflect(-eye,n);
                half3 metal=lerp(half3(.04,.04,.16),half3(.84,.9,1),smoothstep(-.18,.27,r.z));
                metal+=half3(.23,.3,.49)*smoothstep(.15,.87,-r.z);
                metal+=half3(.13,.74,1)*pow(saturate(-r.x),4);
                metal+=half3(1,.11,.44)*pow(saturate(r.x),4);
                metal+=half3(.88,.9,1)*pow(1-saturate(dot(n,eye)),2);
                metal+=2.2*pow(saturate(dot(r,normalize(half3(-.6,.4,.51)))),22);
                metal+=.78*pow(saturate(cos(r.z*4.3+r.x*.57+.12*i.world.z)),46);
                return half4(metal,1);
            }
            ENDHLSL
        }
    }
}

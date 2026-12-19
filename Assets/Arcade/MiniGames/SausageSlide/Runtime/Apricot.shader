Shader "Arcade/Apricot"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" }
        Pass
        {
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V { float4 clip : SV_POSITION; float2 p : TEXCOORD0; };
            V Vert(float3 vertex : POSITION)
            {
                V o;
                o.clip = float4(vertex.xy,.5,1);
                o.clip.y *= _ProjectionParams.x;
                o.p = vertex.xy;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float2 p = i.p * float2(_ScreenParams.x/_ScreenParams.y,1);
                float y = saturate((p.y+.06)*.9);
                half3 sky = lerp(half3(1,.72,.54), half3(.28,.70,.97), smoothstep(.1,.74,y));
                sky = lerp(sky,half3(.095,.45,.91),smoothstep(.59,1,y));
                float glow = length(p - float2(.189,.523));
                sky += half3(.37,.26,.061)*exp(-glow*6);
                sky = lerp(half3(1.38,1.22,.81),sky,smoothstep(.096,.10,glow));
                float x = p.x + _Time.y*.002;
                float2 w = float2(frac(x * 1.78 + .91) - .5,p.y-.65);
                float cloud = max(saturate(1-length(w*float2(2.5,26))),saturate(1-length((w+float2(.048,-.025))*float2(7,16))));
                sky += half3(.39,.21,.08)*smoothstep(.07,.18,cloud);
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
}

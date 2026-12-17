Shader "Arcade/Night"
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
            struct Varyings { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(float3 pos : POSITION)
            {
                Varyings o;
                o.clip = float4(pos.xy, .5, 1);
                o.clip.y *= _ProjectionParams.x;
                o.uv = pos.xy * .5;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.uv * float2(_ScreenParams.x / _ScreenParams.y, 1);
                float r = dot(p,p);
                half3 c = half3(.004,.006,.02) + half3(.024,.012,.102)*exp(-r*13);
                c += half3(.096,.003,.085)*exp(-55*dot(p+float2(.18,-.07),p+float2(.18,-.07)));
                c += half3(.004,.064,.13)*exp(-65*dot(p-float2(.20,.04),p-float2(.20,.04)));
                float2 cell = p * 19;
                float2 id = floor(cell);
                float seed = frac(sin(dot(id,float2(41.3,25.9)))*473.11);
                float2 q = abs(frac(cell) - .2 - .6*float2(seed,frac(seed*74.1)));
                float sparkle = saturate(1 - min(q.x,q.y)*56 - max(q.x,q.y)*9);
                c += (seed > .76 ? sparkle : saturate(1-length(q)*42)*.26)
                    * (.6+.3*sin(_Time.y*1.6+seed*31)) * lerp(half3(.28,.62,1),half3(.94,.38,.84),frac(seed*23));
                float2 grid = abs(frac(float2(p.x+p.y*1.4,p.x-p.y*1.4)*12)-.5);
                c += half3(.034,.024,.094) * saturate(1-min(grid.x,grid.y)*60) * smoothstep(.08,.38,-p.y);
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}

Shader "Arcade/Powder"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            struct V { float4 clip : SV_POSITION; half3 color : COLOR; float3 w : TEXCOORD0; half3 n : TEXCOORD1; };
            V Vert(float3 vertex : POSITION, float3 n : NORMAL, half4 color : COLOR)
            {
                V o;
                o.w = TransformObjectToWorld(vertex);
                o.clip = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(n);
                o.color = SRGBToLinear(color.rgb);
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float2 p = i.w.xz;
                half ice = saturate((.27-i.color.r)*4.7) * smoothstep(.44,.8,i.color.g);
                half3 tint = i.color;
                half distance = length(i.w-GetCameraPositionWS());
                half light = saturate(dot(normalize(i.n),half3(-.72,.69,-.19)));
                half shine = smoothstep(.78,.93,sin(p.x*3.9+p.y*1.669)*.66+.34*sin(p.y*4.53));
                half field = sin(p.x*1.27+p.y*.2945243) + .55*sin(p.x*1.79-p.y*.638136);
                half shadow = smoothstep(.78,1.06,field);
                tint = tint * lerp(half3(.81,.87,1),half3(1.22,1.14,1.06),light);
                tint = lerp(tint,half3(.48,.69,.97),shadow*.24);
                tint = lerp(tint,half3(.12,.70,.97)+shine*half3(.64,.19,0),ice);
                float2 q = p*float2(2,1.75);
                float2 id = floor(q);
                float rnd = frac(52.982*frac(dot(id,float2(.06711056,.00583715))));
                half2 uv = abs(frac(q)-.5);
                half glint = saturate(1-min(uv.x,uv.y)*21-max(uv.x,uv.y)*3.9);
                tint += step(.83,rnd)*glint*.51*saturate(1-distance*.045);
                return half4(lerp(tint,half3(.69,.8,1),smoothstep(27,139,distance)),1);
            }
            ENDHLSL
        }
    }
}

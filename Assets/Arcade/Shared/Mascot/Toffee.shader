Shader "Arcade/Toffee"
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
            struct Varyings
            {
                float4 clip : SV_POSITION;
                half3 normal : TEXCOORD0;
                half3 color : COLOR;
                half3 view : TEXCOORD1;
                half glow : TEXCOORD2;
            };
            Varyings Vert(float3 vertex : POSITION, float3 normal : NORMAL, half4 color : COLOR, float2 light : TEXCOORD0)
            {
                Varyings o;
                float3 w = TransformObjectToWorld(vertex);
                o.clip = TransformWorldToHClip(w);
                o.normal = TransformObjectToWorldNormal(normal);
                o.view = GetCameraPositionWS() - w;
                o.color = SRGBToLinear(color.rgb);
                o.glow = light.x;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normal);
                half3 v = normalize(i.view);
                half3 sun = half3(-.54,.79,-.29);
                half lit = smoothstep(-.44, .68, dot(n,sun));
                half3 shade = lerp(half3(.54,.55,.80), half3(1.16,1.04,.91), lit);
                half edge = saturate(1 - dot(n,v));
                half3 c = i.color * (shade + i.glow);
                c += half3(.28,.155,.07)*edge*edge*edge*saturate(n.y+.35);
                c += half3(.16,.095,.05)*pow(saturate(dot(n,normalize(sun+v))),25);
                c = lerp(c,half3(.71,.81,1),smoothstep(27,139,length(i.view)));
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}

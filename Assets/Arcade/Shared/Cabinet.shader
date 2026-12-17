Shader "Arcade/Enamel"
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half3 color : COLOR;
                half2 light : TEXCOORD2;
            };
            Varyings Vert(float3 vertex : POSITION, float3 normal : NORMAL, half4 color : COLOR, float2 light : TEXCOORD0)
            {
                Varyings o;
                o.world = TransformObjectToWorld(vertex);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(normal);
                o.color = SRGBToLinear(color.rgb);
                o.light = light;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normal);
                half3 v = GetWorldSpaceNormalizeViewDir(i.world);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world), true, false);
                half3 key = sun.color * saturate(dot(n, sun.direction)) * sun.shadowAttenuation;
                half3 sky = half3(.26,.26,.49) + .14 * n.y;
                half3 rim = half3(.13,.25,.58)*saturate(-n.x) + half3(.57,.08,.28)*saturate(n.z);
                half edge = 1 - saturate(dot(n,v));
                half gloss = pow(saturate(dot(n, normalize(v + sun.direction))), 42);
                half3 finish = i.color * (sky + key + rim) + .34 * gloss * sun.shadowAttenuation
                    + (rim + half3(.12,.12,.22)) * edge*edge*edge * .41;
                half wave = sin(2.6 * _Time.y + i.light.y);
                half glow = i.light.x * (1 + .68 * i.light.x) * (1 + (i.light.y > 0 ? .25 : .055) * wave);
                half3 wallLight = half3(.00,.32,.50) * saturate(1 - abs(i.world.x+4.1)*.52)
                                + half3(.55,.015,.14) * saturate(1 - abs(i.world.z-5.3)*.51);
                finish += wallLight * (.13 + i.color) * (.55 + .45*n.y);
                return half4(finish + glow * i.color, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Shadow
            #pragma fragment Depth
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 Shadow(float3 vertex : POSITION, float3 normal : NORMAL) : SV_POSITION
            {
                return TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(vertex),
                    TransformObjectToWorldNormal(normal), _LightDirection));
            }
            half4 Depth() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}

Shader "Arcade/Veil"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            struct Varyings { float4 clip : SV_POSITION; half4 color : COLOR; };
            Varyings Vert(float3 pos : POSITION, half4 color : COLOR, float2 light : TEXCOORD0)
            {
                Varyings o;
                o.clip = TransformObjectToHClip(pos);
                o.color = half4(SRGBToLinear(color.rgb) * (1 + light.x), color.a);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target { return i.color; }
            ENDHLSL
        }
    }
}

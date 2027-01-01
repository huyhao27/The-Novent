// The glass of a helmet, as in the web build: clear in the middle, denser to the rim, one curved streak that
// stays put on screen.
Shader "Novent/Character Glass"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            float _Choke; // out of Oxy, as Novent/Character Toon

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalVS : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.normalVS = mul((float3x3)UNITY_MATRIX_V, TransformObjectToWorldNormal(normalOS));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalVS);
                clip(normal.z);
                float r = length(normal.xy);
                float angle = atan2(normal.y, normal.x);
                float streak = 1.0 - smoothstep(0.85, 1.0, length(float2((r - 0.8) / 0.05, (angle - 0.78) / 0.3)));
                half4 color = lerp(half4(0.71, 0.8, 0.93, 0.05 + 0.3 * r * r * r * r), half4(1, 1, 1, 0.9), streak);
                return half4(SRGBToLinear(lerp(color.rgb, half3(1.0, 0.69, 0.69), _Choke)), color.a);
            }
            ENDHLSL
        }
    }
}

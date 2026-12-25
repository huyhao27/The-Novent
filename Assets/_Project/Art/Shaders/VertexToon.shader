// Two flat tones from a fixed light (upper left, like the painted art), independent of scene lights.
Shader "Novent/Vertex Toon"
{
    Properties
    {
        _ShadowTone ("Shadow tone", Range(0, 1)) = 0.72
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _ShadowTone;
        CBUFFER_END

        // Set by RimLight: the lamp the character stands by. Black = none.
        float4 _NoventRimColor;
        float4 _NoventRimDirection;

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float4 color : COLOR;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 normalWS : TEXCOORD0;
            float4 color : COLOR;
        };

        Varyings Vert(Attributes input)
        {
            Varyings output;
            output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            output.color = input.color;
            return output;
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings input) : SV_Target
            {
                const float3 light = normalize(float3(-0.6, 0.75, -0.25));
                float lit = smoothstep(-0.05, 0.15, dot(normalize(input.normalWS), light));
                float3 tone = input.color.rgb * lerp(_ShadowTone, 1.0, lit);
                float3 normal = normalize(input.normalWS);
                float3 toCamera = normalize(UNITY_MATRIX_V[2].xyz);
                float edge = smoothstep(0.45, 0.75, 1.0 - abs(dot(normal, toCamera)));
                float side = smoothstep(0.1, 0.4, dot(normal, _NoventRimDirection.xyz));
                tone = 1.0 - (1.0 - tone) * (1.0 - saturate(_NoventRimColor.rgb) * edge * side);
                // Vertex colours are authored in sRGB and Unity passes them through unconverted.
                #ifndef UNITY_COLORSPACE_GAMMA
                tone = SRGBToLinear(tone);
#endif
                return half4(tone, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}

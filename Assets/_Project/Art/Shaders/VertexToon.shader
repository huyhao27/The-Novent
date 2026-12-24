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

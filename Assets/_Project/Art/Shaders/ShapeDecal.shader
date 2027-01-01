// Translucent ground shape: tested against depth but not writing it, so things standing on it cover it.
Shader "Novent/Shape Decal"
{
    Properties
    {
        [MainColor] _Color ("Tint", Color) = (1, 1, 1, 1)
        [Enum(UnityEngine.Rendering.BlendMode)] _SourceBlend ("Source Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _TargetBlend ("Target Blend", Float) = 10
        // Not Equal leaves out what marked stencil bit 8: a picture that keeps its own colour under the light sheet.
        [Enum(UnityEngine.Rendering.CompareFunction)] _StencilComp ("Stencil Comp", Float) = 8
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SourceBlend] [_TargetBlend]
            ZWrite Off
            Cull Off
            Offset -1, -1
            Stencil
            {
                Ref 8
                ReadMask 8
                Comp [_StencilComp]
            }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _SourceBlend;
                float _TargetBlend;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float4 color = input.color;
                // Vertex colours are authored in sRGB and Unity passes them through unconverted.
                #ifndef UNITY_COLORSPACE_GAMMA
                color.rgb = SRGBToLinear(color.rgb);
#endif
                return color * _Color;
            }
            ENDHLSL
        }
    }
}

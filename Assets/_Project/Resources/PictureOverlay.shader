// A picture laid over the scene: capture rings, mining cracks and floor marks. The crack is cut to the
// outline of its rock by a second picture.
Shader "Novent/Picture Overlay"
{
    Properties
    {
        [MainTexture] _MainTex ("Art", 2D) = "white" {}
        [MainColor] _Color ("Tint", Color) = (1, 1, 1, 1)
        _MaskTex ("Shown only where this is", 2D) = "white" {}
        _MaskRect ("Part of the mask picture, xMin yMin xMax yMax", Vector) = (0, 0, 1, 1)
        [Enum(UnityEngine.Rendering.BlendMode)] _SourceBlend ("Source Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _TargetBlend ("Target Blend", Float) = 10
        [Enum(UnityEngine.Rendering.CompareFunction)] _DepthTest ("Depth Test", Float) = 4
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Cull Off

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SourceBlend] [_TargetBlend]
            ZWrite Off
            ZTest [_DepthTest]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_MaskTex);
            SAMPLER(sampler_MaskTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _MaskRect;
                float _SourceBlend;
                float _TargetBlend;
                float _DepthTest;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float2 mask : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 mask : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.mask = input.mask;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * _Color;
                float2 inside = step(_MaskRect.xy, input.mask) * step(input.mask, _MaskRect.zw);
                color.a *= inside.x * inside.y * SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, input.mask).a;
                return color;
            }
            ENDHLSL
        }
    }
}

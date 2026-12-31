// A faint body. Seen-through: ZTest Greater and Comp NotEqual, so it draws only where the body is hidden,
// once per pixel. After-image of a dash: ZTest LessEqual and Comp Always.
Shader "Novent/Character Faint"
{
    Properties
    {
        [MainTexture] _MainTex ("Art", 2D) = "white" {}
        [MainColor] _Color ("Tint and alpha", Color) = (1, 1, 1, 0.45)
        [Enum(UnityEngine.Rendering.CompareFunction)] _DepthTest ("Depth test", Float) = 5
        [Enum(UnityEngine.Rendering.CompareFunction)] _StencilTest ("Stencil test", Float) = 6
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest [_DepthTest]
            Stencil
            {
                Ref 64
                ReadMask 64
                WriteMask 64
                Comp [_StencilTest]
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Color;
                float _DepthTest;
                float _StencilTest;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.uv = uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * _Color;
            }
            ENDHLSL
        }
    }
}

Shader "Novent/Actor Shadow"
{
    Properties
    {
        _MaskTex ("Silhouette", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }
        Cull Off
        ZWrite Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        TEXTURE2D(_MaskTex);
        SAMPLER(sampler_MaskTex);

        float4x4 _MaskProjection;
        float4 _Wave;
        float4 _ShadowRight;
        float4 _ShadowUp;
        float4 _ShadowBox;
        float4 _ShadowParameters;

        struct Attributes
        {
            float3 positionOS : POSITION;
            float2 uv : TEXCOORD0;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
            float height : TEXCOORD1;
        };
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "ActorShadowMask" }
            ZTest Always
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex CaptureVertex
            #pragma fragment CaptureFragment

            Varyings CaptureVertex(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.positionOS);
                output.positionCS = mul(_MaskProjection, float4(world, 1));
                output.positionCS.z = 0.5;
                output.height = dot(world, float3(0.5, 0.70710678, 0.5));
                output.uv = input.uv;
                return output;
            }

            half4 CaptureFragment(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float stepHeight = ddy(input.height);
                float2 stepUv = ddy(uv);
                if (_Wave.x != 0 && abs(stepHeight) > 1e-6)
                {
                    uv += stepUv / stepHeight * _Wave.x * sin(_Wave.y + uv.x * _Wave.z);
                }
                half a = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, uv).a;
                return a.xxxx;
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment

            Varyings ShadowVertex(Attributes input)
            {
                Varyings output;
                float2 offset = _ShadowBox.xy + input.uv * _ShadowBox.zw;
                float3 world = TransformObjectToWorld(float3(0, 0, 0));
                world += _ShadowRight.xyz * offset.x + _ShadowUp.xyz * offset.y;
                output.positionCS = TransformWorldToHClip(world);
                output.uv = input.uv;
                output.height = 0;
                return output;
            }

            half4 ShadowFragment(Varyings input) : SV_Target
            {
                half alpha = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, input.uv).a * 0.4;
                [unroll]
                for (int i = 0; i < 6; i++)
                {
                    float angle = i * 1.04719755;
                    float2 offset = float2(cos(angle), sin(angle)) * _ShadowParameters.yz;
                    alpha += SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, input.uv + offset).a * 0.1;
                }

                half3 ink = half3(8, 8, 30) / 255.0;
                #ifndef UNITY_COLORSPACE_GAMMA
                    ink = SRGBToLinear(ink);
                #endif
                return half4(ink, alpha * _ShadowParameters.x);
            }
            ENDHLSL
        }
    }
}

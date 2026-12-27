// Pieces of a painted place. They blend at their soft edges; the second pass then writes depth, so that
// things drawn later are hidden behind walls and furniture.
Shader "Novent/Painting"
{
    Properties
    {
        [MainTexture] _MainTex ("Art", 2D) = "white" {}
        [MainColor] _Color ("Tint", Color) = (1, 1, 1, 1)
        [Enum(UnityEngine.Rendering.BlendMode)] _SourceBlend ("Source Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _TargetBlend ("Target Blend", Float) = 10
        [Toggle] _IsGlow ("Glow", Float) = 0
        [Toggle] _IsFlat ("Only the outline of the art, filled with the tint", Float) = 0
        _FadeCircle ("Fades out from a world place to a radius, u; 0 = nowhere", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "AlphaTest" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float4 _Color;
            float _SourceBlend;
            float _TargetBlend;
            float _IsGlow;
            float _IsFlat;
            float4 _FadeCircle;
        CBUFFER_END

        // The see-through hole round a hidden player, set by the trip; all zero = no hole.
        float4 _NoventHoleCenter; // world place, w = share taken out of the middle
        float4 _NoventHoleShape;  // half width, half height and soft edge, u on screen

        // A lamp that takes the colour out of what is painted around it, set by PlaceLighting.
        float4 _NoventGreyPool; // x and z on the plane, radius, share

        struct Attributes
        {
            float4 positionOS : POSITION;
            float2 uv : TEXCOORD0;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
            float3 positionWS : TEXCOORD1;
        };

        Varyings Vert(Attributes input)
        {
            Varyings output;
            output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
            output.positionCS = TransformWorldToHClip(output.positionWS);
            output.uv = input.uv;
            return output;
        }

        // Axes of the fixed view, as in IsoView.
        static const float3 ViewRight = float3(0.70710678, 0, -0.70710678);
        static const float3 ViewUp = float3(0.5, 0.70710678, 0.5);

        // Share of the picture that is missing here; the same as in Novent/Solid Block.
        float Gap(float3 positionWS)
        {
            const float floorHeight = 0.05;
            float3 offset = positionWS - _NoventHoleCenter.xyz;
            bool isInFront = offset.x + offset.z < 0 && positionWS.y > floorHeight;
            float2 shape = max(_NoventHoleShape.xy, 0.001);
            float2 onScreen = float2(dot(offset, ViewRight), dot(offset, ViewUp));
            float depth = (1 - length(onScreen / shape)) * shape.y;
            return isInFront ? saturate(depth / max(_NoventHoleShape.z, 0.001)) * _NoventHoleCenter.w : 0;
        }

        half4 Shade(Varyings input)
        {
            half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * _Color;
            color.rgb = _IsFlat > 0.5 ? _Color.rgb : color.rgb;
            if (_FadeCircle.w > 0)
            {
                float3 away = input.positionWS - _FadeCircle.xyz;
                color.a *= saturate(1 - length(float2(dot(away, ViewRight), dot(away, ViewUp))) / _FadeCircle.w);
            }

            // The leaf of a sliding door reaches past its picture.
            float2 inside = step(0, input.uv) * step(input.uv, 1);
            color.a *= inside.x * inside.y * (1 - Gap(input.positionWS));
            return color;
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SourceBlend] [_TargetBlend]
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings input) : SV_Target
            {
                half4 color = Shade(input);
                if (_IsGlow > 0.5)
                {
                    // Glows were painted to be added to screen colours. Adding light instead comes out right for
                    // one brightness below; a dim room is where they matter.
                    const half3 Below = 0.25;
                    half3 added = LinearToSRGB(color.rgb) * color.a;
                    return half4(SRGBToLinear(saturate(Below + added)) - SRGBToLinear(Below), 0);
                }

                float pool = saturate(1 - length(input.positionWS.xz - _NoventGreyPool.xy) / max(_NoventGreyPool.z, 0.001));
                color.rgb = lerp(color.rgb, Luminance(color.rgb).xxx, pool * _NoventGreyPool.w);
                return color;
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ColorMask 0
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings input) : SV_Target
            {
                clip(Shade(input).a - 0.5);
                return 0;
            }
            ENDHLSL
        }
    }
}

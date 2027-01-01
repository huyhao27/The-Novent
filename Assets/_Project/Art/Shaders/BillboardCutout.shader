// Unlit art with a hard alpha edge: it writes depth, so the z-buffer orders billboards without
// sorting, which blended transparency could not. AlphaToMask softens the edge when MSAA is on.
Shader "Novent/Billboard Cutout"
{
    Properties
    {
        [MainTexture] _MainTex ("Art", 2D) = "white" {}
        [MainColor] _Color ("Tint", Color) = (1, 1, 1, 1)
        _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
        // Set per renderer.
        _Wave ("Wave: height in u, phase, radians over the width", Vector) = (0, 0, 0, 0)
        _Flash ("White over the picture, rim", Vector) = (0, 0, 0, 0)
        _HasHole ("Opens round a hidden player", Float) = 0
        _Jointed ("Premultiplied Driftlife composite", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float4 _Color;
            float _Cutoff;
            float4 _Wave;
            float4 _Flash;
            float _HasHole;
            float _Jointed;
        CBUFFER_END

        // The see-through hole round a hidden player, as in Solid Block.
        float4 _NoventHoleCenter;
        float4 _NoventHoleShape;

        // Of a picture 1080 pixels high.
        #define RIM_PIXELS 4.0

        struct Attributes
        {
            float4 positionOS : POSITION;
            float2 uv : TEXCOORD0;
            float4 color : COLOR;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
            float4 color : COLOR;
            float3 positionWS : TEXCOORD1;
        };

        Varyings Vert(Attributes input)
        {
            Varyings output;
            output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
            output.positionCS = TransformWorldToHClip(output.positionWS);
            output.uv = input.uv;
            output.color = input.color;
            return output;
        }

        // Nothing lies outside of the picture, whatever the texture repeats there.
        half4 Art(float2 uv, float2 stepX, float2 stepY)
        {
            half4 art = SAMPLE_TEXTURE2D_GRAD(_MainTex, sampler_MainTex, uv, stepX, stepY);
            bool isInside = all(uv >= 0) && all(uv <= 1);
            return isInside ? art : half4(art.rgb, 0);
        }

        // How far the picture reaches, looked for all round this spot.
        half Rim(float2 uv, float2 stepX, float2 stepY, float pixels)
        {
            float width = pixels * _ScreenParams.y / 1080.0;
            half most = 0;
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 0.78539816;
                most = max(most, Art(uv + (stepX * cos(angle) + stepY * sin(angle)) * width, stepX, stepY).a);
            }

            return most;
        }

        float Hole(float3 positionWS)
        {
            const float3 right = float3(0.70710678, 0, -0.70710678);
            const float3 up = float3(0.5, 0.70710678, 0.5);
            float3 offset = positionWS - _NoventHoleCenter.xyz;
            float2 shape = max(_NoventHoleShape.xy, 0.001);
            float depth = (1 - length(float2(dot(offset, right), dot(offset, up)) / shape)) * shape.y;
            float hole = saturate(depth / max(_NoventHoleShape.z, 0.001)) * _NoventHoleCenter.w;
            return offset.x + offset.z < 0 ? hole : 0;
        }

        float Pattern(float2 pixel)
        {
            static const float pattern[16] =
            {
                0.5, 8.5, 2.5, 10.5, 12.5, 4.5, 14.5, 6.5, 3.5, 11.5, 1.5, 9.5, 15.5, 7.5, 13.5, 5.5
            };
            uint2 cell = uint2(pixel) % 4;
            return pattern[cell.y * 4 + cell.x] / 16;
        }

        half4 Shade(Varyings input)
        {
            // Derivatives must be taken outside of any branch.
            float2 stepX = ddx(input.uv);
            float2 stepY = ddy(input.uv);
            float height = dot(input.positionWS, float3(0.5, 0.70710678, 0.5));
            float heightStep = ddy(height);
            float pattern = Pattern(input.positionCS.xy);
            clip(pattern - _HasHole * Hole(input.positionWS));

            float2 uv = input.uv;
            if (_Wave.x != 0)
            {
                float2 perUnit = abs(heightStep) > 1e-6 ? stepY / heightStep : 0;
                uv += perUnit * _Wave.x * sin(_Wave.y + uv.x * _Wave.z);
            }

            half4 color = Art(uv, stepX, stepY) * input.color * _Color;
            if (color.a < _Cutoff)
            {
                if (_Flash.y > pattern && Rim(uv, stepX, stepY, RIM_PIXELS) >= _Cutoff)
                    return 1;
                if (_Jointed > 0)
                {
                    // Match dan.mjs: ink follows the finished silhouette, including the curved strips.
                    clip(Rim(uv, stepX, stepY, 2.0) - _Cutoff);
                    const half3 ink = half3(24, 24, 28) / 255.0;
                    #if defined(UNITY_COLORSPACE_GAMMA)
                        return half4(ink, 1);
                    #else
                        return half4(SRGBToLinear(ink), 1);
                    #endif
                }
                clip(-1);
            }
            if (_Jointed > 0)
                color.rgb /= max(color.a, 0.001);
            color.rgb = lerp(color.rgb, 1, _Flash.x);
            return color;
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            AlphaToMask On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings input) : SV_Target
            {
                return Shade(input);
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
                Shade(input);
                return 0;
            }
            ENDHLSL
        }
    }
}

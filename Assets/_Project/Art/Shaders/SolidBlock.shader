// Unlit tiled texture times vertex colour; the side darkening is baked into the vertices.
Shader "Novent/Solid Block"
{
    Properties
    {
        [MainTexture] _MainTex ("Texture", 2D) = "white" {}
        // 0 = solid, 1 = gone; set per renderer for a roof that opens.
        _Fade ("Fade", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float _Fade;
        CBUFFER_END

        // The see-through hole round a hidden player, set by the trip; all zero = no hole.
        float4 _NoventHoleCenter; // world place, w = share taken out of the middle
        float4 _NoventHoleShape;  // half width, half height and soft edge, u on screen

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

        // Share of the surface that is missing here.
        float Gap(float3 positionWS)
        {
            // Axes of the fixed view, as in IsoView.
            const float3 right = float3(0.70710678, 0, -0.70710678);
            const float3 up = float3(0.5, 0.70710678, 0.5);
            const float floorHeight = 0.05;
            float3 offset = positionWS - _NoventHoleCenter.xyz;
            // Only what stands nearer to the camera, and never a floor.
            bool isInFront = offset.x + offset.z < 0 && positionWS.y > floorHeight;
            float2 shape = max(_NoventHoleShape.xy, 0.001);
            float2 onScreen = float2(dot(offset, right), dot(offset, up));
            float depth = (1 - length(onScreen / shape)) * shape.y;
            float hole = saturate(depth / max(_NoventHoleShape.z, 0.001)) * _NoventHoleCenter.w;
            return max(_Fade, isInFront ? hole : 0);
        }

        // Drops pixels in a 4 x 4 pattern: the block stays opaque, so it still sorts by depth.
        void ClipGap(Varyings input)
        {
            static const float pattern[16] =
            {
                0.5, 8.5, 2.5, 10.5, 12.5, 4.5, 14.5, 6.5, 3.5, 11.5, 1.5, 9.5, 15.5, 7.5, 13.5, 5.5
            };
            uint2 cell = uint2(input.positionCS.xy) % 4;
            clip(pattern[cell.y * 4 + cell.x] / 16 - Gap(input.positionWS));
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
                ClipGap(input);
                float3 tint = input.color.rgb;
                // Vertex colours are authored in sRGB and Unity passes them through unconverted.
                #ifndef UNITY_COLORSPACE_GAMMA
                tint = SRGBToLinear(tint);
#endif
                return half4(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).rgb * tint, 1);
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
                ClipGap(input);
                return 0;
            }
            ENDHLSL
        }
    }
}

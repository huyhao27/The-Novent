// A 3D player body: two tones under a lamp that stands still on screen, and an ink line round it. Opaque,
// so the depth written by painted walls hides it. Marks its pixels in the stencil for Novent/Character Faint.
Shader "Novent/Character Toon"
{
    Properties
    {
        [MainTexture] _MainTex ("Art", 2D) = "white" {}
        [MainColor] _Color ("Tint", Color) = (1, 1, 1, 1)
        _Shade ("Shade, screen colour", Vector) = (0.74, 0.71, 0.84, 1)
        _LineColor ("Line", Color) = (0.1216, 0.1333, 0.2196, 1)
        _LineWidth ("Line width, px at 1080", Float) = 2.2
        _Alpha ("Alpha, dithered", Range(0, 1)) = 1
        _Choke ("Out of Oxy, pale red", Range(0, 1)) = 0
        _ChokeLine ("Out of Oxy, warning outline", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "AlphaTest+20" }

        Stencil
        {
            Ref 64
            WriteMask 64
            Comp Always
            Pass Replace
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float4 _Color;
            float4 _Shade;
            float4 _LineColor;
            float _LineWidth;
            float _Alpha;
            float _Choke;
            float _ChokeLine;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
            float3 normalWS : TEXCOORD1;
        };

        void Dither(float4 positionCS)
        {
            clip(_Alpha - frac(52.9829189 * frac(dot(positionCS.xy, float2(0.06711056, 0.00583715)))) - 0.001);
        }

        // The web build's colour for a body out of Oxy.
        static const float3 ChokeColor = float3(1.0, 0.69, 0.69);
        // ColorRole.Danger of the UI theme.
        static const float3 DangerColor = float3(1.0, 0.42, 0.42);

        // The main lamp of the place, set by RimLight for every character.
        float4 _NoventRimColor;
        float4 _NoventRimDirection;
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                Dither(input.positionCS);
                half3 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).rgb * _Color.rgb;
                float3 normalWS = normalize(input.normalWS);
                // View space: x right, y up, z towards the camera.
                float3 normal = normalize(mul((float3x3)UNITY_MATRIX_V, normalWS));
                float lit = smoothstep(-0.08, 0.0, dot(normal, normalize(float3(-0.55, 0.3, 0.78))));
                // The web build darkens in screen colours.
                float3 tone = LinearToSRGB(color) * lerp(_Shade.rgb, 1.0, lit);
                // Screen-blended on the edge turned to the lamp, as Novent/Vertex Toon does.
                float edge = smoothstep(0.45, 0.75, 1.0 - abs(normal.z));
                float side = smoothstep(0.1, 0.4, dot(normalWS, _NoventRimDirection.xyz));
                tone = 1.0 - (1.0 - tone) * (1.0 - saturate(_NoventRimColor.rgb) * edge * side);
                color = SRGBToLinear(lerp(tone, ChokeColor, _Choke));
                return half4(color, 1);
            }
            ENDHLSL
        }

        // shortcut: the hull is pushed along the model's normals, so hard edges can open; bake smooth normals if they show.
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                float2 way = mul((float3x3)UNITY_MATRIX_VP, output.normalWS).xy * _ScreenParams.xy;
                way /= max(length(way), 0.0001);
                float pixels = _LineWidth * _ScreenParams.y / 1080.0;
                output.positionCS.xy += way * pixels * 2.0 / _ScreenParams.xy * output.positionCS.w;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                Dither(input.positionCS);
                return half4(lerp(_LineColor.rgb, SRGBToLinear(DangerColor), _ChokeLine), 1);
            }
            ENDHLSL
        }
    }
}

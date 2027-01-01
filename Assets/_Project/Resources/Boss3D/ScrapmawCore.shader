// The crystal in Scrapmaw's open chest and its glow, web 164 trum-3d/khoi-2.mjs and veLoi in scrapmaw.mjs.
// Crack lines and chips are drawn in the stone's own flat coordinates.
Shader "Novent/ScrapmawCore"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

        float3 _Pillar;
        float4x4 _Model, _NormalModel;
        float _White[9];
        float _CoreCracks, _CoreBeat, _Glow;

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 p : TEXCOORD0;
            float3 normal : TEXCOORD1;
        };

        Varyings Vert(Attributes v)
        {
            float3 web = mul(_Model, float4(v.positionOS.xyz, 1.0)).xyz;
            float3 n = normalize(mul((float3x3)_NormalModel, v.normalOS) + 1e-6);
            Varyings o;
            o.positionCS = TransformWorldToHClip(_Pillar + float3(web.x, web.y, -web.z));
            o.p = v.positionOS.xy;
            o.normal = mul((float3x3)UNITY_MATRIX_V, float3(n.x, n.y, -n.z));
            return o;
        }

        // Each crack stage bites a corner off the stone.
        void Chip(float2 p)
        {
            if ((_CoreCracks > 0.5 && p.x + 0.5 * p.y > 0.37) || (_CoreCracks > 1.5 && p.y - 0.4 * p.x > 0.47)
                || (_CoreCracks > 2.5 && p.y + 0.55 * p.x < -0.36)) discard;
        }

        float Segment(float2 p, float2 a, float2 b)
        {
            float2 v = b - a;
            return length(p - a - v * saturate(dot(p - a, v) / dot(v, v)));
        }

        float3 Display(float3 c)
        {
        #ifndef UNITY_COLORSPACE_GAMMA
            c = SRGBToLinear(c);
        #endif
            return c;
        }
        ENDHLSL

        Pass
        {
            Name "Crystal"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            Stencil { Ref 8 WriteMask 8 Comp Always Pass Replace }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings i, bool isFront : SV_IsFrontFace) : SV_Target
            {
                float2 p = i.p;
                Chip(p);
                float d = dot(normalize(i.normal), normalize(float3(-0.5, 0.55, 0.67)));
                float3 c = d > 0.86 ? float3(0.66, 0.84, 1.0) : d > 0.62 ? float3(0.45, 0.67, 0.96)
                    : d > 0.35 ? float3(0.31, 0.51, 0.86) : float3(0.23, 0.4, 0.74);
                if (!isFront) c = float3(0.09, 0.13, 0.27);
                float line0 = 9.0;
                if (_CoreCracks > 0.5)
                    line0 = min(line0, min(Segment(p, float2(-0.03, 0.47), float2(-0.17, 0.29)),
                        min(Segment(p, float2(-0.17, 0.29), float2(-0.05, 0.17)), Segment(p, float2(-0.05, 0.17), float2(-0.15, -0.05)))));
                if (_CoreCracks > 1.5)
                    line0 = min(line0, min(Segment(p, float2(-0.05, 0.17), float2(0.13, 0.05)), Segment(p, float2(0.13, 0.05), float2(0.07, -0.22))));
                if (_CoreCracks > 2.5)
                    line0 = min(line0, min(Segment(p, float2(-0.4, 0.02), float2(-0.15, -0.05)),
                        min(Segment(p, float2(-0.15, -0.05), float2(-0.09, -0.28)), Segment(p, float2(0.13, 0.05), float2(0.4, 0.0)))));
                c *= 1.0 + 0.09 * _CoreCracks * _CoreBeat;
                c = lerp(float3(0.114, 0.098, 0.188), c, smoothstep(0.04, 0.047, line0));
                c = lerp(lerp(float3(0.62, 0.87, 1.0), (float3)1, _CoreBeat), c, smoothstep(0.022, 0.03, line0));
                return half4(Display(lerp(c, (float3)1, _White[8])), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            Stencil { Ref 8 WriteMask 8 Comp Always Pass Replace }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings i) : SV_Target
            {
                Chip(i.p);
                return half4(Display(float3(0.114, 0.098, 0.188)), 1);
            }
            ENDHLSL
        }

        Pass
        {
            // A soft blue halo screened over the body around the stone; its quad is already in the world.
            Name "Glow"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend OneMinusDstColor One
            ZTest Always
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex VertGlow
            #pragma fragment Frag

            Varyings VertGlow(Attributes v)
            {
                Varyings o = (Varyings)0;
                o.positionCS = TransformWorldToHClip(v.positionOS.xyz);
                o.p = v.uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float t = saturate((length(i.p) - 0.15) / 0.85);
                float a = t < 0.5 ? lerp(0.6, 0.26, t * 2.0) : lerp(0.26, 0.0, t * 2.0 - 1.0);
                return half4(Display(float3(0.275, 0.549, 1.0)) * (a * _Glow), 1);
            }
            ENDHLSL
        }
    }
}

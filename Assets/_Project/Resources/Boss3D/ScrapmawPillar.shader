// The pillar Scrapmaw wraps: its painting first, then the web's depth-only column so coils behind it are hidden.
Shader "Novent/Scrapmaw Pillar"
{
    Properties
    {
        _BaseMap ("Painting", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        float3 _Pillar;
        float4 _Hong;
        float3 _HongDir;

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
            float3 p : TEXCOORD1;
        };
        ENDHLSL

        Pass
        {
            Name "Painting"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            // The quad is already in world space.
            Varyings Vert(float4 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o = (Varyings)0;
                o.positionCS = TransformObjectToHClip(positionOS.xyz);
                o.uv = uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Depth"
            Tags { "LightMode" = "UniversalForward" }
            ColorMask 0
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o = (Varyings)0;
                o.p = positionOS.xyz;
                o.positionCS = TransformWorldToHClip(_Pillar + float3(o.p.x, o.p.y, -o.p.z));
                return o;
            }

            // Where the top of the column would poke into the throat it is left out.
            half4 Frag(Varyings i) : SV_Target
            {
                float3 v = i.p - _Hong.xyz;
                float d = -dot(v, _HongDir);
                if (d > -0.35 * _Hong.w && d < 1.5 * _Hong.w && length(v + _HongDir * d) < 1.02 * _Hong.w) discard;
                return 0;
            }
            ENDHLSL
        }
    }
}

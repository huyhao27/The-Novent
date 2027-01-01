Shader "Novent/Room Relight"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Off
            ZTest Always
            ZWrite Off
            Blend DstColor One

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _RoomCorners[16];
            int _RoomCount;
            float4 _RoomLight;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 plane : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(positionOS);
                output.positionCS = TransformWorldToHClip(world);
                float x = dot(world, float3(0.70710678, 0, -0.70710678));
                float y = dot(world, float3(0.5, 0.70710678, 0.5));
                output.plane = float2(y + x * 0.70710678, y - x * 0.70710678);
                return output;
            }

            bool Inside(float2 place)
            {
                bool inside = false;
                float2 previous = _RoomCorners[_RoomCount - 1].xy;
                for (int i = 0; i < _RoomCount; i++)
                {
                    float2 next = _RoomCorners[i].xy;
                    if ((next.y > place.y) != (previous.y > place.y))
                    {
                        inside = inside != (place.x < next.x + (previous.x - next.x) * (place.y - next.y) / (previous.y - next.y));
                    }
                    previous = next;
                }
                return inside;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                const float shift = 0.9 * 0.70710678;
                if (!Inside(input.plane) && !Inside(input.plane - shift) && !Inside(input.plane - 2 * shift))
                {
                    discard;
                }

                float distanceShare = length(input.plane - _RoomLight.xy) / _RoomLight.z;
                float edge = saturate(1 - distanceShare * distanceShare);
                half3 light = (half3(180, 168, 92) / 255.0) * edge * edge * _RoomLight.w;
                // DstColor + One implements dst/(1-light) with this source term.
                return half4(light / (1 - light), 1);
            }
            ENDHLSL
        }
    }
}

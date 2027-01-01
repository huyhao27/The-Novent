Shader "Hidden/Novent/OpeningFilm"
{
    Properties
    {
        _MainTex ("Layer", 2D) = "white" {}
        _SrcBlend ("Source blend", Float) = 5
        _DstBlend ("Destination blend", Float) = 10
    }
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            ColorMask RGB
            Blend [_SrcBlend] [_DstBlend]
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Tint, _Region;
            float4 _Glass[23];
            float _Kind, _ClipGlass, _Edge, _Multiply;

            struct Attributes
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                float2 art : TEXCOORD1;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 art : TEXCOORD1;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.position);
                o.uv = v.uv;
                o.art = v.art;
                return o;
            }

            float4 frag(Varyings p) : SV_Target
            {
                if (_ClipGlass > 0.5)
                {
                    bool inside = false;
                    for (int i = 0, j = 22; i < 23; j = i++)
                    {
                        float2 a = _Glass[i].xy;
                        float2 b = _Glass[j].xy;
                        if ((a.y > p.art.y) != (b.y > p.art.y))
                        {
                            inside = inside != (p.art.x < (b.x - a.x) * (p.art.y - a.y) / (b.y - a.y) + a.x);
                        }
                    }
                    clip(inside ? 1 : -1);
                }

                float4 color = _Tint;
                float x = p.uv.x;
                float y = p.uv.y;
                if (_Kind == 0 || _Kind == 6)
                {
                    float4 picture = tex2D(_MainTex, _Region.xy + float2(x, 1 - y) * _Region.zw);
                    #ifndef UNITY_COLORSPACE_GAMMA
                    picture.rgb = LinearToGammaSpace(picture.rgb);
                    #endif
                    color *= picture;
                }
                if (_Kind == 7)
                {
                    // The tint in the shape of the picture.
                    color.a *= tex2D(_MainTex, _Region.xy + float2(x, 1 - y) * _Region.zw).a;
                }
                else if (_Kind == 2)
                {
                    color.a *= 1 - saturate((length(p.uv * 2 - 1) - _Edge) / (1 - _Edge));
                }
                else if (_Kind == 3)
                {
                    color.rgb = lerp(float3(1, 0.34, 0.08), color.rgb, saturate(x * 1.25));
                    color.a *= x * saturate((1 - abs(y * 2 - 1)) * 4);
                }
                else if (_Kind == 4)
                {
                    float taper = 2 * (sqrt(x) - x);
                    color.rgb = lerp(float3(1, 0.93, 0.67), float3(0.95, 0.22, 0.05), saturate(x * 2.2));
                    color.a *= (1 - x) * (1 - x) * saturate((taper - abs(y - 0.5)) * 14);
                }
                else if (_Kind == 5)
                {
                    color.a *= saturate(y / _Edge);
                }
                else if (_Kind == 6)
                {
                    float radius = length((p.uv - 0.5) * 1200);
                    color.a *= saturate((radius - _Edge) / 150);
                }

                return _Multiply > 0.5 ? float4(lerp(1, color.rgb, color.a), 1) : color;
            }
            ENDCG
        }
    }
}

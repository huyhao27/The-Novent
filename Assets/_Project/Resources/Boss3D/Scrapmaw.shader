// Scrapmaw phase 1, web 164 trum-3d/khoi.mjs shaders. Everything is worked out in the web's space around the
// pillar (three.js: z is minus the game's) and moved into the world at the very end. Colours are mixed in sRGB.
Shader "Novent/Scrapmaw"
{
    Properties
    {
        _Skin ("Pattern", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

        #define SCALE 1.2
        #define RINGS 64
        #define SPHERES 20

        TEXTURE2D(_Skin);
        SAMPLER(sampler_Skin);

        float3 _Pillar;
        float _IsTube, _Count, _Upright, _AlongTube, _HasSkin, _Sharpen, _Net, _Pictured;
        float3 _SkinBase;
        float4 _H[RINGS], _D[RINGS], _U[RINGS], _L[RINGS], _Around[SPHERES];
        float4x4 _Model, _NormalModel;
        float4 _Hong;
        float3 _HongDir;
        float _TeethBig, _TeethSmall;
        float _White[9];
        // Phase 2: loose from the pillar, the hole of the open chest, and the matrices of its many solid parts.
        float _Pha, _Xin;
        float4 _Thung;
        float3 _ThungDir;
        float4x4 _Mon[18];

        struct Attributes
        {
            float4 positionOS : POSITION; // tube: ring, angle round it, height off the skin
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            float4 extra : TEXCOORD1; // tube: notch, outline width, group, core light
            float4 tooth : TEXCOORD2;
            float4 more : TEXCOORD3; // dark, inside, tooth ring, own matrix
            float4 color : COLOR;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 p : TEXCOORD0;
            float2 uv : TEXCOORD1;
            float3 color : TEXCOORD2;
            float3 normal : TEXCOORD3;
            float4 shade : TEXCOORD4; // crevice, core light, inside, place along
            float2 part : TEXCOORD5; // group, distance to the mouth along the body
        };

        struct Placed
        {
            float3 p, n;
            float along, toMouth, crevice, inside, core;
        };

        float Crevice(float3 p, float s)
        {
            float xa = length(p.xz) - 0.8 * SCALE + 99.0 * _Pha;
            float ho = p.y > 2.45 * SCALE ? length(float2(max(0.0, xa), p.y - 2.45 * SCALE)) : xa;
            if (_Upright > 0.5)
            {
                [loop] for (int i = 3; i < (int)_Count; i += 2)
                    if (abs(_U[i].w - s) > 2.4 * SCALE) ho = min(ho, length(p - _H[i].xyz) - _H[i].w);
            }
            else
            {
                for (int i = 0; i < SPHERES; i++) ho = min(ho, length(p - _Around[i].xyz) - _Around[i].w);
            }
            return saturate(1.0 - ho / 0.34);
        }

        // Light of the pillar core on the skin facing it.
        float CoreLight(float3 p, float3 n, float wrap)
        {
            float3 l = float3(0.0, 1.55 * SCALE, 0.0) - p;
            float reach = length(l);
            return max(0.0, dot(n, l / reach) + wrap) * saturate(1.75 - reach / (1.7 * SCALE));
        }

        // A tube vertex rides the rings; a solid one takes its part's matrix. outline: push the back faces out.
        Placed Place(Attributes v, bool outline)
        {
            Placed o;
            if (_IsTube > 0.5)
            {
                float ring = v.positionOS.x, angle = v.positionOS.y, above = v.positionOS.z;
                int i = (int)min(floor(ring), _Count - 2.0);
                float f = ring - i;
                float4 h = lerp(_H[i], _H[i + 1], f), d = lerp(_D[i], _D[i + 1], f), u = lerp(_U[i], _U[i + 1], f);
                float3 t = normalize(d.xyz);
                float3 up = lerp(_L[i], _L[i + 1], f).xyz;
                up = normalize(up - t * dot(up, t));
                float3 e = up * cos(angle) + cross(up, t) * sin(angle);
                float notch = v.extra.x;
                if (_Upright > 0.5) notch *= lerp(0.5, 1.0, lerp(smoothstep(-0.2, 0.5, -dot(e.xz, normalize(h.xz))), -0.4, _Pha));
                float radius = h.w - notch;
                float bend = dot(u.xyz, e);
                if (bend * radius > 0.75) radius = 0.75 / bend;
                float3 p = h.xyz + e * (radius + above);
                float3 n = normalize(e - t * d.w);
                float width = v.extra.y;
                if (outline) p += n * _Net * width;
                float xa = length(p.xz);
                o.p = p;
                o.n = n;
                o.along = u.w;
                o.toMouth = _Upright > 0.5 ? _U[(int)_Count - 1].w - u.w : 999.0;
                o.crevice = 0;
                o.inside = 0;
                o.core = 0;
                if (!outline)
                {
                    o.crevice = xa > 3.2 ? 0.0 : max(Crevice(p, u.w) * width, 0.15 * (1.0 - width));
                    o.inside = xa > 2.9 ? 0.0 : max(0.0, -dot(n.xz, p.xz) / max(xa, 0.01)) * width * (1.0 - _Pha);
                    o.core = CoreLight(p, n, 0.1) * width * (1.0 - _Pha);
                }
                return o;
            }

            float3 local = v.positionOS.xyz;
            if (v.more.z > 0.5)
            {
                // Teeth flare about their roots.
                float a = v.more.z < 1.5 ? _TeethBig : _TeethSmall;
                float2 e = v.tooth.xy;
                float z0 = v.tooth.w, z = local.z - z0;
                float out0 = dot(local.xy, e) - v.tooth.z;
                float move = out0 * cos(a) + z * sin(a) - out0;
                local.xy += e * move;
                local.z = z0 + z * cos(a) - out0 * sin(a);
            }
            if (outline) local += v.normalOS * v.extra.y * _Net;
            if (v.more.w > 0.5)
            {
                float4x4 m = _Mon[(int)(v.more.w - 0.5)];
                o.p = mul(m, float4(local, 1.0)).xyz;
                o.n = normalize(mul((float3x3)m, v.normalOS) + 1e-6);
            }
            else
            {
                o.p = mul(_Model, float4(local, 1.0)).xyz;
                o.n = normalize(mul((float3x3)_NormalModel, v.normalOS) + 1e-6);
            }
            o.along = v.extra.x * 0.3;
            o.toMouth = 999.0;
            o.crevice = v.more.x;
            o.inside = v.more.y;
            o.core = v.extra.w * (1.0 - _Pha);
            return o;
        }

        float3 World(float3 p)
        {
            return _Pillar + float3(p.x, p.y, -p.z);
        }

        Varyings Vert(Attributes v)
        {
            Placed q = Place(v, false);
            Varyings o;
            o.positionCS = TransformWorldToHClip(World(q.p));
            // Solid parts are never cut by the mouth or chest holes.
            o.p = _IsTube > 0.5 ? q.p : float3(999, 999, 999);
            o.uv = _AlongTube > 0.5 ? float2(v.uv.x, q.along * 0.5) : v.uv;
            // Phase 2 pales the notches, or the loose body reads as a string of guts.
            o.color = _IsTube > 0.5 ? lerp(v.color.rgb, (float3)1, 0.6 * _Pha * step(0.001, v.extra.x)) : v.color.rgb;
            o.normal = mul((float3x3)UNITY_MATRIX_V, float3(q.n.x, q.n.y, -q.n.z));
            // The tail tip curls sharply once loose; without this its dark step reads as a hole.
            if (_IsTube > 0.5 && _Upright > 0.5)
                o.normal = normalize(o.normal + float3(-0.5, 0.55, 0.67) * 0.75 * _Pha * (1.0 - smoothstep(0.9, 2.6, q.along)));
            o.shade = float4(q.crevice, q.core, q.inside, q.along / 0.3);
            o.part = float2(v.extra.z, q.toMouth);
            return o;
        }

        Varyings VertOutline(Attributes v)
        {
            Placed q = Place(v, true);
            Varyings o = (Varyings)0;
            // No width, no outline: fold the triangle away.
            o.positionCS = _Net > 0 ? TransformWorldToHClip(World(q.p)) : float4(0, 0, 0, 0);
            o.p = _IsTube > 0.5 ? q.p : float3(999, 999, 999);
            o.part = float2(v.extra.z, q.toMouth);
            return o;
        }

        // The skin funnel of the mouth: the neck inside it is not drawn.
        void CutMouth(float3 p, float toMouth)
        {
            // The chest hole cuts the belly only, so a flattened body is not holed through the back.
            if (distance(p, _Thung.xyz) < _Thung.w && dot(p - _Thung.xyz, _ThungDir) > -0.6 * _Thung.w) discard;
            if (toMouth > 1.5 * _Hong.w) return;
            float3 v = p - _Hong.xyz;
            float d = -dot(v, _HongDir);
            if (d > -1.5 * _Hong.w && d < 1.25 * _Hong.w
                && length(v + _HongDir * d) < 0.86 * _Hong.w * (1.0 - max(d, 0.0) / (1.3 * _Hong.w)))
                discard;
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
            Name "Skin"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            Stencil { Ref 8 WriteMask 8 Comp Always Pass Replace }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings i) : SV_Target
            {
                CutMouth(i.p, i.part.y);
                float3 v = 1;
                if (_HasSkin > 0.5)
                {
                    // The web counts v from the top of the picture.
                    v = SAMPLE_TEXTURE2D(_Skin, sampler_Skin, float2(i.uv.x, 1.0 - i.uv.y)).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    v = LinearToSRGB(v);
                #endif
                    v = saturate(_SkinBase * pow(v / _SkinBase, _Sharpen));
                }
                float3 c = v * i.color;
                float crevice = i.shade.x, core = i.shade.y, inside = i.shade.z, along = i.shade.w;
                float d = dot(normalize(i.normal), normalize(float3(-0.5, 0.55, 0.67)));
                float open = 1.0 - smoothstep(0.5, 0.75, crevice);
                c *= lerp((float3)1, float3(1.14, 1.08, 1.03), smoothstep(0.55, 0.58, d) * open);
                c *= lerp((float3)1, float3(1.25, 1.23, 1.19), smoothstep(0.76, 0.86, d) * step(crevice, 0.12));
                c *= lerp(float3(0.7, 0.6, 0.7), (float3)1, smoothstep(0.2, 0.24, d - crevice * 0.7));
                c *= lerp(float3(0.72, 0.66, 0.74), (float3)1, smoothstep(-0.3, -0.26, d));
                float fold = abs(frac(along + 0.1 * sin(i.uv.x * 12.566)) - 0.5) * 2.0;
                c *= 1.0 - 0.5 * smoothstep(0.76, 0.9, fold) * smoothstep(0.05, 0.4, inside);
                c *= lerp(1.0, 0.4, smoothstep(0.52, 0.58, inside));
                float glow = 0.35 * smoothstep(0.3, 0.62, core) + 0.65 * smoothstep(0.62, 0.85, core);
                c += float3(0.5, 0.34, 0.02) * glow * (0.42 + 0.8 * c) * open;
                c *= lerp(1.0, 0.32, smoothstep(0.66, 0.78, crevice));
                c = lerp(c, float3(0.114, 0.098, 0.188), smoothstep(0.88, 0.93, crevice));
                // A dead hide turns dull.
                c = lerp(c, (0.55 * c + 0.45 * dot(c, float3(0.3, 0.5, 0.2))) * float3(0.78, 0.76, 0.84), _Xin);
                return half4(Display(lerp(min(c, 1.0), (float3)1, _White[(int)(i.part.x + 0.5)])), 1);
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
            #pragma vertex VertOutline
            #pragma fragment Frag

            half4 Frag(Varyings i) : SV_Target
            {
                CutMouth(i.p, i.part.y);
                return half4(Display(float3(0.122, 0.133, 0.220)), 1);
            }
            ENDHLSL
        }

        Pass
        {
            // The body laid on the floor under a high light. Writing depth keeps overlapping coils one shade.
            Name "FloorShadow"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZTest Less
            ZWrite On
            Cull Off
            HLSLPROGRAM
            #pragma vertex VertShadow
            #pragma fragment Frag

            float4 VertShadow(Attributes v) : SV_POSITION
            {
                float3 w = World(Place(v, false).p);
                float slant = 0.12 * w.y;
                return TransformWorldToHClip(float3(w.x + slant, 0.01, w.z + slant));
            }

            half4 Frag() : SV_Target
            {
                return half4(Display(float3(0.02, 0.02, 0.06)), 0.38);
            }
            ENDHLSL
        }
    }
}

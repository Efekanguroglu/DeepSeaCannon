// Zemini çizer: anime çizgisi ve ışık bandı, Van Gogh fırça izleri, gerçekçi kum/kaya dokusu.
// Doğal dalgalanan tortu katmanları, ince kum taneleri, gömülü çakıllar, yüzeyde su ışığı (kostik),
// derine indikçe suyun pusuna karışan renk.
//
// Harita dokusu bir renk resmi değil, veri taşır (her yakınlaştırmada pürüzsüz sınırlar için):
//   R = yüzeyden derinlik (0 = yüzey, 1 = 64 hücre ve daha derin)
//   G = vurgu deseni gürültüsü (lekeler / damarlar)
//   B = yanık (krater kenarı koyuluğu)
//   A = katılık
// Renkler materyalden gelir; her biyomun materyali kendi paletini taşır.
Shader "Cannon DeepSea/Anime Terrain"
{
    Properties
    {
        [PerRendererData] _MainTex ("Harita (veri)", 2D) = "white" {}

        [Header(Palet)]
        _SurfaceColor ("Yüzey Rengi", Color) = (0.98, 0.88, 0.56, 1)
        _MiddleColor ("Orta Katman Rengi", Color) = (0.93, 0.72, 0.43, 1)
        _DeepColor ("Derin Katman Rengi", Color) = (0.72, 0.52, 0.44, 1)
        _AccentColor ("Vurgu Rengi", Color) = (0.56, 0.80, 0.74, 1)
        [Enum(Lekeler, 0, Damarlar, 1)] _AccentMode ("Vurgu Deseni", Float) = 0
        _SurfaceDepth ("Yüzey Katmanı Kalınlığı", Range(0, 1)) = 0.08
        _MiddleDepth ("Orta Katman Sınırı", Range(0, 1)) = 0.41
        _ScorchColor ("Yanık Rengi (çarpım)", Color) = (0.45, 0.38, 0.62, 1)

        [Header(Cizgi ve Isik)]
        _Threshold ("Katılık Eşiği", Range(0.05, 0.95)) = 0.5
        _OutlineColor ("Kontur Rengi", Color) = (0.12, 0.10, 0.22, 1)
        _OutlineWidth ("Kontur Kalınlığı", Range(0.01, 0.45)) = 0.28
        _RimColor ("Işık Kenarı Rengi", Color) = (1, 0.97, 0.85, 1)
        _RimStrength ("Işık Kenarı Gücü", Range(0, 1)) = 0.55
        _ShadowColor ("Gölge Rengi (çarpım)", Color) = (0.70, 0.66, 0.88, 1)
        _ShadowStrength ("Gölge Gücü", Range(0, 1)) = 0.7
        _BandWidth ("Işık/Gölge Bandı (doku pikseli)", Range(1, 6)) = 3
        _LightDir ("Işık Yönü (x, y)", Vector) = (-0.35, 1, 0, 0)

        [Header(Firca Dokunusu)]
        [NoScaleOffset] _DetailTex ("Fırça Dokusu", 2D) = "gray" {}
        _DetailScale ("Fırça Ölçeği (1/birim)", Float) = 0.12
        _DetailStrength ("Fırça Lekesi Gücü", Range(0, 0.3)) = 0.08

        [Header(Gercekcilik)]
        _GrainStrength ("Kum Tanesi Gücü", Range(0, 0.4)) = 0.12
        _StrataStrength ("Tortu Katmanı Gücü", Range(0, 1)) = 0.5
        _PebbleStrength ("Çakıl Gücü", Range(0, 1)) = 0.8
        _CausticColor ("Su Işığı Rengi", Color) = (0.85, 1, 0.95, 1)
        _CausticStrength ("Su Işığı Gücü", Range(0, 1)) = 0.22
        _FogColor ("Derinlik Pusu Rengi", Color) = (0.05, 0.18, 0.28, 1)
        _FogStrength ("Derinlik Pusu Gücü", Range(0, 1)) = 0.35
        _FogTopY ("Pus Başlangıcı (Y)", Float) = 14
        _FogBottomY ("Pus Tam (Y)", Float) = -2
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_MainTex);    SAMPLER(sampler_MainTex);
        TEXTURE2D(_DetailTex);  SAMPLER(sampler_DetailTex);
        float4 _MainTex_TexelSize; // Unity doldurur

        CBUFFER_START(UnityPerMaterial)
            half4 _SurfaceColor;
            half4 _MiddleColor;
            half4 _DeepColor;
            half4 _AccentColor;
            float _AccentMode;
            float _SurfaceDepth;
            float _MiddleDepth;
            half4 _ScorchColor;
            float _Threshold;
            half4 _OutlineColor;
            float _OutlineWidth;
            half4 _RimColor;
            float _RimStrength;
            half4 _ShadowColor;
            float _ShadowStrength;
            float _BandWidth;
            float4 _LightDir;
            float _DetailScale;
            float _DetailStrength;
            float _GrainStrength;
            float _StrataStrength;
            float _PebbleStrength;
            half4 _CausticColor;
            float _CausticStrength;
            half4 _FogColor;
            float _FogStrength;
            float _FogTopY;
            float _FogBottomY;
        CBUFFER_END

        struct Attributes
        {
            float3 positionOS : POSITION;
            float4 color      : COLOR;
            float2 uv         : TEXCOORD0;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float4 color      : COLOR;
            float2 uv         : TEXCOORD0;
            float2 worldXY    : TEXCOORD1;
        };

        Varyings vert(Attributes input)
        {
            Varyings o;
            float3 positionWS = TransformObjectToWorld(input.positionOS);
            o.positionCS = TransformWorldToHClip(positionWS);
            o.uv = input.uv;
            o.color = input.color;
            o.worldXY = positionWS.xy;
            return o;
        }

        float AlphaAt(float2 uv)
        {
            return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a;
        }

        float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
        float2 Hash2(float2 p) { return frac(sin(float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)))) * 43758.5453); }

        float ValueNoise(float2 p)
        {
            float2 i = floor(p);
            float2 f = frac(p);
            float2 u = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), u.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), u.x), u.y);
        }

        float Fbm(float2 p)
        {
            float v = 0.0, a = 0.5;
            [unroll] for (int i = 0; i < 3; i++) { v += a * ValueNoise(p); p = p * 2.07 + 11.3; a *= 0.5; }
            return v;
        }

        // Gömülü çakıllar: x = kaplama, y = ışık (-1..1)
        float2 Pebbles(float2 w, float density)
        {
            float2 g = w * 2.4;
            float2 i = floor(g);
            float2 f = frac(g);
            float2 result = float2(0, 0);
            [unroll] for (int y = -1; y <= 1; y++)
            [unroll] for (int x = -1; x <= 1; x++)
            {
                float2 o = float2(x, y);
                float2 h = Hash2(i + o);
                if (h.x > density) continue;
                float2 center = o + 0.2 + h * 0.6;
                float radius = 0.09 + h.y * h.y * 0.22;
                float2 d = (f - center) / float2(radius * (1.15 + h.x * 0.8), radius);
                float r = length(d) + (ValueNoise(d * 2.5 + h * 17.0) - 0.5) * 0.3;
                float cov = 1.0 - smoothstep(0.85, 1.0, r);
                if (cov > result.x)
                {
                    float lit = dot(normalize(d + 1e-4), float2(-0.35, 0.94)) * smoothstep(0.2, 1.0, r);
                    result = float2(cov, lit);
                }
            }
            return result;
        }

        float Crisp(float edge, float value)
        {
            float w = max(fwidth(value), 1e-4);
            return smoothstep(edge - w, edge + w, value);
        }

        half4 frag(Varyings input) : SV_Target
        {
            float2 ts = _MainTex_TexelSize.xy;
            half4 data = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);

            // Hafif yumuşatılmış alfa: hücre basamakları yerine düzgün çizgi
            float alpha = data.a * 0.4
                        + (AlphaAt(input.uv + float2(ts.x, 0)) + AlphaAt(input.uv - float2(ts.x, 0))
                         + AlphaAt(input.uv + float2(0, ts.y)) + AlphaAt(input.uv - float2(0, ts.y))) * 0.15;

            float aa = max(fwidth(alpha), 1e-4);
            float solid = smoothstep(_Threshold - aa, _Threshold + aa, alpha);
            clip(solid - 0.002);

            float2 w = input.worldXY;

            // Katman renkleri: sınırlar doğal tortu gibi dalgalanır
            float depth = data.r;
            float wav = (Fbm(w * float2(0.35, 0.9)) - 0.5) * 0.07;
            float dd = depth + wav;
            half3 color = lerp(_SurfaceColor.rgb, _MiddleColor.rgb, smoothstep(_SurfaceDepth - 0.015, _SurfaceDepth + 0.03, dd));
            color = lerp(color, _DeepColor.rgb, smoothstep(_MiddleDepth - 0.07, _MiddleDepth + 0.09, dd));
            float below = smoothstep(_SurfaceDepth, _SurfaceDepth + 0.08, depth);

            // Tortu katmanları: ince, yatay, hafif eğri çizgiler
            float strataY = w.y * 3.2 + (Fbm(w * float2(0.18, 0.4)) - 0.5) * 4.0;
            float strata = smoothstep(0.82, 0.97, abs(sin(strataY)));
            color *= 1.0 - strata * 0.09 * _StrataStrength * below;

            // Vurgu deseni: damarlar (kristal, lav) veridendir; lekeler yerine gerçekçi çakıllar
            if (_AccentMode < 0.5)
            {
                float2 peb = Pebbles(w, lerp(0.05, 0.13, below));
                half3 stone = lerp(_DeepColor.rgb, _AccentColor.rgb, 0.65 + Hash(floor(w * 2.4)) * 0.35);
                stone *= 1.0 + peb.y * 0.28;
                float pebEdge = smoothstep(0.0, 0.25, peb.x) * (1.0 - smoothstep(0.25, 1.0, peb.x));
                stone = lerp(stone, _OutlineColor.rgb, pebEdge * 0.45);
                color = lerp(color, stone, peb.x * _PebbleStrength * (0.3 + 0.5 * below));
            }
            else
            {
                float vein = 1.0 - Crisp(0.016, abs(data.g - 0.5));
                vein *= Crisp(_SurfaceDepth + 0.03, depth);
                color = lerp(color, _AccentColor.rgb, vein);
                color += _AccentColor.rgb * (1.0 - smoothstep(0.0, 0.08, abs(data.g - 0.5))) * 0.25 * below;
            }

            // Van Gogh fırça izi: yönlü, düşük kontrast
            half s = SAMPLE_TEXTURE2D(_DetailTex, sampler_DetailTex, w * float2(_DetailScale * 0.6, _DetailScale * 1.8)).r;
            color *= 1.0h + (s - 0.5h) * _DetailStrength * 2.0h;

            // Kum taneleri: ince açık/koyu benekler
            float grain = (ValueNoise(w * 42.0) - 0.5) + (ValueNoise(w * 97.0 + 3.0) - 0.5) * 0.6;
            color *= 1.0 + grain * _GrainStrength;

            // Krater yanığı
            color = lerp(color, color * _ScorchColor.rgb, saturate(data.b));

            // Kenara yakınlık ve dışa bakan yön: çevredeki 8 örnekten
            float inner = 0;
            float2 gradient = 0;
            const float d = 0.70710678;
            float2 dirs[8] = { float2(1, 0), float2(d, d), float2(0, 1), float2(-d, d),
                               float2(-1, 0), float2(-d, -d), float2(0, -1), float2(d, -d) };
            [unroll] for (int i = 0; i < 8; i++)
            {
                float sample = AlphaAt(input.uv + dirs[i] * ts * _BandWidth);
                inner += sample;
                gradient += dirs[i] * sample;
            }
            inner /= 8.0;
            float2 outward = -gradient;
            float len = length(outward);
            outward = len > 1e-3 ? outward / len : float2(0, 0);

            float band = 1.0 - smoothstep(0.80, 0.84, inner);
            float facing = dot(outward, normalize(_LightDir.xy));
            float rim = band * smoothstep(0.20, 0.30, facing);
            float shade = band * smoothstep(0.20, 0.30, -facing);

            color = lerp(color, color * _ShadowColor.rgb, shade * _ShadowStrength);
            // İç taraf: kenardan uzaklaştıkça hafif ortam gölgesi
            color *= lerp(1.0, 0.9, smoothstep(0.0, 0.35, depth));
            color = lerp(color, _RimColor.rgb, rim * _RimStrength);

            // Su ışığı: yüzeye ve yukarı bakan kenarlara düşen kıvrımlı ışık ağı
            float time = _Time.y;
            float2 c = w * 1.35;
            float v = abs(sin(c.x + sin(c.y * 1.3 + time * 0.7)) + sin(c.y * 1.1 + sin(c.x * 0.9 - time * 0.5)));
            float web = 1.0 - smoothstep(0.02, 0.22, v);
            float nearTop = 1.0 - smoothstep(0.0, _SurfaceDepth * 2.5, depth);
            float lightDepth = smoothstep(_FogBottomY, _FogTopY + 4.0, w.y);
            color += _CausticColor.rgb * web * saturate(nearTop + rim) * _CausticStrength * lightDepth;

            // Derinlik pusu: aşağıda zemin suyun rengine karışır
            float fog = saturate((_FogTopY - w.y) / max(_FogTopY - _FogBottomY, 1e-3));
            color = lerp(color, _FogColor.rgb, fog * fog * _FogStrength);

            // İnce, renkli kontur (anime çizgisi)
            float outline = 1.0 - smoothstep(_Threshold + _OutlineWidth - aa, _Threshold + _OutlineWidth + aa, alpha);
            color = lerp(color, _OutlineColor.rgb, outline * _OutlineColor.a);

            return half4(saturate(color), solid) * input.color;
        }
        ENDHLSL

        Pass
        {
            Name "Anime2D"
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDHLSL
        }

        Pass
        {
            Name "AnimeUnlit"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDHLSL
        }
    }

    Fallback Off
}

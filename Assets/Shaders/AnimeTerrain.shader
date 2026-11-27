// Zemini anime arka planı tarzında çizer: düz renk katmanları, keskin koyu kontur,
// ışık alan kenarlarda parlak "rim" bandı, alt yüzlerde gölge bandı, hafif fırça lekeleri.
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

            // Katman renkleri: derinlik verisinden keskin ama pürüzsüz sınırlar
            float depth = data.r;
            half3 color = lerp(_SurfaceColor.rgb, _MiddleColor.rgb, Crisp(_SurfaceDepth, depth));
            color = lerp(color, _DeepColor.rgb, Crisp(_MiddleDepth, depth));

            // Vurgu deseni (yüzey kabuğunda yok)
            float accent = _AccentMode < 0.5
                ? Crisp(0.775, data.g)
                : 1.0 - Crisp(0.016, abs(data.g - 0.5));
            accent *= Crisp(_SurfaceDepth + 0.03, depth);
            color = lerp(color, _AccentColor.rgb, accent);

            // Fırça lekesi dokunuşu (Van Gogh + anime): keskin kenarlı, hafif açık/koyu lekeler
            half s = SAMPLE_TEXTURE2D(_DetailTex, sampler_DetailTex, input.worldXY * _DetailScale).r;
            half dabs = smoothstep(0.64h, 0.68h, s) - (1.0h - smoothstep(0.30h, 0.34h, s));
            color *= 1.0h + dabs * _DetailStrength;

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
            color = lerp(color, _RimColor.rgb, rim * _RimStrength);

            // Keskin kontur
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

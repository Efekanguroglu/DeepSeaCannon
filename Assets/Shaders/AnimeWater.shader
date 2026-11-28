// Arka plandaki derin suyu çizer. Üç yaklaşımın karışımı:
//   Gerçekçilik  — yumuşak derinlik gradyanı, yukarıdan süzülen hacimli ışık huzmeleri,
//                  pus içinde kaybolan uzak kaya sırtları ve yosun gövdeleri.
//   Anime        — temiz renk katmanları, yüzeye yakın parlak ışık ağı.
//   Van Gogh     — akıntı yönünde kıvrılan, düşük kontrastlı fırça darbeleri ve
//                  çok hafif, yavaş dönen yumuşak girdaplar (baş döndürmesin diye zayıf).
// _FlowOffset akıntıyla birlikte kayar (bkz. PaintedWaterBackground).
Shader "Cannon DeepSea/Anime Water"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _ColorTop ("Üst Renk", Color) = (0.36, 0.70, 0.76, 1)
        _ColorMid ("Orta Renk", Color) = (0.16, 0.45, 0.58, 1)
        _ColorBottom ("Alt Renk", Color) = (0.05, 0.20, 0.32, 1)
        _BandMid ("Alt/Orta Sınırı", Range(0, 1)) = 0.36
        _BandTop ("Orta/Üst Sınırı", Range(0, 1)) = 0.74
        _BandSoftness ("Sınır Yumuşaklığı", Range(0.001, 0.4)) = 0.2
        _RayColor ("Işık Huzmesi Rengi", Color) = (0.80, 0.98, 0.95, 1)
        _RayStrength ("Işık Huzmesi Gücü", Range(0, 1)) = 0.16
        _RaySpeed ("Işık Huzmesi Hızı", Float) = 0.25
        _CausticColor ("Kostik Rengi", Color) = (0.9, 1, 1, 1)
        _CausticStrength ("Kostik Gücü", Range(0, 1)) = 0.22
        _CausticScale ("Kostik Ölçeği", Float) = 1.25
        _SwirlColor ("Girdap Rengi", Color) = (0.9, 1, 1, 1)
        _Swirl1 ("Girdap 1 (x, y, yarıçap, güç)", Vector) = (7.5, 14.5, 2.2, 0.06)
        _Swirl2 ("Girdap 2 (x, y, yarıçap, güç)", Vector) = (21.5, 12.5, 1.5, 0.05)
        _SwirlTurns ("Girdap Tur Sayısı", Range(1, 6)) = 2.5
        _SwirlSpeed ("Girdap Dönüş Hızı (tur/sn)", Range(0, 0.2)) = 0.01
        _BrushStrength ("Fırça Darbesi Gücü", Range(0, 0.3)) = 0.07
        _SilhouetteColor ("Uzak Siluet Rengi", Color) = (0.05, 0.17, 0.25, 1)
        _SilhouetteStrength ("Uzak Siluet Gücü", Range(0, 1)) = 0.5
        _KelpDensity ("Uzak Yosun Sıklığı", Range(0, 1)) = 0.45
        _GradientBottom ("Gradyan Alt (Y)", Float) = 0
        _GradientTop ("Gradyan Üst (Y)", Float) = 18
        _FlowOffset ("Akıntı Kayması", Float) = 0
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

        CBUFFER_START(UnityPerMaterial)
            half4 _ColorTop;
            half4 _ColorMid;
            half4 _ColorBottom;
            float _BandMid;
            float _BandTop;
            float _BandSoftness;
            half4 _RayColor;
            float _RayStrength;
            float _RaySpeed;
            half4 _CausticColor;
            float _CausticStrength;
            float _CausticScale;
            half4 _SwirlColor;
            float4 _Swirl1;
            float4 _Swirl2;
            float _SwirlTurns;
            float _SwirlSpeed;
            float _BrushStrength;
            half4 _SilhouetteColor;
            float _SilhouetteStrength;
            float _KelpDensity;
            float _GradientBottom;
            float _GradientTop;
            float _FlowOffset;
        CBUFFER_END

        struct Attributes
        {
            float3 positionOS : POSITION;
            float4 color      : COLOR;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float4 color      : COLOR;
            float2 worldXY    : TEXCOORD0;
        };

        Varyings vert(Attributes input)
        {
            Varyings o;
            float3 positionWS = TransformObjectToWorld(input.positionOS);
            o.positionCS = TransformWorldToHClip(positionWS);
            o.color = input.color;
            o.worldXY = positionWS.xy;
            return o;
        }

        float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
        float Hash1(float n) { return frac(sin(n * 91.345) * 47453.5453); }

        float ValueNoise(float2 p)
        {
            float2 i = floor(p);
            float2 f = frac(p);
            float2 u = f * f * (3.0 - 2.0 * f);
            float a = Hash(i), b = Hash(i + float2(1, 0)), c = Hash(i + float2(0, 1)), d = Hash(i + float2(1, 1));
            return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
        }

        float Fbm(float2 p)
        {
            float v = 0.0, a = 0.5;
            [unroll] for (int i = 0; i < 4; i++) { v += a * ValueNoise(p); p = p * 2.03 + 17.1; a *= 0.5; }
            return v;
        }

        // Yumuşak, fırçayla sürülmüş girdap. s = (merkez x, merkez y, yarıçap, güç)
        float SoftSwirl(float2 p, float4 s, float time)
        {
            if (s.z <= 0.0 || s.w <= 0.0) return 0.0;
            float2 d = p - s.xy;
            float r = length(d) / s.z;
            float theta = atan2(d.y, d.x) / 6.2831853;
            float v = frac(r * _SwirlTurns - theta + time * _SwirlSpeed);
            float band = 1.0 - smoothstep(0.08, 0.34, abs(v - 0.5));
            float fade = (1.0 - smoothstep(0.55, 1.0, r)) * smoothstep(0.05, 0.3, r);
            return band * fade * s.w;
        }

        // Uzak kaya sırtı + yosun maskesi (0..1). 'far' arka katman için daha yüksek, daha soluk.
        float Silhouette(float2 p, float baseY, float scale, float height, float seed, float time, float kelp)
        {
            float x = p.x * scale + seed;
            float ridge = baseY + (Fbm(float2(x, seed)) - 0.25) * height;
            // Kaya tepelerinde küçük çıkıntılar
            ridge += (ValueNoise(float2(p.x * 1.7 + seed, seed * 3.1)) - 0.5) * 0.35;
            float rock = 1.0 - smoothstep(ridge - 0.12, ridge + 0.12, p.y);

            // Kaya üzerinden yükselen yosun gövdeleri, akıntıda yavaşça salınır
            float cellWidth = 1.6;
            float cell = floor((p.x + 200.0) / cellWidth);
            float has = step(Hash1(cell + seed * 7.0), kelp);
            float cx = (cell + 0.25 + Hash1(cell + 3.1 + seed) * 0.5) * cellWidth - 200.0;
            float top = ridge + 1.5 + Hash1(cell + 9.7 + seed) * 4.5;
            float h01 = saturate((p.y - ridge + 0.5) / max(top - ridge, 0.5));
            float sway = sin(time * 0.5 + cell * 1.7) * 0.35 * h01 * h01;
            float dx = abs(p.x - cx - sway - sin(p.y * 1.3 + cell) * 0.08);
            float w = lerp(0.11, 0.035, h01);
            float stalk = (1.0 - smoothstep(w, w + 0.05, dx)) * step(p.y, top) * step(ridge - 0.6, p.y) * has;
            // Yaprak demetleri
            float leaf = (1.0 - smoothstep(0.0, 0.16, abs(frac(p.y * 1.4 + cell) - 0.5) * 0.4 + dx * 1.1 - 0.12)) * step(p.y, top - 0.2) * step(ridge, p.y) * has * 0.7;
            return saturate(max(rock, max(stalk, leaf)));
        }

        half4 frag(Varyings input) : SV_Target
        {
            float time = _Time.y;
            float2 p = input.worldXY;
            float span = max(_GradientTop - _GradientBottom, 1e-3);
            float t = saturate((p.y - _GradientBottom) / span);

            // 1) Derinlik gradyanı: yumuşak katmanlar, sınırlar fırça gibi dalgalanır
            float wobble = (Fbm(p * 0.12 + float2(_FlowOffset * 0.15, time * 0.01)) - 0.5) * 0.09;
            float tn = t + wobble;
            half3 color = _ColorBottom.rgb;
            color = lerp(color, _ColorMid.rgb, smoothstep(_BandMid - _BandSoftness, _BandMid + _BandSoftness, tn));
            color = lerp(color, _ColorTop.rgb, smoothstep(_BandTop - _BandSoftness, _BandTop + _BandSoftness, tn));

            // 2) Van Gogh fırça darbeleri: akıntıya göre kıvrılan yön alanı boyunca kısa izler
            float2 q = float2(p.x - _FlowOffset, p.y);
            float angle = (Fbm(q * 0.08) - 0.5) * 2.4;
            float2 dir = float2(cos(angle), sin(angle));
            float2 perp = float2(-dir.y, dir.x);
            float2 sp = float2(dot(q, dir) * 1.1, dot(q, perp) * 7.5);
            float strokes = (ValueNoise(sp) - 0.5) + (ValueNoise(sp * 2.3 + 5.0) - 0.5) * 0.5;
            color *= 1.0 + strokes * _BrushStrength;

            // 3) Uzak siluetler: arka katman pus içinde, ön katman biraz daha koyu
            float far = Silhouette(p, _GradientBottom + 6.5, 0.07, 6.0, 11.0, time, _KelpDensity * 0.6);
            float nearS = Silhouette(p, _GradientBottom + 3.2, 0.11, 4.5, 37.0, time * 1.2, _KelpDensity);
            half3 farColor = lerp(_SilhouetteColor.rgb, color, 0.55);
            half3 nearColor = lerp(_SilhouetteColor.rgb, color, 0.25);
            color = lerp(color, farColor, far * _SilhouetteStrength);
            color = lerp(color, nearColor, nearS * _SilhouetteStrength);

            // 4) Hacimli ışık huzmeleri: eğik, kenarları yumuşak, aşağı indikçe söner
            float slant = p.x + (p.y - _GradientTop) * 0.32;
            float shafts = ValueNoise(float2(slant * 0.42 + time * _RaySpeed * 0.12, time * 0.035));
            shafts = smoothstep(0.45, 0.95, shafts) * 0.75 + smoothstep(0.62, 0.98, ValueNoise(float2(slant * 1.1 - time * _RaySpeed * 0.08, 3.0))) * 0.35;
            float rayFade = smoothstep(0.05, 1.0, t) * (1.0 - nearS * 0.6);
            color = lerp(color, _RayColor.rgb, saturate(shafts * rayFade) * _RayStrength * 1.5);

            // 5) Yüzeye yakın yumuşak ışık ağı
            float2 c = float2(p.x - _FlowOffset, p.y) * _CausticScale;
            float v = abs(sin(c.x + sin(c.y * 1.3 + time * 0.7)) + sin(c.y * 1.1 + sin(c.x * 0.9 - time * 0.5)));
            float web = 1.0 - smoothstep(0.03, 0.3, v);
            color += _CausticColor.rgb * web * _CausticStrength * 0.32 * smoothstep(0.8, 1.05, t);

            // 6) Çok hafif, yavaş girdaplar
            float swirl = saturate(SoftSwirl(p, _Swirl1, time) + SoftSwirl(p, _Swirl2, time + 7.0));
            color = lerp(color, _SwirlColor.rgb, swirl * 0.6);

            // 7) Dipte karanlık, yüzeyde hafif parlama
            color *= lerp(0.78, 1.06, smoothstep(-0.15, 1.05, t));

            return half4(saturate(color), 1.0h) * input.color;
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

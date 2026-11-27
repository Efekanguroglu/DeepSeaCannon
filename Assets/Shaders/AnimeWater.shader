// Arka plandaki suyu anime tarzında çizer: keskin geçişli renk katmanları,
// yukarıdan süzülen ışık huzmeleri ve yüzeye yakın ince kostik (ışık ağı) çizgileri.
// Van Gogh dokunuşu: bir-iki küçük, çok yavaş dönen ince spiral (baş döndürmesin diye hafif tutulur).
// _FlowOffset akıntıyla birlikte kayar.
Shader "Cannon DeepSea/Anime Water"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _ColorTop ("Üst Renk", Color) = (0.45, 0.85, 0.90, 1)
        _ColorMid ("Orta Renk", Color) = (0.20, 0.62, 0.80, 1)
        _ColorBottom ("Alt Renk", Color) = (0.10, 0.35, 0.60, 1)
        _BandMid ("Alt/Orta Sınırı", Range(0, 1)) = 0.36
        _BandTop ("Orta/Üst Sınırı", Range(0, 1)) = 0.72
        _BandSoftness ("Sınır Yumuşaklığı", Range(0.001, 0.1)) = 0.006
        _RayColor ("Işık Huzmesi Rengi", Color) = (0.85, 1, 0.95, 1)
        _RayStrength ("Işık Huzmesi Gücü", Range(0, 1)) = 0.16
        _RaySpeed ("Işık Huzmesi Hızı", Float) = 0.25
        _CausticColor ("Kostik Rengi", Color) = (0.9, 1, 1, 1)
        _CausticStrength ("Kostik Gücü", Range(0, 1)) = 0.35
        _CausticScale ("Kostik Ölçeği", Float) = 1.25
        _SwirlColor ("Spiral Rengi", Color) = (0.9, 1, 1, 1)
        _Swirl1 ("Spiral 1 (x, y, yarıçap, güç)", Vector) = (7.5, 14.5, 2.2, 0.28)
        _Swirl2 ("Spiral 2 (x, y, yarıçap, güç)", Vector) = (21.5, 12.5, 1.5, 0.2)
        _SwirlTurns ("Spiral Tur Sayısı", Range(1, 6)) = 3
        _SwirlSpeed ("Spiral Dönüş Hızı (tur/sn)", Range(0, 0.2)) = 0.015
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

        // İnce, temiz çizgili spiral. s = (merkez x, merkez y, yarıçap, güç)
        float Spiral(float2 p, float4 s, float time)
        {
            if (s.z <= 0.0 || s.w <= 0.0) return 0.0;
            float2 d = p - s.xy;
            float r = length(d) / s.z;
            float theta = atan2(d.y, d.x) / 6.2831853;
            float v = frac(r * _SwirlTurns - theta + time * _SwirlSpeed);
            float dist = abs(v - 0.5);
            float fw = max(fwidth(v), 1e-4);
            float lineMask = 1.0 - smoothstep(0.06 - fw, 0.06 + fw, dist);
            float fade = (1.0 - smoothstep(0.65, 1.0, r)) * smoothstep(0.08, 0.25, r);
            return lineMask * fade * s.w;
        }

        half4 frag(Varyings input) : SV_Target
        {
            float time = _Time.y;
            float2 p = input.worldXY;
            float t = saturate((p.y - _GradientBottom) / max(_GradientTop - _GradientBottom, 1e-3));

            // Keskin renk katmanları, sınırları hafifçe dalgalanır
            float wobble = sin(p.x * 0.45 + time * 0.6) * 0.010 + sin(p.x * 0.13 - time * 0.3) * 0.018;
            half3 color = _ColorBottom.rgb;
            color = lerp(color, _ColorMid.rgb, smoothstep(_BandMid - _BandSoftness, _BandMid + _BandSoftness, t + wobble));
            color = lerp(color, _ColorTop.rgb, smoothstep(_BandTop - _BandSoftness, _BandTop + _BandSoftness, t + wobble));

            // Eğik ışık huzmeleri: yukarıda güçlü, aşağı indikçe söner
            float r = p.x * 0.55 + p.y * 0.25;
            float rays = (sin(r * 0.9 + time * _RaySpeed) * 0.5 + 0.5) * (sin(r * 0.37 - time * _RaySpeed * 0.7) * 0.5 + 0.5);
            rays = smoothstep(0.50, 0.58, rays) * smoothstep(0.15, 1.0, t);
            color = lerp(color, _RayColor.rgb, rays * _RayStrength);

            // Kostik ağı: akıntıyla kayan ince parlak çizgiler
            float2 c = float2(p.x - _FlowOffset, p.y) * _CausticScale;
            float v = abs(sin(c.x + sin(c.y * 1.3 + time * 0.8)) + sin(c.y * 1.1 + sin(c.x * 0.9 - time * 0.6)));
            float lines = 1.0 - smoothstep(0.035, 0.065, v);
            color += _CausticColor.rgb * lines * _CausticStrength * smoothstep(0.55, 0.95, t);

            // Van Gogh dokunuşu: küçük, yavaş spiraller
            float swirl = saturate(Spiral(p, _Swirl1, time) + Spiral(p, _Swirl2, time + 7.0));
            color = lerp(color, _SwirlColor.rgb, swirl);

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

// Zemini fırça darbeleriyle boyanmış gibi çizer.
// Harita dokusu: RGB = zeminin rengi, A = katı mı (bilinear okunur, kenarlar yumuşak çıkar).
// Fırça dokusu: R = fırça izi parlaklığı, G = kenar titremesi, B = renk tonu oynaması. Dünya koordinatında döşenir.
Shader "Cannon DeepSea/Painted Terrain"
{
    Properties
    {
        [PerRendererData] _MainTex ("Harita", 2D) = "white" {}
        [NoScaleOffset] _StrokeTex ("Fırça Dokusu", 2D) = "gray" {}
        _StrokeScale ("Fırça Ölçeği (1/birim)", Float) = 0.08
        _StrokeStrength ("Fırça İzi Gücü", Range(0, 1)) = 0.45
        _HueShift ("Ton Oynaması", Range(0, 0.5)) = 0.12
        _Saturation ("Doygunluk", Range(0, 2)) = 1.15
        _Threshold ("Katılık Eşiği", Range(0.05, 0.95)) = 0.5
        _EdgeJitter ("Kenar Titremesi", Range(0, 0.6)) = 0.18
        _EdgeColor ("Kontur Rengi", Color) = (0.08, 0.12, 0.30, 1)
        _EdgeWidth ("Kontur Kalınlığı", Range(0.01, 0.9)) = 0.22
        _EdgeSoftness ("Kenar Yumuşaklığı (doku pikseli)", Range(0, 2)) = 1.0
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
        TEXTURE2D(_StrokeTex);  SAMPLER(sampler_StrokeTex);
        float4 _MainTex_TexelSize; // Unity doldurur (sprite dokusu renderer başına gelir)

        CBUFFER_START(UnityPerMaterial)
            float _StrokeScale;
            float _StrokeStrength;
            float _HueShift;
            float _Saturation;
            float _Threshold;
            float _EdgeJitter;
            half4 _EdgeColor;
            float _EdgeWidth;
            float _EdgeSoftness;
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

        half3 AdjustSaturation(half3 c, half s)
        {
            half luma = dot(c, half3(0.299h, 0.587h, 0.114h));
            return lerp(luma.xxx, c, s);
        }

        // Alfayı komşularıyla yumuşatır: hücre basamakları yerine pürüzsüz bir kenar çizgisi çıkar.
        float SoftAlpha(float2 uv)
        {
            float2 o = _MainTex_TexelSize.xy * _EdgeSoftness;
            float a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a * 0.4;
            a += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(o.x, 0)).a * 0.15;
            a += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - float2(o.x, 0)).a * 0.15;
            a += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(0, o.y)).a * 0.15;
            a += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - float2(0, o.y)).a * 0.15;
            return a;
        }

        half4 frag(Varyings input) : SV_Target
        {
            half3 mapColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).rgb;
            float alpha = SoftAlpha(input.uv);
            half4 stroke = SAMPLE_TEXTURE2D(_StrokeTex, sampler_StrokeTex, input.worldXY * _StrokeScale);

            // Kenarı fırça dokusuyla titret: düz çizgi yerine elle boyanmış kenar
            float threshold = _Threshold + (stroke.g - 0.5) * _EdgeJitter;
            float aa = max(fwidth(alpha), 1e-4);
            float solid = smoothstep(threshold - aa, threshold + aa, alpha);
            clip(solid - 0.002);

            // Fırça izleri: parlaklık ve hafif ton oynaması
            half3 color = mapColor * lerp(1.0h - _StrokeStrength, 1.0h + _StrokeStrength, stroke.r);
            color += (stroke.b - 0.5h) * _HueShift * half3(0.6h, 0.25h, -0.7h);
            color = AdjustSaturation(color, _Saturation);

            // Koyu mavi kontur: eşiğe yakın bölge
            float edge = 1.0 - smoothstep(threshold + aa, threshold + _EdgeWidth, alpha);
            color = lerp(color, _EdgeColor.rgb, edge * _EdgeColor.a);

            return half4(saturate(color), solid) * input.color;
        }
        ENDHLSL

        Pass
        {
            Name "Painted2D"
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDHLSL
        }

        Pass
        {
            Name "PaintedUnlit"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDHLSL
        }
    }

    Fallback Off
}

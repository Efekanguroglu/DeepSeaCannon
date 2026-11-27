// Takımların etki alanını çizer: daire kaynaklarının birleşimi.
// İçi hafif takım rengi, kenara yaklaştıkça parlayan bir hale ve keskin bir sınır çizgisi (anime tarzı).
// Kaynaklar InfluenceMap bileşeninden gelir: (x, y, yarıçap, 0).
Shader "Cannon DeepSea/Influence Overlay"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _FillAlpha ("Dolgu Saydamlığı", Range(0, 0.5)) = 0.06
        _GlowAlpha ("Kenar Parıltısı", Range(0, 1)) = 0.28
        _GlowWidth ("Parıltı Genişliği (birim)", Range(0.05, 3)) = 0.9
        _LineAlpha ("Sınır Çizgisi Saydamlığı", Range(0, 1)) = 0.9
        _LineWidth ("Sınır Çizgisi Kalınlığı (birim)", Range(0.01, 0.3)) = 0.05
        _DashLength ("Kesik Çizgi Uzunluğu (birim)", Range(0, 2)) = 0.35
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

        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        #define MAX_SOURCES 32

        // Renderer başına (MaterialPropertyBlock) gelir
        float4 _LeftSources[MAX_SOURCES];
        float4 _RightSources[MAX_SOURCES];
        float _LeftCount;
        float _RightCount;
        half4 _LeftColor;
        half4 _RightColor;

        CBUFFER_START(UnityPerMaterial)
            float _FillAlpha;
            float _GlowAlpha;
            float _GlowWidth;
            float _LineAlpha;
            float _LineWidth;
            float _DashLength;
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

        // Birleşik dairelere işaretli mesafe (eksi = içeride). Kaynak yoksa çok büyük döner.
        float LeftDistance(float2 p)
        {
            float d = 1e5;
            [loop] for (int i = 0; i < MAX_SOURCES; i++)
            {
                if (i >= (int)_LeftCount) break;
                d = min(d, length(p - _LeftSources[i].xy) - _LeftSources[i].z);
            }
            return d;
        }

        float RightDistance(float2 p)
        {
            float d = 1e5;
            [loop] for (int i = 0; i < MAX_SOURCES; i++)
            {
                if (i >= (int)_RightCount) break;
                d = min(d, length(p - _RightSources[i].xy) - _RightSources[i].z);
            }
            return d;
        }

        half4 TeamLayer(float d, half3 color, float2 p)
        {
            float fw = max(fwidth(d), 1e-4);
            float inside = 1.0 - smoothstep(-fw, fw, d);
            float glow = smoothstep(-_GlowWidth, 0.0, d);
            float fill = inside * (_FillAlpha + _GlowAlpha * glow * glow);

            // Kesik sınır çizgisi: çizgi boyunca açık/kapalı (dünya koordinatından basit desen)
            float lineMask = 1.0 - smoothstep(_LineWidth - fw, _LineWidth + fw, abs(d));
            if (_DashLength > 0.0)
            {
                float dash = frac((p.x + p.y) / (_DashLength * 2.0));
                lineMask *= step(dash, 0.6);
            }

            float alpha = max(fill, lineMask * _LineAlpha);
            return half4(color * alpha, alpha); // önceden çarpılmış alfa
        }

        half4 frag(Varyings input) : SV_Target
        {
            float2 p = input.worldXY;
            half4 left = TeamLayer(LeftDistance(p), _LeftColor.rgb, p);
            half4 right = TeamLayer(RightDistance(p), _RightColor.rgb, p);
            half4 color = right + left * (1.0h - right.a);
            return color * input.color.a;
        }
        ENDHLSL

        Pass
        {
            Name "Influence2D"
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDHLSL
        }

        Pass
        {
            Name "InfluenceUnlit"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDHLSL
        }
    }

    Fallback Off
}

// Arka plandaki suyu kıvrılan fırça darbeleriyle çizer.
// Birkaç büyük girdap fırça izlerini kendi etrafında döndürür; _FlowOffset akıntıyla birlikte kayar.
Shader "Cannon DeepSea/Painted Water"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [NoScaleOffset] _StrokeTex ("Fırça Dokusu", 2D) = "gray" {}
        _StrokeScale ("Fırça Ölçeği (1/birim)", Float) = 0.07
        _ColorTop ("Üst Renk", Color) = (0.20, 0.42, 0.72, 1)
        _ColorBottom ("Alt Renk", Color) = (0.04, 0.10, 0.30, 1)
        _HighlightColor ("Parıltı Rengi", Color) = (0.75, 0.88, 0.95, 1)
        _HighlightAmount ("Parıltı Miktarı", Range(0, 1)) = 0.35
        _StrokeStrength ("Fırça İzi Gücü", Range(0, 1)) = 0.35
        _GradientBottom ("Gradyan Alt (Y)", Float) = 0
        _GradientTop ("Gradyan Üst (Y)", Float) = 18
        _Swirl1 ("Girdap 1 (x, y, yarıçap, güç)", Vector) = (10, 13, 3.5, 2.2)
        _Swirl2 ("Girdap 2 (x, y, yarıçap, güç)", Vector) = (23, 14.5, 2.8, -1.8)
        _Swirl3 ("Girdap 3 (x, y, yarıçap, güç)", Vector) = (17, 9.5, 2.2, 1.4)
        _SwirlSpeed ("Girdap Dönüş Hızı", Float) = 0.15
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

        TEXTURE2D(_MainTex);    SAMPLER(sampler_MainTex);
        TEXTURE2D(_StrokeTex);  SAMPLER(sampler_StrokeTex);

        CBUFFER_START(UnityPerMaterial)
            float _StrokeScale;
            half4 _ColorTop;
            half4 _ColorBottom;
            half4 _HighlightColor;
            float _HighlightAmount;
            float _StrokeStrength;
            float _GradientBottom;
            float _GradientTop;
            float4 _Swirl1;
            float4 _Swirl2;
            float4 _Swirl3;
            float _SwirlSpeed;
            float _FlowOffset;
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

        // Noktayı bir girdap merkezinin etrafında döndürür; merkeze yaklaştıkça dönüş artar.
        float2 Swirl(float2 p, float4 swirl, float time)
        {
            float2 d = p - swirl.xy;
            float falloff = exp(-dot(d, d) / max(swirl.z * swirl.z, 1e-3));
            float angle = swirl.w * falloff * (1.0 + 0.15 * sin(time));
            float s = sin(angle), c = cos(angle);
            return swirl.xy + float2(c * d.x - s * d.y, s * d.x + c * d.y);
        }

        half4 frag(Varyings input) : SV_Target
        {
            float time = _Time.y * _SwirlSpeed;
            float2 p = input.worldXY;

            p = Swirl(p, _Swirl1, time);
            p = Swirl(p, _Swirl2, time + 1.7);
            p = Swirl(p, _Swirl3, time + 3.1);

            // Hafif dalgalanma ve akıntıyla kayma
            p += float2(sin(p.y * 0.6 + time * 2.0), cos(p.x * 0.5 - time * 1.6)) * 0.35;
            p.x -= _FlowOffset;

            half4 stroke = SAMPLE_TEXTURE2D(_StrokeTex, sampler_StrokeTex, p * _StrokeScale);

            float t = saturate((input.worldXY.y - _GradientBottom) / max(_GradientTop - _GradientBottom, 1e-3));
            half3 color = lerp(_ColorBottom.rgb, _ColorTop.rgb, t);
            color *= lerp(1.0h - _StrokeStrength, 1.0h + _StrokeStrength, stroke.r);
            color = lerp(color, _HighlightColor.rgb, smoothstep(0.72h, 1.0h, stroke.g) * _HighlightAmount * (0.4h + 0.6h * t));

            return half4(saturate(color), 1.0h) * input.color;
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

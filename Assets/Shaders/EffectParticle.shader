// Efekt parçacıkları için basit, ışıksız (unlit) shader.
// Renk önceden alfa ile çarpılır (premultiplied); böylece aynı shader iki şekilde karışır:
//   Saydam: Hedef = OneMinusSrcAlpha (kum, is, kabarcık)
//   Işık:   Hedef = One             (parlama, kıvılcım, şok dalgası) — az kullanılmalı
Shader "Cannon DeepSea/Effect Particle"
{
    Properties
    {
        _MainTex ("Doku", 2D) = "white" {}
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Karışım (10: Saydam, 1: Işık)", Float) = 10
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

        Blend One [_DstBlend]
        Cull Off
        ZWrite Off

        Pass
        {
            Name "Effect2D"
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float _DstBlend;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color;
                c.rgb *= c.a;
                return c;
            }
            ENDHLSL
        }
    }
}

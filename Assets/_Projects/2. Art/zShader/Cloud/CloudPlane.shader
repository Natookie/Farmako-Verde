Shader "Custom/CloudPlane"
{
    Properties
    {
        _CloudTex       ("Cloud Texture (RGB + A)", 2D) = "white" {}
        _Color          ("Tint", Color) = (1, 1, 1, 1)
        _ScrollDir      ("Scroll Direction (XY)", Vector) = (1, 0, 0, 0)
        _ScrollSpeed    ("Scroll Speed", Range(0, 1)) = 0.05
        _Tiling         ("Tiling", Range(0.1, 8)) = 1
        _AlphaThreshold ("Alpha Threshold", Range(0, 1)) = 0.3
        _AlphaSoftness  ("Alpha Softness", Range(0.01, 0.5)) = 0.1
        _Opacity        ("Opacity", Range(0, 1)) = 0.9
        _SunColor       ("Sun Lit Color", Color) = (1, 1, 1, 1)
        _ShadeColor     ("Shade Color", Color) = (0.4, 0.45, 0.6, 1)
    }

    SubShader
    {
        Tags
        {
            "Queue"          = "Transparent"
            "RenderType"     = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector"= "True"
        }

        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "CloudPlane"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_CloudTex); SAMPLER(sampler_CloudTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _CloudTex_ST;
                half4  _Color;
                float4 _ScrollDir;
                half   _ScrollSpeed;
                half   _Tiling;
                half   _AlphaThreshold;
                half   _AlphaSoftness;
                half   _Opacity;
                half4  _SunColor;
                half4  _ShadeColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionCS = TransformWorldToHClip(OUT.positionWS);
                OUT.uv = IN.uv * _Tiling + _ScrollDir.xy * (_Time.y * _ScrollSpeed);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_CloudTex, sampler_CloudTex, IN.uv);

                half alpha = smoothstep(_AlphaThreshold - _AlphaSoftness,
                                        _AlphaThreshold + _AlphaSoftness,
                                        tex.a);

                half3 col = tex.rgb * _Color.rgb;

                half3 shade = _ShadeColor.rgb;
                half3 lit = _SunColor.rgb;
                col = lerp(shade, col * lit, alpha);

                return half4(col, alpha * _Opacity);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
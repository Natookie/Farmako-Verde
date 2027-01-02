Shader "Custom/URP/CaveEntrance"
{
    Properties
    {
        [Header(Shape)]
        _OpeningRadius ("Opening Radius", Range(0.05, 0.5)) = 0.35
        _EdgeSoftness ("Edge Softness", Range(0.001, 0.2)) = 0.08
        _CenterY ("Center Y Override", Range(-0.5, 0.5)) = 0.0

        [Header(Tunnel Look)]
        _TunnelDepth ("Tunnel Depth", Range(0.1, 4)) = 1.5
        _Rings ("Ring Count", Range(0, 40)) = 12
        _RingContrast ("Ring Contrast", Range(0, 1)) = 0.5
        _WallColor ("Wall Color", Color) = (0.10, 0.10, 0.11, 1)
        _DeepColor ("Deep Color", Color) = (0.0, 0.0, 0.0, 1)

        [Header(Parallax)]
        _Parallax ("Parallax Strength", Range(0, 1)) = 0.35
        _ParallaxFollow ("Camera Follow", Range(0, 1)) = 0.6

        [Header(Texture)]
        _WallTex ("Wall Noise", 2D) = "gray" {}
        _TexScale ("Texture Scale", Float) = 2
        _TexPanSpeed ("Texture Pan Speed", Float) = 0.02

        [Header(Vignette)]
        _VignettePower ("Vignette Power", Range(0.5, 8)) = 2.5
        _VignetteStrength ("Vignette Strength", Range(0, 1)) = 0.9

        [Header(Mask)]
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "TransparentCutout"
            "Queue" = "AlphaTest"
        }

        Pass
        {
            Name "CaveEntrance"
            Tags { "LightMode" = "UniversalForward" }

            Cull Off
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_WallTex);
            SAMPLER(sampler_WallTex);

            CBUFFER_START(UnityPerMaterial)
                float _OpeningRadius;
                float _EdgeSoftness;
                float _CenterY;
                float _TunnelDepth;
                float _Rings;
                float _RingContrast;
                float4 _WallColor;
                float4 _DeepColor;
                float _Parallax;
                float _ParallaxFollow;
                float4 _WallTex_ST;
                float _TexScale;
                float _TexPanSpeed;
                float _VignettePower;
                float _VignetteStrength;
                float _Cutoff;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = input.uv;
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // UV centered at 0,0 -> range -0.5..0.5
                float2 uv = input.uv - 0.5;

                // Apply Y override so the circle can be pinned anywhere
                // vertically on the quad regardless of pivot.
                uv.y -= _CenterY;

                // Correct for quad aspect so circle stays circular
                float3 objScale = float3(
                    length(UNITY_MATRIX_M[0].xyz),
                    length(UNITY_MATRIX_M[1].xyz),
                    length(UNITY_MATRIX_M[2].xyz));
                float aspect = objScale.x / max(objScale.y, 0.0001);
                float2 c = uv * float2(aspect, 1.0);

                // Camera-based parallax offset (same as before)
                float3 camOS = TransformWorldToObject(_WorldSpaceCameraPos);
                float2 camOffset = camOS.xy * float2(1.0 / max(objScale.x, 0.0001),
                                                     1.0 / max(objScale.y, 0.0001));
                camOffset = clamp(camOffset, float2(-1, -1), float2(1, 1));
                float2 parallaxOffset = -camOffset * _Parallax * _ParallaxFollow;

                float2 centered = c + parallaxOffset;
                float dist = length(centered);

                // Entrance mask uses un-parallaxed, override-shifted UV
                // so the cutout is fixed on the quad.
                float mask = 1.0 - smoothstep(
                    _OpeningRadius - _EdgeSoftness,
                    _OpeningRadius,
                    length(c));
                clip(mask - _Cutoff);

                float r = saturate(dist / _OpeningRadius);
                float depth = 1.0 - r;

                float angle = atan2(centered.y, centered.x);
                float2 tubeUV = float2(angle / 6.2831853 + 0.5,
                                       depth * _TunnelDepth);

                tubeUV = tubeUV * _TexScale + _Time.y * _TexPanSpeed * float2(0.0, -1.0);
                float noise = SAMPLE_TEXTURE2D(_WallTex, sampler_WallTex, tubeUV).r;

                float rings = sin(depth * _Rings * 6.2831853) * 0.5 + 0.5;
                float ringShade = lerp(1.0, rings, _RingContrast);

                float3 col = lerp(_DeepColor.rgb, _WallColor.rgb, depth);
                col *= ringShade;
                col *= (0.6 + 0.8 * noise);

                float centerDark = pow(depth, _VignettePower);
                col *= lerp(1.0, centerDark, _VignetteStrength);

                float rim = smoothstep(_OpeningRadius * 0.75, _OpeningRadius, length(c));
                col *= lerp(1.0, 0.3, rim * _VignetteStrength);

                float fog = smoothstep(0.15, 1.0, depth);
                col *= 1.0 - fog * 0.85;

                col *= mask;

                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
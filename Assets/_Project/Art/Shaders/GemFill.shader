// Two Oddballs - gem that fills up from the bottom (engine gauge 0..1).
// _Fill: 0 = empty dark glass, 1 = full glowing gem (pulses when full).
// The level is measured in WORLD height between _FillBottom and _FillTop, which GemEngineView
// sets from Renderer.bounds, so it works regardless of the model's import rotation.
Shader "TwoOddballs/GemFill"
{
    Properties
    {
        _Fill ("Fill", Range(0, 1)) = 0.5
        _FillBottom ("Fill Bottom (world Y)", Float) = 0
        _FillTop ("Fill Top (world Y)", Float) = 1

        [HDR] _FillColor ("Fill Color", Color) = (1.0, 0.6, 0.42, 1)
        _DeepColor ("Deep Color (bottom tint)", Color) = (0.75, 0.30, 0.45, 1)
        _Emission ("Fill Emission", Range(0, 4)) = 1.2
        _EmptyColor ("Empty Glass Color", Color) = (0.13, 0.11, 0.24, 1)
        _RimColor ("Empty Rim Color", Color) = (0.55, 0.45, 0.85, 1)

        _SurfaceWidth ("Surface Line Width", Range(0.001, 0.2)) = 0.04
        _SurfaceGlow ("Surface Line Glow", Range(0, 4)) = 1.5
        _WaveAmp ("Wave Amplitude", Range(0, 0.1)) = 0.025
        _WaveFreq ("Wave Frequency", Float) = 9
        _WaveSpeed ("Wave Speed", Float) = 2.5
        _ShimmerSpeed ("Shimmer Speed", Float) = 2
        _PulseSpeed ("Full Pulse Speed", Float) = 3
        _FullGlow ("Full Pulse Glow", Range(0, 3)) = 0.8
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ForwardUnlitFill"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Fill, _FillBottom, _FillTop;
                half4 _FillColor, _DeepColor, _EmptyColor, _RimColor;
                half _Emission, _SurfaceWidth, _SurfaceGlow, _WaveAmp;
                float _WaveFreq, _WaveSpeed, _ShimmerSpeed, _PulseSpeed;
                half _FullGlow;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
            };

            Varyings vert (Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 viewDir = normalize(_WorldSpaceCameraPos - i.positionWS);
                Light mainLight = GetMainLight();
                half lambert = saturate(dot(n, mainLight.direction)) * 0.55 + 0.45;   // soft, cartoony
                half fresnel = pow(1.0 - saturate(dot(n, viewDir)), 3.0);

                float h = saturate((i.positionWS.y - _FillBottom) / max(_FillTop - _FillBottom, 1e-4));
                float slosh = saturate(_Fill * (1.0 - _Fill) * 4.0);                       // no wave at 0% / 100%
                float wave = sin(i.positionWS.x * _WaveFreq + _Time.y * _WaveSpeed)
                           * cos(i.positionWS.z * _WaveFreq * 0.7 + _Time.y * _WaveSpeed * 0.8) * _WaveAmp * slosh;
                float level = lerp(-0.02, 1.02, _Fill) + wave;
                float filled = step(h, level);

                // filled part: deep -> bright gradient, gentle upward shimmer
                half3 fillCol = lerp(_DeepColor.rgb, _FillColor.rgb, saturate(h / max(level, 1e-3)));
                fillCol *= 0.9 + 0.1 * sin(h * 25.0 - _Time.y * _ShimmerSpeed);
                fillCol = fillCol * lambert + _FillColor.rgb * _Emission * 0.5;

                // empty part: dark glass with a rim
                half3 emptyCol = _EmptyColor.rgb * lambert + _RimColor.rgb * fresnel * 0.8;

                half3 col = lerp(emptyCol, fillCol, filled);

                // bright line at the liquid surface
                half surface = (1.0 - smoothstep(0.0, _SurfaceWidth, abs(h - level)))
                             * step(0.001, _Fill) * step(_Fill, 0.999);
                col += _FillColor.rgb * surface * _SurfaceGlow;

                // full: slow pulse
                half full = step(0.999, _Fill) * (0.5 + 0.5 * sin(_Time.y * _PulseSpeed));
                col += _FillColor.rgb * full * _FullGlow;

                return half4(col, 1.0);
            }
            ENDHLSL
        }

        // depth for URP depth prepass / SSAO (no shadows needed for a glowing gem)
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Fill, _FillBottom, _FillTop;
                half4 _FillColor, _DeepColor, _EmptyColor, _RimColor;
                half _Emission, _SurfaceWidth, _SurfaceGlow, _WaveAmp;
                float _WaveFreq, _WaveSpeed, _ShimmerSpeed, _PulseSpeed;
                half _FullGlow;
            CBUFFER_END

            float4 vert (float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half frag () : SV_Target { return 0; }
            ENDHLSL
        }
    }
    Fallback Off
}

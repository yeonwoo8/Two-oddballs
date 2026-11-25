// 파스텔 우주 스카이박스: 위·수평선·아래 그라데이션 + 성운(3D 값 노이즈 fbm) + 해시 별.
// 행성마다 머티리얼만 바꿔 다른 하늘을 만든다. 텍스처 없음.
Shader "TwoOddballs/SpaceSkybox"
{
    Properties
    {
        _TopColor ("Top", Color) = (0.08, 0.06, 0.20, 1)
        _HorizonColor ("Horizon", Color) = (0.32, 0.22, 0.48, 1)
        _BottomColor ("Bottom", Color) = (0.05, 0.04, 0.12, 1)
        _HorizonSharpness ("Horizon Sharpness", Range(0.5, 8)) = 2.5

        _NebulaColorA ("Nebula A", Color) = (0.95, 0.55, 0.85, 1)
        _NebulaColorB ("Nebula B", Color) = (0.45, 0.75, 1.0, 1)
        _NebulaScale ("Nebula Scale", Range(0.5, 8)) = 2.2
        _NebulaStrength ("Nebula Strength", Range(0, 1)) = 0.45

        _StarDensity ("Star Density", Range(20, 400)) = 160
        _StarChance ("Star Chance", Range(0, 0.3)) = 0.08
        _StarSize ("Star Size", Range(0.02, 0.4)) = 0.12
        _StarBrightness ("Star Brightness", Range(0, 4)) = 1.6
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor, _HorizonColor, _BottomColor;
                half _HorizonSharpness;
                half4 _NebulaColorA, _NebulaColorB;
                half _NebulaScale, _NebulaStrength;
                half _StarDensity, _StarChance, _StarSize, _StarBrightness;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.dir = input.positionOS.xyz;
                return o;
            }

            float Hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float3 Hash33(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            float ValueNoise(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float n000 = Hash31(i);
                float n100 = Hash31(i + float3(1, 0, 0));
                float n010 = Hash31(i + float3(0, 1, 0));
                float n110 = Hash31(i + float3(1, 1, 0));
                float n001 = Hash31(i + float3(0, 0, 1));
                float n101 = Hash31(i + float3(1, 0, 1));
                float n011 = Hash31(i + float3(0, 1, 1));
                float n111 = Hash31(i + float3(1, 1, 1));

                return lerp(
                    lerp(lerp(n000, n100, f.x), lerp(n010, n110, f.x), f.y),
                    lerp(lerp(n001, n101, f.x), lerp(n011, n111, f.x), f.y), f.z);
            }

            float Fbm(float3 p)
            {
                float sum = 0.0;
                float amp = 0.5;
                [unroll] for (int i = 0; i < 4; i++)
                {
                    sum += ValueNoise(p) * amp;
                    p *= 2.03;
                    amp *= 0.5;
                }
                return sum;
            }

            float Stars(float3 dir)
            {
                float3 p = dir * _StarDensity;
                float3 cell = floor(p);
                float3 local = frac(p);

                float exists = step(1.0 - _StarChance, Hash31(cell + 17.0));
                float3 center = 0.2 + 0.6 * Hash33(cell);
                float d = length(local - center);
                float twinkleSize = _StarSize * (0.5 + Hash31(cell + 5.0));
                return exists * smoothstep(twinkleSize, 0.0, d);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 dir = normalize(input.dir);

                // 수평선 기준 그라데이션
                float up = saturate(dir.y);
                float down = saturate(-dir.y);
                half3 col = lerp(_HorizonColor.rgb, _TopColor.rgb, pow(up, 1.0 / _HorizonSharpness));
                col = lerp(col, _BottomColor.rgb, pow(down, 1.0 / _HorizonSharpness));

                // 성운: 두 색을 노이즈로 섞고, 또 다른 노이즈로 구름 모양을 만든다
                float n1 = Fbm(dir * _NebulaScale);
                float n2 = Fbm(dir * _NebulaScale * 1.7 + 11.3);
                float cloud = smoothstep(0.45, 0.8, n1);
                half3 nebula = lerp(_NebulaColorA.rgb, _NebulaColorB.rgb, n2);
                col += nebula * cloud * _NebulaStrength;

                col += Stars(dir) * _StarBrightness;
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}

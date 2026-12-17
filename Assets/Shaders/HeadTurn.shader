// 고개를 홱 돌릴 때의 화면. 화면보다 넓게 찍은 그림을 가로로 늘이고, 굵기가 다른 가로줄을 얹는다.
// 줄마다 늘어나는 길이와 밝기가 달라서 풍경이 촤르륵 지나가는 것처럼 보인다.
Shader "Merge Drop/Head Turn"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Wide View", 2D) = "black" {}
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            #pragma vertex Vert
            #pragma fragment Frag

            #define SAMPLES 32

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float _Padding;   // 화면 양옆으로 더 찍은 너비. 화면 너비가 1
                float _Aspect;
                float _Blur;      // 늘어나는 길이. 화면 너비가 1
                float _Streak;    // 가로줄의 세기
                float _Roll;      // 고개 기울기(라디안)
                float _Dip;       // 고개가 내려가는 정도. 화면 높이가 1
                float _Seed;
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
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = input.uv;
                return o;
            }

            float RowNoise(float row)
            {
                return frac(sin(row * 127.1 + _Seed * 0.37) * 43758.5);
            }

            float PixelNoise(float2 pixel)
            {
                return frac(sin(dot(pixel, float2(12.9898, 78.233))) * 43758.5);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // 기울이고 내린 만큼 조금 당겨 찍어 화면 가장자리가 비지 않게 한다.
                float2 view = input.uv - 0.5;
                view.x *= _Aspect;
                float s, c;
                sincos(_Roll, s, c);
                view = float2(view.x * c - view.y * s, view.x * s + view.y * c);
                view /= 1.0 + abs(_Roll) * 1.4 + _Dip * 2.0;
                view.x /= _Aspect;
                view.y += _Dip;
                float2 uv = view + 0.5;

                float y = uv.y * 900.0;
                float thin = RowNoise(floor(y / 2.0));
                float middle = RowNoise(floor(y / 7.0) + 90.0);
                float thick = RowNoise(floor(y / 23.0) + 400.0);
                float row = thin * 0.45 + middle * 0.35 + thick * 0.2;

                float amount = saturate(_Blur * 2.2);
                float stretch = _Blur * lerp(1.0, 0.35 + 1.7 * row, saturate(_Streak));
                float shift = (middle - 0.5) * _Blur * 0.55 * _Streak;
                float jitter = PixelNoise(input.positionCS.xy) / SAMPLES;

                float3 sum = 0.0;
                float3 brightest = 0.0;
                for (int i = 0; i < SAMPLES; i++)
                {
                    float x = uv.x + shift + ((float)i / SAMPLES + jitter - 0.5) * stretch;
                    float2 wide = float2((x + _Padding) / (1.0 + 2.0 * _Padding), uv.y);
                    float3 color = LinearToSRGB(SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, wide, 0).rgb);
                    sum += color;
                    brightest = max(brightest, color);
                }

                // 몇몇 줄은 지나간 불빛을 끌고 간다.
                float drag = 0.32 * amount * smoothstep(0.35, 0.95, row) * min(_Streak, 1.5);
                float3 result = lerp(sum / SAMPLES, brightest, drag);
                result *= 1.0 + amount * _Streak * (row - 0.5) * 1.5;
                result += amount * _Streak * step(0.93, thin) * 0.1 * (0.4 + middle);

                float2 edge = input.uv - 0.5;
                result *= 1.0 - dot(edge, edge) * amount * 0.7;
                return half4(SRGBToLinear(saturate(result)), 1.0);
            }
            ENDHLSL
        }
    }
}

// 스프라이트가 불씨 테두리를 남기며 타서 사라진다. 색의 투명도를 "아직 타지 않은 정도"로 읽는다(1이면 그대로, 0이면 다 탐).
Shader "Merge Drop/Sprite Burn"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "black" {}
        [NoScaleOffset] _NormalMap ("Normal Map", 2D) = "bump" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags {"Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex UnlitVertex
            #pragma fragment UnlitFragment

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
                float2 lampPosition : TEXCOORD4;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"
            #include "LampLight.hlsl"

            TEXTURE2D(_NormalMap);
            SAMPLER(sampler_NormalMap);

            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY SKINNED_SPRITE

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END

            Varyings UnlitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                o.lampPosition = TransformObjectToWorld(input.positionOS).xy;
                return o;
            }

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 t = frac(p);
                t = t * t * (3.0 - 2.0 * t);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), t.x),
                    lerp(Hash(cell + float2(0, 1)), Hash(cell + float2(1, 1)), t.x), t.y);
            }

            half4 UnlitFragment(Varyings input) : SV_Target
            {
                half4 image = CommonUnlitFragment(input, half4(input.color.rgb, 1));

                // 타기 전의 모습은 무구와 똑같이 가로등 빛을 받는다. 불씨는 스스로 빛나므로 그 뒤에 더한다.
                half3 normal = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, input.uv));
                image.rgb *= LampLighting(input.lampPosition, LampNormalToWorld(normal, input.uv, input.lampPosition));

                // 얼룩덜룩하게, 아래쪽부터 먼저 탄다. heat가 0보다 작으면 이미 탄 곳이다.
                float order = Noise(input.uv * 5.0) * 0.5 + Noise(input.uv * 13.0) * 0.25 + input.uv.y * 0.25;
                float heat = order - lerp(1.0, -0.25, input.color.a);

                // 타들어 가는 경계는 밝은 불씨, 그 바로 안쪽은 검게 그을린다.
                half ember = 1.0 - smoothstep(0.0, 0.09, heat);
                half scorch = 1.0 - smoothstep(0.05, 0.25, heat);
                half3 fire = lerp(half3(0.9, 0.06, 0.0), half3(1.0, 0.5, 0.08), ember);

                image.rgb = lerp(image.rgb, image.rgb * 0.08, scorch);
                image.rgb = lerp(image.rgb, fire, ember);
                image.a *= smoothstep(0.0, 0.02, heat);
                return image;
            }
            ENDHLSL
        }
    }
}

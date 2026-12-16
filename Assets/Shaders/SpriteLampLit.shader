// 가로등 빛을 받는 스프라이트. 무구와 통에 쓴다. 그림에 연결된 노멀맵(_NormalMap)으로 표면의 방향을 읽는다.
Shader "Merge Drop/Sprite Lamp Lit"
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

            half4 UnlitFragment(Varyings input) : SV_Target
            {
                half4 image = CommonUnlitFragment(input, input.color);
                half3 normal = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, input.uv));
                image.rgb *= LampLighting(input.lampPosition, LampNormalToWorld(normal, input.uv, input.lampPosition));
                return image;
            }
            ENDHLSL
        }
    }
}

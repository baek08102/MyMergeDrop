using UnityEngine;

namespace MergeDrop
{
    /// <summary>
    /// 등 뒤의 촛불이 트렁크 안을 비추게 한다. 무구와 통은 Assets/Shaders/LampLight.hlsl이 이 빛으로 명암을 내고,
    /// 트렁크 배경은 같은 밝기로 어두워진다.
    /// </summary>
    public class CandleLight : MonoBehaviour
    {
        // 셰이더에 있는 빛의 수. LampLight.hlsl의 MAX_LAMPS와 같아야 한다.
        const int MaxLights = 12;

        // 통 가운데에서 본 촛불의 자리. z가 음수면 플레이어 쪽이다. 어깨 너머에서 비스듬히 들어온다.
        static readonly Vector3 Place = new Vector3(-4.5f, 4.5f, -5f);

        // 켜져 있을 때 그늘에 남는 빛. 꺼졌을 때의 최소 밝기에 대한 비율이다.
        const float LitShade = 0.45f;

        // 빛이 흔들릴 때 자리가 움직이는 거리. 명암도 함께 일렁인다.
        const float Sway = 0.5f;

        // 촛불이 환할 때 트렁크 그림의 밝기. 1이면 그림 원래 밝기다. 그림이 밤 풍경이라 어두워서 올려 준다.
        const float TrunkBrightness = 1.9f;

        static readonly Color LightColor = new Color(1f, 0.84f, 0.62f);

        static readonly int LightsId = Shader.PropertyToID("_LampLights");
        static readonly int ColorId = Shader.PropertyToID("_LampLightColor");
        static readonly int ParamsId = Shader.PropertyToID("_LampLightParams");

        readonly Vector4[] lights = new Vector4[MaxLights];

        GameConfig config;
        Candle candle;
        SpriteRenderer trunk;
        Vector2 center;

        /// <param name="boxCenter">이 자리에서 빛의 세기를 1로 맞춘다</param>
        public void Init(GameConfig gameConfig, Candle source, SpriteRenderer trunkBackground, Vector2 boxCenter)
        {
            config = gameConfig;
            candle = source;
            trunk = trunkBackground;
            center = boxCenter;
        }

        // 촛불이 Update에서 밝기를 정한 뒤에 받아 쓴다.
        void LateUpdate()
        {
            float sway = (Mathf.PerlinNoise(Time.time * 2.5f, 1.7f) - 0.5f) * Sway;
            Vector3 place = (Vector3)center + Place + new Vector3(sway, sway, 0f);
            lights[0] = place;
            lights[0].w = Place.sqrMagnitude * candle.Brightness * config.CandleLightStrength;

            float dark = Mathf.GammaToLinearSpace(config.CandleDarkBrightness);
            float minLight = dark * Mathf.Lerp(1f, LitShade, candle.Brightness);
            Shader.SetGlobalVectorArray(LightsId, lights);
            Shader.SetGlobalVector(ColorId, LightColor.linear);
            Shader.SetGlobalVector(ParamsId, new Vector4(1f, config.LampFrontPull, minLight, config.CandleContrast));

            float shown = Mathf.Lerp(config.CandleDarkBrightness * 0.5f, TrunkBrightness, candle.Brightness);
            trunk.color = new Color(shown, shown, shown);
        }

        // 플레이가 끝나면 에디터에서 그림이 원래 밝기로 보이게 돌려놓는다.
        void OnDisable() => Shader.SetGlobalVector(ParamsId, Vector4.zero);
    }
}

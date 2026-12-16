using UnityEngine;

namespace MergeDrop
{
    /// <summary>
    /// 가로등의 자리와 지금 밝기를 셰이더에 넘겨, 무구와 통이 도로 위의 거리만큼 빛을 받게 한다.
    /// 빛을 더하는 계산은 Assets/Shaders/LampLight.hlsl에 있다.
    /// </summary>
    public class LampLight : MonoBehaviour
    {
        const int MaxLights = 12;

        // 배경 그림(Tools/road-background.html)의 도로 치수. 화면 바로 앞(깊이 1)의 픽셀을 단위로 잰다.
        const float EyeHeight = 800f;
        const float LampHeight = 1230f;
        const float LampSide = 690f;

        // 그림에는 앞뒤 거리가 없으므로 화면 좌우로 90도를 본다고 정했다. 화면 너비의 절반과 같다.
        const float ViewDepth = 960f;

        // 가로등이 켜져 있을 때 그늘에 남는 빛. 모두 꺼졌을 때의 최소 밝기에 대한 비율이다.
        const float LitShade = 0.15f;

        static readonly int LightsId = Shader.PropertyToID("_LampLights");
        static readonly int ColorId = Shader.PropertyToID("_LampLightColor");
        static readonly int ParamsId = Shader.PropertyToID("_LampLightParams");

        readonly Vector4[] places = new Vector4[MaxLights];
        readonly Vector4[] lights = new Vector4[MaxLights];

        GameConfig config;
        StreetLamps lamps;
        int lightCount;
        float normalizer;

        /// <param name="boxDepth">통이 서 있는 도로 위 깊이</param>
        /// <param name="floorY">통이 선 바닥의 높이</param>
        /// <param name="roadDrop">길 끝에서 화면 바로 앞까지 도로가 내려오는 높이</param>
        /// <param name="boxCenter">이 자리에서 모든 빛을 더한 세기를 1로 맞춘다</param>
        public void Init(GameConfig gameConfig, StreetLamps streetLamps, float boxDepth, float floorY, float roadDrop,
            Vector2 boxCenter)
        {
            config = gameConfig;
            lamps = streetLamps;

            // 통이 있는 깊이에서 도로 단위 1이 차지하는 월드 길이.
            float unit = boxDepth * roadDrop / EyeHeight;

            lightCount = Mathf.Min(lamps.Count * 2, MaxLights);
            float total = 0f;
            for (int i = 0; i < lightCount; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float behind = ViewDepth * (1f / lamps.DepthOf(NumberOf(i)) - 1f / boxDepth);
                var place = new Vector3(side * LampSide * unit, floorY + LampHeight * unit, behind * unit);
                places[i] = place;
                total += 1f / (place - (Vector3)boxCenter).sqrMagnitude;
            }
            normalizer = total > 0f ? 1f / total : 0f;
        }

        // 가로등 한 쌍이 빛 두 개(왼쪽, 오른쪽)다.
        static int NumberOf(int lightIndex) => lightIndex / 2 + 1;

        // 가로등이 Update에서 밝기를 정한 뒤에 받아 쓰므로, 깜빡임이 같은 프레임에 나타난다.
        void LateUpdate()
        {
            for (int i = 0; i < lightCount; i++)
            {
                lights[i] = places[i];
                lights[i].w = lamps.BrightnessOf(NumberOf(i)) * normalizer * config.LampLightStrength;
            }

            // 최소 밝기는 눈에 보이는 밝기로 정하므로, 빛의 양으로 바꿔 넘긴다.
            float minLight = Mathf.GammaToLinearSpace(config.LampMinBrightness);
            // 불이 켜져 있으면 그늘을 더 어둡게 해 명암을 살리고, 모두 꺼지면 무구를 구분할 수 있게 되돌린다.
            minLight *= Mathf.Lerp(1f, LitShade, lamps.MaxBrightness);
            Shader.SetGlobalVectorArray(LightsId, lights);
            Shader.SetGlobalVector(ColorId, StreetLamps.LightColor.linear);
            Shader.SetGlobalVector(ParamsId, new Vector4(lightCount, config.LampFrontPull, minLight, config.LampContrast));
        }

        // 플레이가 끝나면 에디터에서 그림이 원래 밝기로 보이게 돌려놓는다.
        void OnDisable() => Shader.SetGlobalVector(ParamsId, Vector4.zero);
    }
}

using System;
using UnityEngine;

namespace MergeDrop
{
    /// <summary>
    /// 등 뒤의 길 끝에서 도로를 따라 터벅터벅 걸어오는 귀신. 남은 거리를 계산하고, 거리에 맞는 자리와 크기로 그린다.
    /// 가로등과 촛불, 라이터의 빛을 받고, 불이 모두 꺼지면 보이지 않는다.
    /// </summary>
    public class Ghost : MonoBehaviour
    {
        // 배경(-20)보다 앞, 통 안쪽(-5)보다 뒤에 그린다.
        const int SortingOrder = -10;

        // 도로 위 깊이. 1이 화면 바로 앞이고, 작을수록 멀다.
        const float FarDepth = 0.067f;
        const float NearDepth = 1f;

        // 깊이 1에서의 키. 화면 높이가 1이다. 멀 때는 사람만 하고, 다가올수록 비정상적으로 커진다.
        const float FarHeight = 0.54f;
        const float NearHeight = 1.02f;

        // 촛불이 비추기 시작하는 깊이와, 다 비추는 깊이.
        const float CandleFarDepth = 0.25f;
        const float CandleNearDepth = 0.8f;

        // 라이터가 비추기 시작하는 깊이와, 다 비추는 깊이. 가까이 온 귀신만 어렴풋이 보인다.
        const float LighterFarDepth = 0.4f;
        const float LighterNearDepth = 0.95f;
        const float LighterStrength = 0.5f;

        // 걸음. 한 걸음 중 앞부분에만 나아가고 나머지는 발을 디딘 채 멈춘다. 높이는 키에 대한 비율이다.
        const float MovePart = 0.65f;
        const float StepLift = 0.035f;
        const float LandingDip = 0.012f;
        const float SwayAngle = 0.3f;

        // 가로등 빛을 못 받을 때의 밝기. 코앞에서는 어두워도 형체는 보이게 조금 올린다.
        const float FarAmbient = 0.02f;
        const float NearAmbient = 0.2f;

        // 가장 밝은 가로등이 이보다 어두우면 흐려지고, 모두 꺼지면 사라진다.
        const float VisibleBrightness = 0.3f;

        GameConfig config;
        StageManager stage;
        Candle candle;
        Lighter lighter;
        SpriteRenderer figure;
        float shownDistance;
        float? apparentDistance;
        float standLift;
        float standSway;
        bool isHidden;

        /// <summary>남은 거리. 1이면 가장 멀고 0이면 도착.</summary>
        public float Distance { get; private set; }

        public bool HasArrived => Distance <= 0f;

        /// <summary>길에서 사라진 것처럼 숨긴다. 남은 거리와 발소리는 그대로다.</summary>
        public bool IsHidden
        {
            get => isHidden;
            set
            {
                isHidden = value;
                figure.enabled = !value;
            }
        }

        /// <summary>걸어오다 발을 디딘 순간.</summary>
        public event Action Stepped;

        /// <summary>지금 서 있는 도로 위 깊이. 1이 화면 바로 앞이고, 작을수록 멀다.</summary>
        public float Depth => Mathf.Lerp(NearDepth, FarDepth, shownDistance);

        // 그림을 그리는 자리. 보통은 실제 자리와 같다.
        float DrawnDistance => apparentDistance ?? shownDistance;
        float DrawnDepth => Mathf.Lerp(NearDepth, FarDepth, DrawnDistance);

        /// <summary>도로 위 depth 깊이에 올 때의 남은 거리.</summary>
        public static float DistanceAt(float depth) => Mathf.InverseLerp(NearDepth, FarDepth, depth);

        public void Init(GameConfig gameConfig, StageManager stageManager, Candle roadCandle, Lighter handLighter)
        {
            config = gameConfig;
            candle = roadCandle;
            lighter = handLighter;
            stage = stageManager;

            figure = gameObject.AddComponent<SpriteRenderer>();
            figure.sortingOrder = SortingOrder;

            ResetDistance();
        }

        public void ResetDistance() => SetDistance(1f);

        public void Approach(float deltaTime)
        {
            int landed = LandedSteps();
            SetDistance(Distance - deltaTime / config.GhostArriveTime);
            if (LandedSteps() > landed)
                Stepped?.Invoke();
        }

        /// <summary>걷지 않고 amount만큼 한 번에 다가온다.</summary>
        public void Leap(float amount) => SetDistance(Distance - amount);

        /// <summary>amount만큼 뒤로 물러난다. 처음 자리보다 멀리 가지는 않는다.</summary>
        public void Retreat(float amount) => SetDistance(Distance + amount);

        public void SetDistance(float distance)
        {
            Distance = Mathf.Clamp01(distance);

            // 남은 거리는 일정하게 줄지만, 보이는 자리는 한 걸음씩 끊어서 옮긴다.
            float stepCount = StepCount;
            float walked = (1f - Distance) * stepCount;
            int step = Mathf.FloorToInt(walked);
            float phase = walked - step;
            float move = Mathf.Clamp01(phase / MovePart);
            shownDistance = 1f - (step + Mathf.SmoothStep(0f, 1f, move)) / stepCount;

            // 내딛는 동안 몸이 들렸다가, 발을 디디면 무게가 실려 살짝 내려앉는다.
            float lift = move < 1f
                ? StepLift * Mathf.Sin(move * Mathf.PI)
                : -LandingDip * Mathf.Sin((phase - MovePart) / (1f - MovePart) * Mathf.PI);

            // 왼발, 오른발을 번갈아 디디며 그쪽으로 기운다.
            float side = step % 2 == 0 ? 1f : -1f;
            float sway = SwayAngle * Mathf.SmoothStep(-side, side, move);

            ShowWalkFrame(step, move);
            Stand(lift, sway);
        }

        /// <summary>남은 거리는 그대로 두고 도로 위 depth 깊이에 서 있는 것처럼 보이게 한다. 실제보다 멀어 보이지는 않는다.</summary>
        public void AppearAt(float depth)
        {
            apparentDistance = Mathf.Min(shownDistance, DistanceAt(depth));
            Stand(standLift, standSway);
        }

        /// <summary>다시 실제 자리에 보이게 한다.</summary>
        public void AppearAtPlace()
        {
            apparentDistance = null;
            Stand(standLift, standSway);
        }

        // 도착할 때까지 걷는 걸음 수.
        float StepCount => Mathf.Max(1f, Mathf.Round(config.GhostArriveTime / config.GhostStepTime));

        // 지금까지 발을 디딘 횟수. 내딛는 움직임이 끝난 순간 하나 늘어난다.
        int LandedSteps() => Mathf.FloorToInt((1f - Distance) * StepCount + 1f - MovePart);

        // 그림은 높이 1, 기준점은 발끝이다. 발은 도로를 딛고, 가까워지면 통 뒤로 가려진다.
        void Stand(float lift, float sway)
        {
            standLift = lift;
            standSway = sway;
            float height = DrawnDepth * Mathf.Lerp(NearHeight, FarHeight, DrawnDistance) * stage.ViewHeight;
            transform.localScale = new Vector3(height, height, 1f);
            transform.SetPositionAndRotation(
                new Vector3(stage.RoadX, stage.RoadY(DrawnDepth) + lift * height, 0f),
                Quaternion.Euler(0f, 0f, sway));
        }

        // 한 걸음 동안 절반의 그림을 차례로 보여 주고, 발을 디딘 마지막 그림에서 멈춘다.
        void ShowWalkFrame(int step, float move)
        {
            var frames = config.GhostWalkFrames;
            int perStep = frames.Length / 2;
            if (perStep == 0)
                return;

            int frame = Mathf.Min((int)(move * perStep), perStep - 1);
            figure.sprite = frames[step % 2 * perStep + frame];
        }

        // 가로등과 촛불, 라이터가 Update에서 밝기를 정한 뒤에 받아 쓴다.
        void LateUpdate()
        {
            float lampsOn = stage.Lamps.MaxBrightness;
            float ambient = Mathf.Lerp(NearAmbient, FarAmbient, DrawnDistance) * lampsOn;
            float fireLight = Mathf.Max(
                candle.Brightness * Nearness(CandleFarDepth, CandleNearDepth),
                lighter.Brightness * LighterStrength * Nearness(LighterFarDepth, LighterNearDepth));
            float light = Mathf.Max(ambient, stage.Lamps.LightAt(DrawnDepth), fireLight);

            var color = StreetLamps.LightColor.linear * light;
            color = color.gamma;

            // 검게만 칠하면 밤하늘 앞에 윤곽이 남으므로, 불이 모두 꺼지면 투명하게 한다.
            color.a = Mathf.SmoothStep(0f, 1f, Mathf.Max(lampsOn, fireLight) / VisibleBrightness);
            figure.color = color;
        }

        // far 깊이에서 0, near 깊이에서 1.
        float Nearness(float far, float near) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(far, near, DrawnDepth));
    }
}

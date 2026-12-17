using System;
using UnityEngine;

namespace MergeDrop
{
    /// <summary>
    /// 등 뒤의 길 끝에서 다가오는 귀신. 남은 거리를 계산하고, 거리에 맞는 정지 그림을 거리에 맞는 자리와 크기로 그린다.
    /// 걷는 모습은 보여 주지 않는다. 보고 있는 동안은 그 자리에 가만히 서 있고, 다시 돌아볼 때마다 더 가까이 서 있다.
    /// 밝은 촛불 아래에서 쳐다보면 움찔하며 한 걸음씩 뒷걸음질한다.
    /// 멀리서는 뒷모습, 중간에서는 정면 전신, 코앞에서는 초 옆으로 비켜선 얼굴이다.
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

        // 코앞의 얼굴. 길 화면의 높이가 1이고 가운데가 0이다. 초(왼쪽 아래)를 비켜 오른쪽에 서서 눈과 입이 가리지 않는다.
        static readonly Vector2 FacePlace = new Vector2(0.2f, 0.04f);
        const float FaceHeight = 0.86f;

        // 코앞의 얼굴은 어두워도 이만큼은 보인다.
        const float FaceAmbient = 0.55f;

        // 촛불이 비추기 시작하는 깊이와, 다 비추는 깊이.
        const float CandleFarDepth = 0.25f;
        const float CandleNearDepth = 0.8f;

        // 라이터가 비추기 시작하는 깊이와, 다 비추는 깊이. 가까이 온 귀신만 어렴풋이 보인다.
        const float LighterFarDepth = 0.4f;
        const float LighterNearDepth = 0.95f;
        const float LighterStrength = 0.5f;

        // 돌아볼 때마다 바뀌는 서 있는 자리와 몸의 기울기. 자리는 도로 가운데에서 오른쪽(가드레일 쪽)으로 비켜 선 정도로,
        // 깊이 1에서 화면 높이에 대한 비율이고 멀수록 가운데로 모인다. 기울기는 발끝을 축으로 한 각도(도)다.
        static readonly (float side, float tilt)[] Stances =
        {
            (0.3f, -4f),
            (0.16f, 3f),
            (0.34f, -7f),
            (0.08f, 5f),
        };

        // 발소리를 내는 걸음. 한 걸음 중 이 비율이 지나면 발을 디딘다.
        const float MovePart = 0.65f;

        // 가로등 빛을 못 받을 때의 밝기. 코앞에서는 어두워도 형체는 보이게 조금 올린다.
        const float FarAmbient = 0.02f;
        const float NearAmbient = 0.2f;

        // 가장 밝은 가로등이 이보다 어두우면 흐려지고, 모두 꺼지면 사라진다.
        const float VisibleBrightness = 0.3f;

        // 뒷걸음질할 때 움찔하는 시간, 어두워지는 정도, 옆으로 떨리는 폭(화면 높이 비율).
        const float FlinchTime = 0.18f;
        const float FlinchDim = 0.45f;
        const float FlinchShake = 0.006f;

        GameConfig config;
        StageManager stage;
        Candle candle;
        Lighter lighter;
        SpriteRenderer figure;
        float shownDistance;
        float? apparentDistance;
        int poseIndex;
        bool isHidden;
        bool isWatched;
        float pushTimer;
        float flinchLeft;
        Vector3 drawnPosition;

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

        /// <summary>
        /// 길이 보이는지. 보이는 동안은 다가와도 그림은 그 자리에 멈춰 있고,
        /// 안 보이게 되면 실제 자리로 옮겨 둔다.
        /// </summary>
        public bool IsWatched
        {
            get => isWatched;
            set
            {
                isWatched = value;
                if (!value)
                    MoveToPlace();
            }
        }

        /// <summary>코앞까지 와서 얼굴이 보이는 거리인지.</summary>
        public bool IsFaceShown => DrawnDistance <= config.GhostFaceDistance;

        /// <summary>다가오다 발을 디딘 순간. 모습은 안 보여도 발소리는 난다.</summary>
        public event Action Stepped;

        /// <summary>쳐다보는 눈길에 밀려 한 걸음 뒷걸음질한 순간.</summary>
        public event Action SteppedBack;

        /// <summary>지금 서 있는 것으로 보이는 도로 위 깊이. 1이 화면 바로 앞이고, 작을수록 멀다.</summary>
        public float Depth => Mathf.Lerp(NearDepth, FarDepth, shownDistance);

        // 그림을 그리는 자리. 보통은 보이는 자리와 같다.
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

        public void ResetDistance()
        {
            SetDistance(1f);
            MoveToPlace();
        }

        public void Approach(float deltaTime)
        {
            int landed = LandedSteps();
            SetDistance(Distance - deltaTime / config.GhostArriveTime);
            if (LandedSteps() > landed)
                Stepped?.Invoke();
        }

        /// <summary>단번에 amount만큼 다가온다.</summary>
        public void Leap(float amount) => SetDistance(Distance - amount);

        /// <summary>
        /// 쳐다보는 눈길에 amount만큼 밀려난다. 처음 자리보다 멀리 가지는 않는다.
        /// 보고 있어도 그림이 걸음 간격마다 새 자리로 물러나며 움찔한다.
        /// </summary>
        public void Push(float amount)
        {
            SetDistance(Distance + amount);
            pushTimer += Time.deltaTime;
            if (pushTimer < config.GhostPushStep)
                return;

            pushTimer = 0f;
            if (Distance <= shownDistance)
                return;

            shownDistance = Distance;
            flinchLeft = FlinchTime;
            Draw();
            SteppedBack?.Invoke();
        }

        /// <summary>보고 있어도 그림을 지금 실제 자리로 옮긴다.</summary>
        public void ShowAtPlace() => MoveToPlace();

        public void SetDistance(float distance)
        {
            Distance = Mathf.Clamp01(distance);
            if (!isWatched)
                MoveToPlace();
        }

        /// <summary>남은 거리는 그대로 두고 도로 위 depth 깊이에 서 있는 것처럼 보이게 한다. 실제보다 멀어 보이지는 않는다.</summary>
        public void AppearAt(float depth)
        {
            apparentDistance = Mathf.Min(shownDistance, DistanceAt(depth));
            Draw();
        }

        /// <summary>다시 실제 자리에 보이게 한다.</summary>
        public void AppearAtPlace()
        {
            apparentDistance = null;
            Draw();
        }

        void MoveToPlace()
        {
            // 안 보는 사이에 다가오며 자세도 바꾼다.
            if (Distance < shownDistance)
                poseIndex++;
            shownDistance = Distance;
            Draw();
        }

        // 도착할 때까지 걷는 걸음 수. 발소리의 간격만 정한다.
        float StepCount => Mathf.Max(1f, Mathf.Round(config.GhostArriveTime / config.GhostStepTime));

        // 지금까지 발을 디딘 횟수. 내딛는 움직임이 끝난 순간 하나 늘어난다.
        int LandedSteps() => Mathf.FloorToInt((1f - Distance) * StepCount + 1f - MovePart);

        void Draw()
        {
            if (figure == null)
                return;

            if (IsFaceShown)
                DrawFace();
            else
                DrawBody();
        }

        // 전신 그림은 높이 1, 기준점은 발끝이다. 발은 도로를 딛는다.
        void DrawBody()
        {
            bool isFront = DrawnDistance <= config.GhostFrontDistance;
            figure.sprite = isFront ? config.GhostBodyFront : config.GhostBodyBack;
            float height = DrawnDepth * Mathf.Lerp(NearHeight, FarHeight, DrawnDistance) * stage.ViewHeight;
            transform.localScale = new Vector3(height, height, 1f);
            // 등을 보이는 동안은 오른쪽 가드레일을 타고 오며, 돌아볼 때마다 다른 자리에 다르게 기울어 서 있다.
            // 정면을 볼 때는 도로 가운데로 나와 똑바로 선다.
            var stance = Stances[poseIndex % Stances.Length];
            float side = isFront ? 0f : stance.side * DrawnDepth * stage.ViewHeight;
            float tilt = isFront ? 0f : stance.tilt;
            drawnPosition = new Vector3(stage.RoadX + side, stage.RoadY(DrawnDepth), 0f);
            transform.SetPositionAndRotation(drawnPosition, Quaternion.Euler(0f, 0f, tilt));
        }

        // 코앞에서는 흔들림 없이 초 옆에 멈춰 선 얼굴이다.
        void DrawFace()
        {
            figure.sprite = config.GhostFaceFrown;
            if (figure.sprite == null)
                return;

            float scale = FaceHeight * stage.ViewHeight / figure.sprite.bounds.size.y;
            transform.localScale = new Vector3(scale, scale, 1f);
            drawnPosition = new Vector3(stage.RoadX + FacePlace.x * stage.ViewHeight, FacePlace.y * stage.ViewHeight, 0f);
            transform.SetPositionAndRotation(drawnPosition, Quaternion.identity);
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
            float visible = Mathf.Max(lampsOn, fireLight);
            if (IsFaceShown)
                light = Mathf.Max(light, FaceAmbient * visible);

            // 뒷걸음질하는 순간 짧게 어두워지며 옆으로 떨린다.
            float flinch = 0f;
            if (flinchLeft > 0f)
            {
                flinchLeft -= Time.deltaTime;
                flinch = Mathf.Clamp01(flinchLeft / FlinchTime);
                light *= 1f - FlinchDim * flinch;
            }
            transform.position = drawnPosition
                + Vector3.right * (Mathf.Sin(Time.time * 70f) * FlinchShake * flinch * stage.ViewHeight);

            var color = StreetLamps.LightColor.linear * light;
            color = color.gamma;

            // 검게만 칠하면 밤하늘 앞에 윤곽이 남으므로, 불이 모두 꺼지면 투명하게 한다.
            color.a = Mathf.SmoothStep(0f, 1f, visible / VisibleBrightness);
            figure.color = color;
        }

        // far 깊이에서 0, near 깊이에서 1.
        float Nearness(float far, float near) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(far, near, DrawnDepth));
    }
}

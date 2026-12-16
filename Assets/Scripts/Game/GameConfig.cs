using System;
using UnityEngine;

namespace MergeDrop
{
    /// <summary>
    /// 테스트하며 조정하는 값과 단계별 데이터를 모은 설정 에셋. 단계는 1부터 시작한다.
    /// 플레이 중 인스펙터에서 바꾸면 이미 나온 공에도 바로 반영된다.
    /// </summary>
    [CreateAssetMenu(fileName = "GameConfig", menuName = "Merge Drop/Game Config")]
    public class GameConfig : ScriptableObject
    {
        [Serializable]
        public class Level
        {
            public string name;
            [Min(0.01f)] public float radius = 0.5f;
            public Color color = UnityEngine.Color.white;

            [Tooltip("지름 1 크기의 그림. 비워 두면 색 원으로 그린다.")]
            public Sprite sprite;

            [Tooltip("켜면 원 대신 그림의 윤곽대로 부딪힌다")]
            public bool outlineCollider;

            [Tooltip("무구를 쓰면 귀신이 물러나는 정도. 1이면 처음 자리까지. 0이면 쓸 수 없는 단계")]
            [Range(0f, 1f)] public float ghostPush;
        }

        [Header("단계 (위에서부터 1단계)")]
        [SerializeField] Level[] levels = Array.Empty<Level>();

        [Tooltip("드로퍼가 랜덤으로 내놓는 최고 단계")]
        [SerializeField, Min(1)] int maxDropLevel = 5;

        [Header("드롭")]
        [SerializeField, Min(0f)] float dropCooldown = 0.5f;

        [Header("게임오버")]
        [SerializeField] float lineY = 2.6f;

        [Tooltip("경계선 위에 이만큼(초) 머물면 게임오버")]
        [SerializeField, Min(0.01f)] float overLimit = 2f;

        [Tooltip("새 공은 이 시간(초) 동안 게임오버 판정에서 뺀다")]
        [SerializeField, Min(0f)] float spawnGrace = 1f;

        [Tooltip("게임오버 뒤 이 시간(초) 동안은 클릭해도 재시작하지 않는다")]
        [SerializeField, Min(0f)] float restartDelay = 0.5f;

        [Header("배경")]
        [Tooltip("화면 전체에 까는 그림. 비워 두면 단색")]
        [SerializeField] Sprite background;

        [Tooltip("가로등 한 쌍씩의 불빛. 먼 것부터. 배경 그림과 크기가 같아야 한다")]
        [SerializeField] Sprite[] lampGlows = Array.Empty<Sprite>();

        [Tooltip("불빛을 배경에 더해 그리는 머티리얼")]
        [SerializeField] Material lampGlowMaterial;

        [Header("통과 가로등 빛")]
        [Tooltip("무구와 통이 가로등 빛을 받게 그리는 머티리얼. 비워 두면 늘 같은 밝기")]
        [SerializeField] Material lampLitMaterial;

        [Tooltip("통의 왼쪽 벽, 오른쪽 벽, 바닥 그림. 비워 두면 단색")]
        [SerializeField] Sprite boxLeft;
        [SerializeField] Sprite boxRight;
        [SerializeField] Sprite boxFloor;

        [Tooltip("가로등이 모두 켜졌을 때 무구와 통이 받는 빛의 세기")]
        [SerializeField, Range(0f, 5f)] float lampLightStrength = 2f;

        [Tooltip("빛이 오는 방향을 플레이어 쪽으로 당기는 거리. 작을수록 위와 옆에서 비스듬히 비춘다")]
        [SerializeField, Range(1f, 30f)] float lampFrontPull = 5f;

        [Tooltip("가로등이 모두 꺼졌을 때 남는 밝기. 1이면 그림 원래 밝기")]
        [SerializeField, Range(0f, 1f)] float lampMinBrightness = 0.4f;

        [Tooltip("불이 모두 꺼진 직후, 가장 가까운 가로등이 되살아나는 간격(초)")]
        [SerializeField, Min(0.7f)] float lampReviveFirst = 8f;

        [Tooltip("귀신이 도착하기 직전의 되살아나는 간격(초). 그 사이는 거리에 따라 점점 빨라진다")]
        [SerializeField, Min(0.7f)] float lampReviveLast = 1.5f;

        [Header("향")]
        [Tooltip("타들어 가는 향. 남은 길이가 귀신의 남은 거리다. 비워 두면 향이 나오지 않는다")]
        [SerializeField] Sprite incenseStick;

        [Tooltip("향을 꽂은 향로")]
        [SerializeField] Sprite incenseBurner;

        [Tooltip("가로등이 모두 꺼지는 자리와 거의 다 온 자리에 묶는 붉은 실")]
        [SerializeField] Sprite incenseThread;

        [Tooltip("불씨와 연기에 쓰는 번진 빛. 검은 바탕이어야 한다")]
        [SerializeField] Sprite incenseGlow;

        [Header("귀신")]
        [Tooltip("걷는 그림. 앞 절반이 한 걸음, 뒤 절반이 반대 발 한 걸음. 높이 1 크기에 기준점은 발끝")]
        [SerializeField] Sprite[] ghostWalkFrames = Array.Empty<Sprite>();

        [Tooltip("귀신이 가장 먼 곳에서 도착할 때까지 걸리는 시간(초). 도착하면 게임오버")]
        [SerializeField, Min(1f)] float ghostArriveTime = 150f;

        [Tooltip("귀신이 한 걸음 걷는 데 걸리는 시간(초). 길수록 느리고 무겁게 걷는다. 도착 시간은 바뀌지 않는다")]
        [SerializeField, Min(0.1f)] float ghostStepTime = 1.1f;

        [Header("숨죽이기")]
        [Tooltip("시작하고 나서 귀신이 처음 귀를 기울일 때까지의 시간(초)")]
        [SerializeField, Min(0f)] float listenFirstWait = 25f;

        [Tooltip("귀를 기울인 뒤 다시 기울일 때까지의 가장 짧은 시간(초)")]
        [SerializeField, Min(0f)] float listenMinWait = 20f;

        [Tooltip("귀를 기울인 뒤 다시 기울일 때까지의 가장 긴 시간(초)")]
        [SerializeField, Min(0f)] float listenMaxWait = 35f;

        [Tooltip("귀를 기울이는 가장 짧은 시간(초)")]
        [SerializeField, Min(0.1f)] float listenMinTime = 2.5f;

        [Tooltip("귀를 기울이는 가장 긴 시간(초)")]
        [SerializeField, Min(0.1f)] float listenMaxTime = 4f;

        [Tooltip("글씨가 뜬 직후, 떨어뜨려도 봐주는 시간(초)")]
        [SerializeField, Min(0f)] float listenGrace = 0.6f;

        [Tooltip("들켰을 때 귀신이 달려드는 거리. 처음 자리까지가 1")]
        [SerializeField, Range(0f, 0.19f)] float caughtRush = 0.08f;

        [Tooltip("들켰을 때 화면이 흔들리는 세기. 세로 1080 화면의 픽셀 수")]
        [SerializeField, Range(0f, 60f)] float caughtShake = 24f;

        [Header("게임오버 장면")]
        [Tooltip("화면 전체를 덮으며 차례로 재생하는 그림. 비워 두면 장면 없이 문구만 나온다")]
        [SerializeField] Sprite[] jumpScareFrames = Array.Empty<Sprite>();

        [Tooltip("1초에 넘기는 그림 수")]
        [SerializeField, Min(1f)] float jumpScareFps = 24f;

        [Header("무구 사용")]
        [Tooltip("쓸 수 있는 무구의 윤곽 빛을 그리는 머티리얼")]
        [SerializeField] Material glowMaterial;

        [Tooltip("쓴 무구가 타는 모습을 그리는 머티리얼")]
        [SerializeField] Material burnMaterial;

        [Tooltip("쓴 무구가 다 타서 사라질 때까지 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] float burnTime = 0.5f;

        [Tooltip("무구를 쓴 뒤 화면이 번쩍일 때까지의 시간(초). 번쩍이는 순간 귀신이 물러난다")]
        [SerializeField, Min(0f)] float flashDelay = 0.35f;

        [Tooltip("번쩍인 빛이 가라앉는 시간(초)")]
        [SerializeField, Min(0.05f)] float flashFadeTime = 0.3f;

        [Tooltip("가장 밝을 때의 세기. 1이면 화면이 완전히 하얘진다")]
        [SerializeField, Range(0f, 1f)] float flashStrength = 0.8f;

        [Header("귀신이 가까울 때")]
        [Tooltip("화면에 찍히는 손자국")]
        [SerializeField] Sprite handPrint;

        [Tooltip("화면 전체에 가는 금. 차례로 겹쳐진다. 화면 크기로 늘려서 쓴다")]
        [SerializeField] Sprite[] glassCracks = Array.Empty<Sprite>();

        [Tooltip("중간 거리에서 카메라가 떨리는 최대 세기. 세로 1080 화면의 픽셀 수")]
        [SerializeField, Range(0f, 30f)] float middleShake = 3f;

        [Tooltip("코앞에서 카메라가 떨리는 최대 세기. 세로 1080 화면의 픽셀 수")]
        [SerializeField, Range(0f, 30f)] float closeShake = 8f;

        [Tooltip("코앞에서 화면 가장자리에 도는 붉은 빛의 최대 세기")]
        [SerializeField, Range(0f, 1f)] float dangerRedStrength = 0.4f;

        [Tooltip("코앞에서 화면이 어두워지는 최대 정도. 0.35면 밝기가 35% 줄어든다")]
        [SerializeField, Range(0f, 1f)] float dangerDimAmount = 0.35f;

        [Header("눈 깜빡임")]
        [Tooltip("화면 전체를 덮으며 차례로 재생하는 그림. 비워 두면 깜빡이지 않는다")]
        [SerializeField] Sprite[] blinkFrames = Array.Empty<Sprite>();

        [Tooltip("한 번 깜빡이는 시간(초)")]
        [SerializeField, Min(0.1f)] float blinkTime = 1f;

        [Tooltip("한 번 깜빡인 뒤 반드시 쉬는 시간(초)")]
        [SerializeField, Min(0f)] float blinkCooldown = 10f;

        [Tooltip("쉬고 나서 0초부터 이 시간(초) 사이에 무작위로 다시 깜빡인다")]
        [SerializeField, Min(0f)] float blinkRandomDelay = 10f;

        [Header("글자")]
        [Tooltip("게임의 모든 글자에 쓰는 폰트. 비워 두면 유니티 기본 폰트")]
        [SerializeField] Font font;

        [Header("물리")]
        [SerializeField, Min(0f)] float friction = 0.3f;
        [SerializeField, Range(0f, 1f)] float bounciness = 0.05f;

        static readonly Level EmptyLevel = new Level();

        public int MaxLevel => levels.Length;
        public int MaxDropLevel => Mathf.Clamp(maxDropLevel, 1, Mathf.Max(1, MaxLevel));
        public float DropCooldown => dropCooldown;
        public float LineY => lineY;
        public float OverLimit => overLimit;
        public float SpawnGrace => spawnGrace;
        public float RestartDelay => restartDelay;
        public Sprite Background => background;
        public Sprite[] LampGlows => lampGlows;
        public Material LampGlowMaterial => lampGlowMaterial;
        public Material LampLitMaterial => lampLitMaterial;
        public Sprite BoxLeft => boxLeft;
        public Sprite BoxRight => boxRight;
        public Sprite BoxFloor => boxFloor;
        public float LampLightStrength => lampLightStrength;
        public float LampFrontPull => lampFrontPull;
        public float LampMinBrightness => lampMinBrightness;
        public float LampReviveFirst => lampReviveFirst;
        public float LampReviveLast => lampReviveLast;
        public Sprite IncenseStick => incenseStick;
        public Sprite IncenseBurner => incenseBurner;
        public Sprite IncenseThread => incenseThread;
        public Sprite IncenseGlow => incenseGlow;
        public Sprite[] GhostWalkFrames => ghostWalkFrames;
        public float GhostArriveTime => ghostArriveTime;
        public float GhostStepTime => ghostStepTime;
        public float ListenFirstWait => listenFirstWait;
        public float ListenMinWait => listenMinWait;
        public float ListenMaxWait => listenMaxWait;
        public float ListenMinTime => listenMinTime;
        public float ListenMaxTime => listenMaxTime;
        public float ListenGrace => listenGrace;
        public float CaughtRush => caughtRush;
        public float CaughtShake => caughtShake;
        public Sprite[] JumpScareFrames => jumpScareFrames;
        public float JumpScareFps => jumpScareFps;
        public Material GlowMaterial => glowMaterial;
        public Material BurnMaterial => burnMaterial;
        public float BurnTime => burnTime;
        public float FlashDelay => flashDelay;
        public float FlashFadeTime => flashFadeTime;
        public float FlashStrength => flashStrength;
        public Sprite HandPrint => handPrint;
        public Sprite[] GlassCracks => glassCracks;
        public float MiddleShake => middleShake;
        public float CloseShake => closeShake;
        public float DangerRedStrength => dangerRedStrength;
        public float DangerDimAmount => dangerDimAmount;
        public Sprite[] BlinkFrames => blinkFrames;
        public float BlinkTime => blinkTime;
        public float BlinkCooldown => blinkCooldown;
        public float BlinkRandomDelay => blinkRandomDelay;
        public Font Font => font;
        public float Friction => friction;
        public float Bounciness => bounciness;

        /// <summary>인스펙터에서 값이 바뀔 때마다 올라간다.</summary>
        public int Version { get; private set; }

        public string Name(int level) => LevelAt(level).name;

        public float Radius(int level) => LevelAt(level).radius;

        public Color Color(int level) => LevelAt(level).color;

        public float GhostPush(int level) => LevelAt(level).ghostPush;

        public bool UsesOutline(int level) => LevelAt(level).outlineCollider;

        public Sprite Sprite(int level)
        {
            var sprite = LevelAt(level).sprite;
            return sprite != null ? sprite : ShapeFactory.Circle;
        }

        // 플레이 중 단계 수를 줄이면 이미 나온 공의 단계가 범위를 넘을 수 있어, 마지막 단계 값으로 보여 준다.
        Level LevelAt(int level) =>
            levels.Length == 0 ? EmptyLevel : levels[Mathf.Clamp(level, 1, levels.Length) - 1];

        void OnValidate()
        {
            Version++;
            if (levels.Length == 0)
                Debug.LogWarning("GameConfig에 단계가 하나도 없습니다.", this);
        }
    }
}

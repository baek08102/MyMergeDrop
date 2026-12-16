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

        [Header("귀신")]
        [Tooltip("걷는 그림. 앞 절반이 한 걸음, 뒤 절반이 반대 발 한 걸음. 높이 1 크기에 기준점은 발끝")]
        [SerializeField] Sprite[] ghostWalkFrames = Array.Empty<Sprite>();

        [Tooltip("귀신이 가장 먼 곳에서 도착할 때까지 걸리는 시간(초). 도착하면 게임오버")]
        [SerializeField, Min(1f)] float ghostArriveTime = 180f;

        [Tooltip("귀신이 한 걸음 걷는 데 걸리는 시간(초). 길수록 느리고 무겁게 걷는다. 도착 시간은 바뀌지 않는다")]
        [SerializeField, Min(0.1f)] float ghostStepTime = 1.1f;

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
        public Sprite[] GhostWalkFrames => ghostWalkFrames;
        public float GhostArriveTime => ghostArriveTime;
        public float GhostStepTime => ghostStepTime;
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

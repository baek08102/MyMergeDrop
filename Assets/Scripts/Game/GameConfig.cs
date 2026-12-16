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

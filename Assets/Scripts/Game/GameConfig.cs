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
        public float Friction => friction;
        public float Bounciness => bounciness;

        /// <summary>인스펙터에서 값이 바뀔 때마다 올라간다.</summary>
        public int Version { get; private set; }

        public string Name(int level) => LevelAt(level).name;

        public float Radius(int level) => LevelAt(level).radius;

        public Color Color(int level) => LevelAt(level).color;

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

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
            [Min(0.01f)] public float radius = 0.5f;
            public Color color = UnityEngine.Color.white;

            [Tooltip("지름 1 크기의 그림. 비워 두면 색 원으로 그린다.")]
            public Sprite sprite;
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

        [Header("물리")]
        [SerializeField, Min(0f)] float friction = 0.3f;
        [SerializeField, Range(0f, 1f)] float bounciness = 0.05f;

        public int MaxLevel => levels.Length;
        public int MaxDropLevel => Mathf.Min(maxDropLevel, MaxLevel);
        public float DropCooldown => dropCooldown;
        public float LineY => lineY;
        public float OverLimit => overLimit;
        public float SpawnGrace => spawnGrace;
        public float Friction => friction;
        public float Bounciness => bounciness;

        /// <summary>인스펙터에서 값이 바뀔 때마다 올라간다.</summary>
        public int Version { get; private set; }

        public float Radius(int level) => levels[level - 1].radius;

        public Color Color(int level) => levels[level - 1].color;

        public Sprite Sprite(int level)
        {
            var sprite = levels[level - 1].sprite;
            return sprite != null ? sprite : ShapeFactory.Circle;
        }

        void OnValidate() => Version++;
    }
}

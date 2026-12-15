using System;
using UnityEngine;

namespace MergeDrop
{
    /// <summary>
    /// 떨어뜨리는 공 하나. 같은 단계 공과 닿으면 스스로 합체를 처리하고 이벤트로 알린다.
    /// 부모에는 물리만 있고, 그림과 라벨은 크기를 따로 조정할 수 있게 자식에 둔다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class Cell : MonoBehaviour
    {
        static int nextSerial;

        [SerializeField] Rigidbody2D body;
        [SerializeField] CircleCollider2D circle;
        [SerializeField] SpriteRenderer visual;
        [SerializeField] TextMesh label;

        GameConfig config;
        CellSpawner spawner;

        /// <summary>합체로 새 단계가 생겼을 때. 인자는 새로 생긴 단계.</summary>
        public event Action<int> Merged;

        public event Action<Cell> Removed;

        public int Level { get; private set; }

        /// <summary>생성 순서대로 붙는 고유 번호. 충돌한 두 공 중 번호가 작은 쪽만 합체를 처리한다.</summary>
        public int Serial { get; private set; }

        /// <summary>사라지기로 결정된 공. Destroy 뒤에도 프레임 끝까지 남아 있으므로 합체와 판정에서 빼야 한다.</summary>
        public bool IsRemoving { get; private set; }

        public bool CanMerge { get; set; } = true;

        public float SpawnTime { get; private set; }

        public float Radius => config.Radius(Level);

        public void Init(GameConfig gameConfig, CellSpawner cellSpawner, int level)
        {
            config = gameConfig;
            spawner = cellSpawner;
            Level = level;
            Serial = nextSerial++;
            SpawnTime = Time.time;
            label.text = level.ToString();
            ApplyConfig();
        }

        public void ApplyConfig()
        {
            circle.radius = Radius;
            circle.sharedMaterial = spawner.CellMaterial;

            float diameter = Radius * 2f;
            visual.transform.localScale = new Vector3(diameter, diameter, 1f);
            visual.sprite = config.Sprite(Level);
            visual.color = config.Color(Level);
        }

        /// <summary>물리를 바로 끄고 공을 없앤다. Destroy만 하면 프레임 끝까지 다른 공을 밀어낸다.</summary>
        public void Remove()
        {
            if (IsRemoving)
                return;

            IsRemoving = true;
            body.simulated = false;
            Removed?.Invoke(this);
            Destroy(gameObject);
        }

        // Remove()를 거치지 않고 파괴돼도 목록에 남지 않게 알린다.
        void OnDestroy()
        {
            if (IsRemoving)
                return;

            IsRemoving = true;
            Removed?.Invoke(this);
        }

        void OnCollisionEnter2D(Collision2D collision) => TryMerge(collision);

        // 생성 순간부터 붙어 있던 공은 Enter가 다시 오지 않으므로 Stay에서도 확인한다.
        void OnCollisionStay2D(Collision2D collision) => TryMerge(collision);

        void TryMerge(Collision2D collision)
        {
            if (IsRemoving || !CanMerge || Level >= config.MaxLevel)
                return;
            if (!collision.collider.TryGetComponent(out Cell other))
                return;
            if (other.IsRemoving || other.Level != Level)
                return;
            // 두 공 모두 이 함수가 불리므로, 번호가 작은 쪽만 처리해 한 번만 합쳐지게 한다.
            if (Serial > other.Serial)
                return;

            Merge(other);
        }

        void Merge(Cell other)
        {
            Vector2 position = (transform.position + other.transform.position) * 0.5f;
            int nextLevel = Level + 1;

            Remove();
            other.Remove();

            spawner.Spawn(nextLevel, position);
            Merged?.Invoke(nextLevel);
        }
    }
}

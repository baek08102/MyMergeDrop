using UnityEngine;

namespace MergeDrop
{
    /// <summary>
    /// 떨어뜨리는 공 하나. 같은 단계 공과 닿으면 게임에 합체를 요청한다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class Cell : MonoBehaviour
    {
        static int nextSerial;

        MergeDropGame game;

        public int Level { get; private set; }

        /// <summary>생성 순서대로 붙는 고유 번호. 충돌한 두 공 중 번호가 작은 쪽만 합체를 처리한다.</summary>
        public int Serial { get; private set; }

        /// <summary>합체가 결정된 공. Destroy 뒤에도 프레임 끝까지 남아 있으므로 다른 합체에서 빼야 한다.</summary>
        public bool IsMerging { get; set; }

        public float SpawnTime { get; private set; }

        public float Radius => LevelTable.Radius(Level);

        public void Init(MergeDropGame owner, int level)
        {
            game = owner;
            Level = level;
            Serial = nextSerial++;
            SpawnTime = Time.time;
        }

        void OnCollisionEnter2D(Collision2D collision) => TryMerge(collision);

        // 생성 순간부터 붙어 있던 공은 Enter가 다시 오지 않으므로 Stay에서도 확인한다.
        void OnCollisionStay2D(Collision2D collision) => TryMerge(collision);

        void TryMerge(Collision2D collision)
        {
            if (IsMerging || game == null || game.IsGameOver)
                return;
            if (!collision.collider.TryGetComponent(out Cell other))
                return;
            if (other.IsMerging || other.Level != Level || Level >= LevelTable.MaxLevel)
                return;
            // 두 공 모두 이 함수가 불리므로, 번호가 작은 쪽만 처리해 한 번만 합쳐지게 한다.
            if (Serial > other.Serial)
                return;

            game.Merge(this, other);
        }

        void OnDestroy()
        {
            if (game != null)
                game.Unregister(this);
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace MergeDrop
{
    /// <summary>
    /// 떨어뜨리는 공 하나. 같은 단계 공과 닿으면 스스로 합체를 처리하고 이벤트로 알린다.
    /// 부모에는 물리만 있고, 그림은 크기를 따로 조정할 수 있게 자식에 둔다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class Cell : MonoBehaviour
    {
        static int nextSerial;
        static readonly List<Vector2> outlinePoints = new List<Vector2>();

        [SerializeField] Rigidbody2D body;
        [SerializeField] CircleCollider2D circle;
        [SerializeField] PolygonCollider2D outline;
        [SerializeField] SpriteRenderer visual;

        GameConfig config;
        CellSpawner spawner;
        CellGlow glow;
        int normalOrder;
        bool isHighlighted;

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

        /// <summary>실제로 부딪히는 모양의 맨 위 높이.</summary>
        public float TopY => outline.enabled ? outline.bounds.max.y : circle.bounds.max.y;

        public void Init(GameConfig gameConfig, CellSpawner cellSpawner, int level)
        {
            config = gameConfig;
            spawner = cellSpawner;
            Level = level;
            Serial = nextSerial++;
            SpawnTime = Time.time;
            normalOrder = visual.sortingOrder;
            ApplyConfig();
        }

        public void ApplyConfig()
        {
            float diameter = Radius * 2f;
            var sprite = config.Sprite(Level);

            circle.radius = Radius;
            circle.sharedMaterial = spawner.CellMaterial;
            outline.sharedMaterial = spawner.CellMaterial;

            bool useOutline = config.UsesOutline(Level) && sprite.GetPhysicsShapeCount() > 0;
            if (useOutline)
                FitOutline(sprite, diameter);
            circle.enabled = !useOutline;
            outline.enabled = useOutline;

            visual.transform.localScale = new Vector3(diameter, diameter, 1f);
            visual.sprite = sprite;
            visual.color = config.Color(Level);
            if (config.LampLitMaterial != null)
                visual.sharedMaterial = config.LampLitMaterial;

            if (isHighlighted)
                SetHighlight(true);
        }

        /// <summary>point가 이 공 위인지. 실제로 부딪히는 모양으로 잰다.</summary>
        public bool Covers(Vector2 point) => outline.enabled ? outline.OverlapPoint(point) : circle.OverlapPoint(point);

        /// <summary>쓸 수 있다는 표시로 윤곽을 따라 빛을 낸다. 빛이 옆 공에 가려지지 않게 그림도 앞으로 올린다.</summary>
        public void SetHighlight(bool highlighted)
        {
            isHighlighted = highlighted;
            visual.sortingOrder = highlighted ? normalOrder + 2 : normalOrder;

            if (highlighted)
            {
                if (glow == null)
                    glow = CellGlow.Create(visual.transform, config.GlowMaterial);
                glow.Show(visual.sprite, Radius * 2f, normalOrder + 1);
            }
            else if (glow != null)
            {
                glow.Hide();
            }
        }

        /// <summary>그림 위에 얼굴을 seconds초 동안 비춘다. 공이 없어지면 얼굴도 함께 없어진다.</summary>
        public MirrorFace ShowFace(Sprite face, float seconds) => MirrorFace.Show(visual, face, seconds);

        // 스프라이트는 지름 1 기준이므로 윤곽도 지름만큼 키운다.
        void FitOutline(Sprite sprite, float diameter)
        {
            sprite.GetPhysicsShape(0, outlinePoints);
            ConvexOutline.Simplify(outlinePoints);
            for (int i = 0; i < outlinePoints.Count; i++)
                outlinePoints[i] *= diameter;

            // 켜져 있으면 윤곽을 삼각형으로 잘게 나눈다.
            outline.useDelaunayMesh = false;
            outline.pathCount = 1;
            outline.SetPath(0, outlinePoints);
        }

        /// <summary>타서 사라지는 모습을 남기고 공을 없앤다. 부딪히는 몸체는 바로 없어진다.</summary>
        public void Burn()
        {
            if (IsRemoving)
                return;

            BurnEffect.Play(visual, config.BurnMaterial, config.BurnTime);
            Remove();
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

using System.Collections.Generic;
using UnityEngine;

namespace MergeDrop
{
    /// <summary>
    /// 게임 전체 관리. 시작할 때 통(벽·바닥), 경계선, 드로퍼, HUD를 코드로 만들고
    /// 공 생성, 합체, 점수, 게임오버, 재시작을 맡는다.
    /// </summary>
    public class MergeDropGame : MonoBehaviour
    {
        public const float InnerHalfWidth = 3f;
        public const float FloorTopY = -4.5f;
        public const float LineY = 2.6f;
        public const float DropY = 3.7f;

        const float WallThickness = 0.3f;
        const float WallTopY = 3.2f;
        const float SpawnGrace = 1f;      // 새 공은 이 시간 동안 게임오버 판정에서 뺀다
        const float OverLimit = 2f;       // 경계선 위에 이만큼 머물면 게임오버

        readonly List<Cell> cells = new List<Cell>();

        Transform cellRoot;
        Dropper dropper;
        SpriteRenderer lineRenderer;
        PhysicsMaterial2D cellMaterial;
        float overTimer;

        public int Score { get; private set; }
        public bool IsGameOver { get; private set; }
        public IReadOnlyList<Cell> Cells => cells;

        void Start()
        {
            var cam = Camera.main;
            SetupCamera(cam);
            BuildContainer();

            cellMaterial = new PhysicsMaterial2D("Cell") { friction = 0.3f, bounciness = 0.05f };
            cellRoot = new GameObject("Cells").transform;
            cellRoot.SetParent(transform, false);

            dropper = new GameObject("Dropper").AddComponent<Dropper>();
            dropper.transform.SetParent(transform, false);
            dropper.Init(this, cam);

            gameObject.AddComponent<GameHud>().Init(this, dropper);
        }

        void Update()
        {
            if (IsGameOver)
                return;

            bool anyOver = false;
            foreach (var cell in cells)
            {
                if (cell.IsMerging || Time.time - cell.SpawnTime < SpawnGrace)
                    continue;
                if (cell.transform.position.y + cell.Radius > LineY)
                {
                    anyOver = true;
                    break;
                }
            }

            overTimer = anyOver ? overTimer + Time.deltaTime : 0f;

            // 경계선을 넘고 있으면 선이 점점 진해지며 깜박인다.
            float danger = Mathf.Clamp01(overTimer / OverLimit);
            float blink = anyOver ? 0.5f + 0.5f * Mathf.Sin(Time.time * 20f) : 0f;
            lineRenderer.color = new Color(1f, 0.3f, 0.3f, Mathf.Lerp(0.35f, 1f, danger * blink));

            if (overTimer >= OverLimit)
                IsGameOver = true;
        }

        public Cell SpawnCell(int level, Vector2 position)
        {
            var go = new GameObject($"Cell_{level}");
            go.transform.SetParent(cellRoot, false);
            go.transform.position = position;
            float diameter = LevelTable.Radius(level) * 2f;
            go.transform.localScale = new Vector3(diameter, diameter, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ShapeFactory.Circle;
            sr.color = LevelTable.Color(level);
            sr.sortingOrder = 10;

            // 지름 1 기준 반지름 0.5. 실제 크기는 transform 스케일로 맞춘다.
            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.5f;
            col.sharedMaterial = cellMaterial;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.useAutoMass = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            ShapeFactory.CreateLabel(go.transform, level.ToString(), 0.45f, 11);

            var cell = go.AddComponent<Cell>();
            cell.Init(this, level);
            cells.Add(cell);
            return cell;
        }

        public void Merge(Cell a, Cell b)
        {
            a.IsMerging = true;
            b.IsMerging = true;

            Vector2 position = (a.transform.position + b.transform.position) * 0.5f;
            int nextLevel = a.Level + 1;

            Destroy(a.gameObject);
            Destroy(b.gameObject);

            SpawnCell(nextLevel, position);
            Score += LevelTable.Score(nextLevel);
        }

        public void Unregister(Cell cell) => cells.Remove(cell);

        public void Restart()
        {
            foreach (var cell in cells.ToArray())
            {
                cell.IsMerging = true;
                Destroy(cell.gameObject);
            }
            cells.Clear();

            Score = 0;
            overTimer = 0f;
            IsGameOver = false;
            dropper.ResetQueue();
        }

        void SetupCamera(Camera cam)
        {
            if (cam == null)
                return;

            cam.backgroundColor = new Color(0.13f, 0.14f, 0.2f);
            float top = DropY + 1.3f;
            float bottom = FloorTopY - WallThickness - 0.5f;
            float halfHeight = (top - bottom) * 0.5f;
            float halfWidthNeeded = InnerHalfWidth + WallThickness + 0.6f;
            cam.orthographic = true;
            cam.orthographicSize = Mathf.Max(halfHeight, halfWidthNeeded / cam.aspect);
            cam.transform.position = new Vector3(0f, (top + bottom) * 0.5f, -10f);
        }

        void BuildContainer()
        {
            var root = new GameObject("Container").transform;
            root.SetParent(transform, false);

            var wallColor = new Color(0.75f, 0.78f, 0.88f);
            float wallHeight = WallTopY - (FloorTopY - WallThickness);
            float wallCenterY = (WallTopY + FloorTopY - WallThickness) * 0.5f;
            float wallX = InnerHalfWidth + WallThickness * 0.5f;

            CreateBox(root, "Floor", new Vector2(0f, FloorTopY - WallThickness * 0.5f),
                new Vector2(InnerHalfWidth * 2f + WallThickness * 2f, WallThickness), wallColor, true);
            CreateBox(root, "LeftWall", new Vector2(-wallX, wallCenterY), new Vector2(WallThickness, wallHeight), wallColor, true);
            CreateBox(root, "RightWall", new Vector2(wallX, wallCenterY), new Vector2(WallThickness, wallHeight), wallColor, true);

            // 통 안쪽 배경
            float innerHeight = WallTopY - FloorTopY;
            CreateBox(root, "Inside", new Vector2(0f, FloorTopY + innerHeight * 0.5f),
                new Vector2(InnerHalfWidth * 2f, innerHeight), new Color(1f, 1f, 1f, 0.05f), false, -5);

            lineRenderer = CreateBox(root, "OverLine", new Vector2(0f, LineY),
                new Vector2(InnerHalfWidth * 2f, 0.05f), new Color(1f, 0.3f, 0.3f, 0.35f), false, 5);
        }

        static SpriteRenderer CreateBox(Transform parent, string name, Vector2 center, Vector2 size, Color color,
            bool solid, int sortingOrder = 0)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ShapeFactory.Square;
            sr.color = color;
            sr.sortingOrder = sortingOrder;

            if (solid)
                go.AddComponent<BoxCollider2D>().size = Vector2.one;

            return sr;
        }
    }
}

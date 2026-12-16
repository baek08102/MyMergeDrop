using UnityEngine;

namespace MergeDrop
{
    /// <summary>배경, 통, 경계선을 만들고, 통 치수를 알려 주고, 경계선 깜박임과 카메라를 맡는다.</summary>
    public class StageManager : MonoBehaviour
    {
        const float WallThickness = 0.3f;
        const float WallTopY = 3.2f;

        const float ViewTopY = 11.3f;

        // 배경 그림의 길 끝 높이와, 거기서 화면 바로 앞(깊이 1)까지 도로가 내려오는 높이. 16:9 기준.
        const float RoadEndY = 5.92f;
        const float RoadDrop = 12.3f;

        GameConfig config;
        SpriteRenderer line;

        /// <summary>배경의 가로등. 예: Lamps.Flicker(1, 2f)</summary>
        public StreetLamps Lamps { get; private set; }

        public float InnerHalfWidth => 3f;
        public float FloorTopY => -4.5f;
        public float DropY => 3.7f;

        /// <summary>도로 위 depth 깊이(0~1, 1이 화면 바로 앞)인 곳의 바닥 높이.</summary>
        public float RoadY(float depth) => RoadEndY - RoadDrop * depth;

        public void Init(GameConfig gameConfig, Camera cam)
        {
            config = gameConfig;
            SetupCamera(cam);
            BuildContainer();
            BuildBackground(cam);
            ApplyConfig();
        }

        public void ApplyConfig() => line.transform.position = new Vector3(0f, config.LineY, 0f);

        /// <summary>경계선을 넘고 있으면 선이 점점 진해지며 깜박인다.</summary>
        /// <param name="isOver">경계선을 넘은 공이 있는지</param>
        /// <param name="danger">게임오버까지 얼마나 찼는지 (0~1)</param>
        public void ShowDanger(bool isOver, float danger)
        {
            float blink = isOver ? 0.5f + 0.5f * Mathf.Sin(Time.time * 20f) : 0f;
            line.color = new Color(1f, 0.3f, 0.3f, Mathf.Lerp(0.35f, 1f, danger * blink));
        }

        void SetupCamera(Camera cam)
        {
            if (cam == null)
                return;

            cam.backgroundColor = new Color(0.13f, 0.14f, 0.2f);
            float top = ViewTopY;
            float bottom = FloorTopY - WallThickness - 0.5f;
            float halfHeight = (top - bottom) * 0.5f;
            float halfWidthNeeded = InnerHalfWidth + WallThickness + 0.6f;
            cam.orthographic = true;
            cam.orthographicSize = Mathf.Max(halfHeight, halfWidthNeeded / cam.aspect);
            cam.transform.position = new Vector3(0f, (top + bottom) * 0.5f, -10f);
        }

        void BuildContainer()
        {
            var wallColor = new Color(0.75f, 0.78f, 0.88f);
            float wallHeight = WallTopY - (FloorTopY - WallThickness);
            float wallCenterY = (WallTopY + FloorTopY - WallThickness) * 0.5f;
            float wallX = InnerHalfWidth + WallThickness * 0.5f;

            CreateBox("Floor", new Vector2(0f, FloorTopY - WallThickness * 0.5f),
                new Vector2(InnerHalfWidth * 2f + WallThickness * 2f, WallThickness), wallColor, true);
            CreateBox("LeftWall", new Vector2(-wallX, wallCenterY), new Vector2(WallThickness, wallHeight), wallColor, true);
            CreateBox("RightWall", new Vector2(wallX, wallCenterY), new Vector2(WallThickness, wallHeight), wallColor, true);

            // 통 안쪽은 어둡게 깔아 조각이 배경에 묻히지 않게 한다.
            float innerHeight = WallTopY - FloorTopY;
            CreateBox("Inside", new Vector2(0f, FloorTopY + innerHeight * 0.5f),
                new Vector2(InnerHalfWidth * 2f, innerHeight), new Color(0.03f, 0.04f, 0.05f, 0.6f), false, -5);

            line = CreateBox("OverLine", Vector2.zero,
                new Vector2(InnerHalfWidth * 2f, 0.05f), new Color(1f, 0.3f, 0.3f, 0.35f), false, 5);
        }

        // 비율을 지키며 화면을 꽉 채운다. 화면비가 그림과 다르면 넘치는 쪽이 잘린다.
        void BuildBackground(Camera cam)
        {
            Lamps = new GameObject("StreetLamps").AddComponent<StreetLamps>();
            Lamps.transform.SetParent(transform, false);

            var sprite = config.Background;
            if (sprite == null || cam == null)
                return;

            var sr = new GameObject("Background").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(transform, false);
            sr.sprite = sprite;
            sr.sortingOrder = -20;

            float viewHeight = cam.orthographicSize * 2f;
            Vector2 size = sprite.bounds.size;
            float scale = Mathf.Max(viewHeight / size.y, viewHeight * cam.aspect / size.x);
            sr.transform.localScale = new Vector3(scale, scale, 1f);
            sr.transform.position = new Vector3(0f, cam.transform.position.y, 0f);

            // 불빛 그림은 배경과 크기가 같아 그대로 겹치면 자리가 맞는다.
            Lamps.transform.SetParent(sr.transform, false);
            Lamps.Init(config.LampGlows, config.LampGlowMaterial, sr.sortingOrder + 1);
        }

        SpriteRenderer CreateBox(string boxName, Vector2 center, Vector2 size, Color color, bool solid, int sortingOrder = 0)
        {
            var go = new GameObject(boxName);
            go.transform.SetParent(transform, false);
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

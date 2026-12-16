using UnityEngine;

namespace MergeDrop
{
    /// <summary>배경, 통, 경계선을 만들고, 통 치수를 알려 주고, 경계선 깜박임과 카메라를 맡는다.</summary>
    public class StageManager : MonoBehaviour
    {
        const float WallThickness = 0.3f;
        const float WallTopY = 3.2f;

        const float ViewTopY = 11.3f;

        // 부딪히는 벽의 두께. 보이는 벽은 무구보다 얇아서, 세게 밀린 무구가 가운데를 넘으면 바깥으로 밀려난다.
        const float BarrierThickness = 3f;

        // 벽 위로 넘어가거나 벽 윗면에 얹히지 않도록 부딪히는 벽은 화면 위까지 올린다.
        const float BarrierTopY = ViewTopY + 5f;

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

            // 카메라가 떨리면 배경 밖이 살짝 보이므로, 밤 풍경에 묻히는 검은색으로 둔다.
            cam.backgroundColor = Color.black;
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
            float wallHeight = WallTopY - (FloorTopY - WallThickness);
            float wallCenterY = (WallTopY + FloorTopY - WallThickness) * 0.5f;
            float wallX = InnerHalfWidth + WallThickness * 0.5f;

            // 바닥이 벽 밑동을 덮게 앞에 그린다.
            CreateWall("LeftWall", config.BoxLeft, new Vector2(-wallX, wallCenterY), new Vector2(WallThickness, wallHeight), 0);
            CreateWall("RightWall", config.BoxRight, new Vector2(wallX, wallCenterY), new Vector2(WallThickness, wallHeight), 0);
            CreateWall("Floor", config.BoxFloor, new Vector2(0f, FloorTopY - WallThickness * 0.5f),
                new Vector2(InnerHalfWidth * 2f + WallThickness * 2f, WallThickness), 1);
            BuildBarriers();

            // 통 안쪽은 어둡게 깔아 조각이 배경에 묻히지 않게 한다.
            float innerHeight = WallTopY - FloorTopY;
            CreateBox("Inside", new Vector2(0f, FloorTopY + innerHeight * 0.5f),
                new Vector2(InnerHalfWidth * 2f, innerHeight), new Color(0.03f, 0.04f, 0.05f, 0.6f), -5);

            line = CreateBox("OverLine", Vector2.zero,
                new Vector2(InnerHalfWidth * 2f, 0.05f), new Color(1f, 0.3f, 0.3f, 0.35f), 5);
        }

        // 안쪽 면은 보이는 벽과 같고, 바깥쪽으로만 두껍다. 바닥은 양쪽 벽 밑까지 넓혀 모서리를 막는다.
        void BuildBarriers()
        {
            float outerX = InnerHalfWidth + BarrierThickness;
            float bottomY = FloorTopY - BarrierThickness;

            CreateBarrier("FloorBarrier", new Vector2(-outerX, bottomY), new Vector2(outerX, FloorTopY));
            CreateBarrier("LeftBarrier", new Vector2(-outerX, bottomY), new Vector2(-InnerHalfWidth, BarrierTopY));
            CreateBarrier("RightBarrier", new Vector2(InnerHalfWidth, bottomY), new Vector2(outerX, BarrierTopY));
        }

        void CreateBarrier(string barrierName, Vector2 min, Vector2 max)
        {
            var go = new GameObject(barrierName);
            go.transform.SetParent(transform, false);
            go.transform.position = (min + max) * 0.5f;
            go.AddComponent<BoxCollider2D>().size = max - min;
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

            float boxDepth = (RoadEndY - FloorTopY) / RoadDrop;
            var boxCenter = new Vector2(0f, (WallTopY + FloorTopY) * 0.5f);
            var lampLight = new GameObject("LampLight").AddComponent<LampLight>();
            lampLight.transform.SetParent(transform, false);
            lampLight.Init(config, Lamps, boxDepth, FloorTopY, RoadDrop, boxCenter);
        }

        // 그림이 없으면 나무색 단색으로 그린다. 그림은 크기에 꼭 맞게 늘린다.
        void CreateWall(string wallName, Sprite sprite, Vector2 center, Vector2 size, int sortingOrder)
        {
            var sr = CreateBox(wallName, center, size, new Color(0.35f, 0.25f, 0.17f), sortingOrder);
            if (sprite != null)
            {
                sr.sprite = sprite;
                sr.color = Color.white;
                Vector2 spriteSize = sprite.bounds.size;
                sr.transform.localScale = new Vector3(size.x / spriteSize.x, size.y / spriteSize.y, 1f);
            }
            if (config.LampLitMaterial != null)
                sr.sharedMaterial = config.LampLitMaterial;
        }

        SpriteRenderer CreateBox(string boxName, Vector2 center, Vector2 size, Color color, int sortingOrder = 0)
        {
            var go = new GameObject(boxName);
            go.transform.SetParent(transform, false);
            go.transform.position = center;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ShapeFactory.Square;
            sr.color = color;
            sr.sortingOrder = sortingOrder;

            return sr;
        }
    }
}

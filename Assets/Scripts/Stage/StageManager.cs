using UnityEngine;

namespace MergeDrop
{
    /// <summary>앞쪽의 트렁크와 통, 오른쪽으로 떨어진 뒤쪽의 도로를 만들고, 통 치수와 도로 위의 자리를 알려 주고, 경계선 깜박임을 맡는다.</summary>
    public class StageManager : MonoBehaviour
    {
        const float WallThickness = 0.3f;
        const float WallTopY = 3.2f;

        // 트렁크를 볼 때의 화면. 떨어뜨릴 무구가 위에서 잘리지 않는 만큼 가까이 본다.
        const float ViewTopY = 5.3f;
        const float ViewBottomY = -5.3f;

        // 트렁크 그림의 바닥이 통 바닥에 맞는 크기와 높이. 그림을 화면에 꼭 맞춘 크기가 1이다.
        const float TrunkScale = 1.12f;
        const float TrunkY = -0.35f;

        // 부딪히는 벽의 두께. 보이는 벽은 무구보다 얇아서, 세게 밀린 무구가 가운데를 넘으면 바깥으로 밀려난다.
        const float BarrierThickness = 3f;

        // 벽 위로 넘어가거나 벽 윗면에 얹히지 않도록 부딪히는 벽은 화면 위까지 올린다.
        const float BarrierTopY = ViewTopY + 5f;

        // 배경 그림의 길 끝 높이와, 거기서 화면 바로 앞(깊이 1)까지 도로가 내려오는 높이. 화면 높이가 1이고 가운데가 0이다. 16:9 기준.
        const float RoadEnd = 0.176f;
        const float RoadDrop = 0.741f;

        // 초가 서는 자리. 길 화면의 높이가 1이고 가운데가 0이다. 귀신이 걸어오는 가운데를 비켜선다.
        static readonly Vector2 CandlePlace = new Vector2(-0.2f, -0.43f);

        GameConfig config;
        SpriteRenderer line;

        /// <summary>배경의 가로등. 예: Lamps.Flicker(1, 2f)</summary>
        public StreetLamps Lamps { get; private set; }

        /// <summary>트렁크 배경. 촛불에 맞춰 어두워진다.</summary>
        public SpriteRenderer Trunk { get; private set; }

        /// <summary>화면의 높이. 트렁크를 볼 때와 길을 볼 때가 같다.</summary>
        public float ViewHeight { get; private set; }

        /// <summary>트렁크 화면에서 도로 화면까지 오른쪽으로 떨어진 거리. 사이에 길가 풍경이 한 칸 있다.</summary>
        public float RoadX { get; private set; }

        /// <summary>초가 서는 자리.</summary>
        public Vector2 CandleFoot => new Vector2(RoadX, 0f) + CandlePlace * ViewHeight;

        /// <summary>통의 한가운데.</summary>
        public Vector2 BoxCenter => new Vector2(0f, (WallTopY + FloorTopY) * 0.5f);

        public float InnerHalfWidth => 3f;
        public float FloorTopY => -4.5f;
        public float DropY => 3.7f;

        /// <summary>도로 위 depth 깊이(0~1, 1이 화면 바로 앞)인 곳의 바닥 높이.</summary>
        public float RoadY(float depth) => (RoadEnd - RoadDrop * depth) * ViewHeight;

        public void Init(GameConfig gameConfig, Camera cam)
        {
            config = gameConfig;
            SetupCamera(cam);
            BuildContainer();
            BuildTrunk(cam);
            BuildRoad(cam);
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
            float halfHeight = (ViewTopY - ViewBottomY) * 0.5f;
            float halfWidthNeeded = InnerHalfWidth + WallThickness + 0.6f;
            cam.orthographic = true;
            cam.orthographicSize = Mathf.Max(halfHeight, halfWidthNeeded / cam.aspect);
            cam.transform.position = new Vector3(0f, (ViewTopY + ViewBottomY) * 0.5f, -10f);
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

        void BuildTrunk(Camera cam)
        {
            ViewHeight = cam.orthographicSize * 2f;
            float width = ViewHeight * cam.aspect;
            RoadX = width * 2f;

            Trunk = CreatePicture("Trunk", config.TrunkBackground, 0f, -20);
            Trunk.transform.position = new Vector3(0f, TrunkY, 0f);
            Trunk.transform.localScale *= TrunkScale;

            // 트렁크 그림이 넘친 자리를 덮게 앞에 그린다.
            CreatePicture("Roadside", config.RoadsideBackground, width, -19);
        }

        void BuildRoad(Camera cam)
        {
            Lamps = new GameObject("StreetLamps").AddComponent<StreetLamps>();
            Lamps.transform.SetParent(transform, false);
            if (config.Background == null)
                return;

            // 불빛 그림은 배경과 크기가 같아 그대로 겹치면 자리가 맞는다.
            var road = CreatePicture("Road", config.Background, RoadX, -18);
            Lamps.transform.SetParent(road.transform, false);
            Lamps.Init(config.LampGlows, config.LampGlowMaterial, road.sortingOrder + 1);
        }

        // 비율을 지키며 화면 한 칸을 꽉 채운다. 화면비가 그림과 다르면 넘치는 쪽이 옆 칸에 가린다.
        SpriteRenderer CreatePicture(string pictureName, Sprite sprite, float x, int sortingOrder)
        {
            var sr = new GameObject(pictureName).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(transform, false);
            sr.transform.position = new Vector3(x, 0f, 0f);
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            if (sprite == null)
                return sr;

            Vector2 size = sprite.bounds.size;
            float scale = Mathf.Max(ViewHeight / size.y, RoadX * 0.5f / size.x);
            sr.transform.localScale = new Vector3(scale, scale, 1f);
            return sr;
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

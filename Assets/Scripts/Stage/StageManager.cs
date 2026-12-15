using UnityEngine;

namespace MergeDrop
{
    /// <summary>통과 경계선을 만들고, 통 치수를 알려 주고, 경계선 깜박임과 카메라를 맡는다.</summary>
    public class StageManager : MonoBehaviour
    {
        const float WallThickness = 0.3f;
        const float WallTopY = 3.2f;

        GameConfig config;
        SpriteRenderer line;

        public float InnerHalfWidth => 3f;
        public float FloorTopY => -4.5f;
        public float DropY => 3.7f;

        public void Init(GameConfig gameConfig, Camera cam)
        {
            config = gameConfig;
            SetupCamera(cam);
            BuildContainer();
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
            var wallColor = new Color(0.75f, 0.78f, 0.88f);
            float wallHeight = WallTopY - (FloorTopY - WallThickness);
            float wallCenterY = (WallTopY + FloorTopY - WallThickness) * 0.5f;
            float wallX = InnerHalfWidth + WallThickness * 0.5f;

            CreateBox("Floor", new Vector2(0f, FloorTopY - WallThickness * 0.5f),
                new Vector2(InnerHalfWidth * 2f + WallThickness * 2f, WallThickness), wallColor, true);
            CreateBox("LeftWall", new Vector2(-wallX, wallCenterY), new Vector2(WallThickness, wallHeight), wallColor, true);
            CreateBox("RightWall", new Vector2(wallX, wallCenterY), new Vector2(WallThickness, wallHeight), wallColor, true);

            // 통 안쪽 배경
            float innerHeight = WallTopY - FloorTopY;
            CreateBox("Inside", new Vector2(0f, FloorTopY + innerHeight * 0.5f),
                new Vector2(InnerHalfWidth * 2f, innerHeight), new Color(1f, 1f, 1f, 0.05f), false, -5);

            line = CreateBox("OverLine", Vector2.zero,
                new Vector2(InnerHalfWidth * 2f, 0.05f), new Color(1f, 0.3f, 0.3f, 0.35f), false, 5);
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

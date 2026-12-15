using UnityEngine;
using UnityEngine.InputSystem;

namespace MergeDrop
{
    /// <summary>
    /// 포인터 x를 따라다니다가 클릭하는 순간 공을 떨어뜨린다.
    /// 입력은 프로젝트 Input Action의 UI/Point, UI/Click을 쓴다.
    /// </summary>
    public class Dropper : MonoBehaviour
    {
        GameConfig config;
        StageManager stage;
        CellSpawner spawner;
        Camera cam;
        InputAction pointAction;
        InputAction clickAction;

        SpriteRenderer preview;
        TextMesh previewLabel;
        SpriteRenderer guide;

        float readyAt;
        int resetFrame;

        public int CurrentLevel { get; private set; }
        public int NextLevel { get; private set; }

        /// <summary>꺼져 있으면 미리보기를 숨기고 클릭을 무시한다.</summary>
        public bool IsActive { get; set; } = true;

        public void Init(GameConfig gameConfig, StageManager stageManager, CellSpawner cellSpawner, Camera camera)
        {
            config = gameConfig;
            stage = stageManager;
            spawner = cellSpawner;
            cam = camera;

            pointAction = InputSystem.actions.FindAction("UI/Point", true);
            clickAction = InputSystem.actions.FindAction("UI/Click", true);
            pointAction.Enable();
            clickAction.Enable();

            guide = CreateChildSprite("Guide", ShapeFactory.Square, new Color(1f, 1f, 1f, 0.12f), 1);
            preview = CreateChildSprite("Preview", ShapeFactory.Circle, Color.white, 2);
            previewLabel = ShapeFactory.CreateLabel(preview.transform, "", 0.45f, 3);

            ResetQueue();
        }

        public void ResetQueue()
        {
            CurrentLevel = RollLevel();
            NextLevel = RollLevel();
            readyAt = Time.time + config.DropCooldown;
            resetFrame = Time.frameCount;
            RefreshPreview();
        }

        void Update()
        {
            if (!IsActive)
            {
                SetPreviewVisible(false);
                return;
            }

            FollowPointer();

            // 재시작한 클릭이 같은 프레임에 드롭으로 이어지지 않게 한다.
            bool ready = Time.time >= readyAt && Time.frameCount != resetFrame;
            SetPreviewVisible(ready);

            if (ready && clickAction.WasPressedThisFrame())
                Drop();
        }

        void FollowPointer()
        {
            Vector2 screen = pointAction.ReadValue<Vector2>();
            float x = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z)).x;
            float limit = stage.InnerHalfWidth - config.Radius(CurrentLevel);
            x = Mathf.Clamp(x, -limit, limit);
            transform.position = new Vector3(x, stage.DropY, 0f);
        }

        void Drop()
        {
            spawner.Spawn(CurrentLevel, transform.position);
            CurrentLevel = NextLevel;
            NextLevel = RollLevel();
            readyAt = Time.time + config.DropCooldown;
            RefreshPreview();
        }

        int RollLevel() => Random.Range(1, config.MaxDropLevel + 1);

        public void RefreshPreview()
        {
            float diameter = config.Radius(CurrentLevel) * 2f;
            preview.transform.localScale = new Vector3(diameter, diameter, 1f);
            preview.sprite = config.Sprite(CurrentLevel);
            preview.color = config.Color(CurrentLevel);
            previewLabel.text = CurrentLevel.ToString();

            float guideLength = stage.DropY - stage.FloorTopY;
            guide.transform.localPosition = new Vector3(0f, -guideLength * 0.5f, 0f);
            guide.transform.localScale = new Vector3(0.04f, guideLength, 1f);
        }

        void SetPreviewVisible(bool visible)
        {
            preview.enabled = visible;
            previewLabel.gameObject.SetActive(visible);
            guide.enabled = visible;
        }

        SpriteRenderer CreateChildSprite(string name, Sprite sprite, Color color, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            return sr;
        }
    }
}

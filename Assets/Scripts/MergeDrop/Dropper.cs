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
        const float Cooldown = 0.5f;

        MergeDropGame game;
        Camera cam;
        InputAction pointAction;
        InputAction clickAction;

        SpriteRenderer preview;
        TextMesh previewLabel;
        SpriteRenderer guide;

        float readyAt;

        public int CurrentLevel { get; private set; }
        public int NextLevel { get; private set; }

        public void Init(MergeDropGame owner, Camera camera)
        {
            game = owner;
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
            readyAt = Time.time + Cooldown;
            RefreshPreview();
        }

        void Update()
        {
            if (game == null)
                return;

            bool clicked = clickAction.WasPressedThisFrame();

            if (game.IsGameOver)
            {
                SetPreviewVisible(false);
                if (clicked)
                    game.Restart();
                return;
            }

            FollowPointer();

            bool ready = Time.time >= readyAt;
            SetPreviewVisible(ready);

            if (clicked && ready)
                Drop();
        }

        void FollowPointer()
        {
            Vector2 screen = pointAction.ReadValue<Vector2>();
            float x = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z)).x;
            float limit = MergeDropGame.InnerHalfWidth - LevelTable.Radius(CurrentLevel);
            x = Mathf.Clamp(x, -limit, limit);
            transform.position = new Vector3(x, MergeDropGame.DropY, 0f);
        }

        void Drop()
        {
            game.SpawnCell(CurrentLevel, transform.position);
            CurrentLevel = NextLevel;
            NextLevel = RollLevel();
            readyAt = Time.time + Cooldown;
            RefreshPreview();
        }

        static int RollLevel() => Random.Range(1, LevelTable.MaxDropLevel + 1);

        void RefreshPreview()
        {
            float diameter = LevelTable.Radius(CurrentLevel) * 2f;
            preview.transform.localScale = new Vector3(diameter, diameter, 1f);
            preview.color = LevelTable.Color(CurrentLevel);
            previewLabel.text = CurrentLevel.ToString();

            float guideLength = MergeDropGame.DropY - MergeDropGame.FloorTopY;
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

using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace MergeDrop
{
    /// <summary>
    /// 다음에 떨어질 공을 보여 주고, 시키면 그 자리에서 떨어뜨린다.
    /// 쿨다운과 벽 제한은 직접 판단하고, 입력은 PlayerController가 맡는다.
    /// </summary>
    public class Dropper : MonoBehaviour
    {
        GameConfig config;
        StageManager stage;
        CellSpawner spawner;

        SpriteRenderer preview;
        SpriteRenderer guide;

        float readyAt;

        /// <summary>조각을 실제로 떨어뜨렸을 때. 쿨다운 중의 클릭은 알리지 않는다.</summary>
        public event Action Dropped;

        public int CurrentLevel { get; private set; }
        public int NextLevel { get; private set; }

        /// <summary>꺼져 있으면 미리보기를 숨기고 떨어뜨리지 않는다.</summary>
        public bool IsActive { get; set; } = true;

        /// <summary>클릭해도 떨어뜨리지 않는 동안 켠다. 미리보기와 안내선만 숨긴다.</summary>
        public bool IsPreviewHidden { get; set; }

        bool IsReady => IsActive && Time.time >= readyAt;

        public void Init(GameConfig gameConfig, StageManager stageManager, CellSpawner cellSpawner)
        {
            config = gameConfig;
            stage = stageManager;
            spawner = cellSpawner;

            guide = CreateChildSprite("Guide", ShapeFactory.Square, new Color(1f, 1f, 1f, 0.12f), 1);
            preview = CreateChildSprite("Preview", ShapeFactory.Circle, Color.white, 2);

            ResetQueue();
        }

        public void ResetQueue()
        {
            CurrentLevel = RollLevel();
            NextLevel = RollLevel();
            readyAt = Time.time + config.DropCooldown;
            RefreshPreview();
        }

        void Update() => SetPreviewVisible(IsReady && !IsPreviewHidden);

        /// <summary>공이 벽에 박히지 않는 범위 안에서 가로로 옮긴다.</summary>
        public void MoveTo(float worldX)
        {
            float limit = stage.InnerHalfWidth - config.Radius(CurrentLevel);
            float x = Mathf.Clamp(worldX, -limit, limit);
            transform.position = new Vector3(x, stage.DropY, 0f);
        }

        /// <summary>떨어뜨릴 수 있으면 지금 공을 떨어뜨린다. 꺼져 있거나 쿨다운 중이면 아무 일도 없다.</summary>
        public void TryDrop()
        {
            if (!IsReady)
                return;

            spawner.Spawn(CurrentLevel, transform.position);
            CurrentLevel = NextLevel;
            NextLevel = RollLevel();
            readyAt = Time.time + config.DropCooldown;
            RefreshPreview();
            Dropped?.Invoke();
        }

        int RollLevel() => Random.Range(1, config.MaxDropLevel + 1);

        public void RefreshPreview()
        {
            float diameter = config.Radius(CurrentLevel) * 2f;
            preview.transform.localScale = new Vector3(diameter, diameter, 1f);
            preview.sprite = config.Sprite(CurrentLevel);
            preview.color = config.Color(CurrentLevel);
            if (config.LampLitMaterial != null)
                preview.sharedMaterial = config.LampLitMaterial;

            float guideLength = stage.DropY - stage.FloorTopY;
            guide.transform.localPosition = new Vector3(0f, -guideLength * 0.5f, 0f);
            guide.transform.localScale = new Vector3(0.04f, guideLength, 1f);
        }

        void SetPreviewVisible(bool visible)
        {
            preview.enabled = visible;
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

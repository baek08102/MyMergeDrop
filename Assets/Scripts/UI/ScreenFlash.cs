using UnityEngine;

namespace MergeDrop
{
    /// <summary>화면 전체가 한 번 번쩍였다가 가라앉는다. 부른 순간이 가장 밝다.</summary>
    public class ScreenFlash : MonoBehaviour
    {
        // 게임 안의 그림과 위험 표시(50)보다 앞, 게임오버 장면(100)보다 뒤.
        const int SortingOrder = 60;

        static readonly Color FlashColor = new Color(1f, 0.96f, 0.86f);

        GameConfig config;
        SpriteRenderer screen;
        float brightness;

        public void Init(GameConfig gameConfig, Camera cam)
        {
            config = gameConfig;
            screen = gameObject.AddComponent<SpriteRenderer>();
            screen.sprite = ShapeFactory.Square;
            screen.sortingOrder = SortingOrder;
            CameraView.Stretch(screen, cam);
            Stop();
        }

        public void Play() => Show(1f);

        public void Stop() => Show(0f);

        void Update()
        {
            if (brightness > 0f)
                Show(Mathf.MoveTowards(brightness, 0f, Time.deltaTime / config.FlashFadeTime));
        }

        void Show(float value)
        {
            brightness = value;
            screen.enabled = value > 0f;
            screen.color = new Color(FlashColor.r, FlashColor.g, FlashColor.b, value * config.FlashStrength);
        }
    }
}

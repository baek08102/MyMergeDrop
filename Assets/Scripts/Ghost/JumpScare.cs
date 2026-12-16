using UnityEngine;

namespace MergeDrop
{
    /// <summary>게임오버 때 화면 맨 앞에서 프레임 그림을 한 번 재생하고, 마지막 장면에서 멈춘다.</summary>
    public class JumpScare : MonoBehaviour
    {
        // 게임 안의 모든 그림보다 앞.
        const int SortingOrder = 100;

        // 화면보다 아주 조금 크게 그려, 시트에서 옆 칸의 색이 묻어나는 가장자리를 화면 밖으로 보낸다.
        const float Overscan = 1.01f;

        GameConfig config;
        Camera cam;
        SpriteRenderer screen;
        float elapsed;

        /// <summary>재생 중인지. 마지막 장면에 도착하면 false가 된다.</summary>
        public bool IsPlaying { get; private set; }

        public void Init(GameConfig gameConfig, Camera camera)
        {
            config = gameConfig;
            cam = camera;

            screen = gameObject.AddComponent<SpriteRenderer>();
            screen.sortingOrder = SortingOrder;
            screen.enabled = false;
        }

        public void Play()
        {
            if (config.JumpScareFrames.Length == 0 || cam == null)
                return;

            elapsed = 0f;
            IsPlaying = true;
            screen.enabled = true;
            ShowFrame(0);
            FillScreen();
        }

        public void Hide()
        {
            IsPlaying = false;
            screen.enabled = false;
        }

        // 게임 배속과 상관없이 늘 같은 속도로 재생한다.
        void Update()
        {
            if (!IsPlaying)
                return;

            elapsed += Time.unscaledDeltaTime;
            int last = config.JumpScareFrames.Length - 1;
            int frame = Mathf.Min((int)(elapsed * config.JumpScareFps), last);
            ShowFrame(frame);
            if (frame == last)
                IsPlaying = false;
        }

        void ShowFrame(int index) => screen.sprite = config.JumpScareFrames[index];

        // 비율을 지키며 화면을 꽉 채운다.
        void FillScreen()
        {
            float viewHeight = cam.orthographicSize * 2f;
            Vector2 size = screen.sprite.bounds.size;
            float scale = Mathf.Max(viewHeight / size.y, viewHeight * cam.aspect / size.x) * Overscan;
            transform.localScale = new Vector3(scale, scale, 1f);
            transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
        }
    }
}

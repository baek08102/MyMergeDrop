using UnityEngine;

namespace MergeDrop
{
    /// <summary>귀신이 코앞일 때 화면 가장자리에 붉은 빛을 띄우고, 화면 전체를 천천히 어두웠다 밝게 한다.</summary>
    public class DangerOverlay : MonoBehaviour
    {
        // 게임 안의 모든 그림보다 앞, 번쩍임(60)보다 뒤.
        const int SortingOrder = 50;

        // 막 코앞에 왔을 때의 세기. 도착할수록 1에 가까워진다.
        const float StartStrength = 0.55f;

        // 세기가 0에서 1까지 바뀌는 시간(초). 갑자기 나타나거나 사라지지 않게 한다.
        const float FadeTime = 0.8f;

        // 한 번 어두워졌다 돌아오는 시간(초).
        const float MinPulseTime = 1.5f;
        const float MaxPulseTime = 2.5f;

        // 선형 색 공간의 값과 눈에 보이는 밝기 사이의 지수.
        const float Gamma = 2.2f;

        static readonly Color EdgeColor = new Color(0.75f, 0.02f, 0.02f);

        GameConfig config;
        HeadTurn turn;
        SpriteRenderer edge;
        SpriteRenderer dim;
        float target;
        float strength;
        float pulseTime = MaxPulseTime;
        float pulseElapsed;

        public void Init(GameConfig gameConfig, Camera cam, HeadTurn headTurn)
        {
            config = gameConfig;
            turn = headTurn;
            dim = CreateScreen("Dim", ShapeFactory.Square, SortingOrder, cam);
            edge = CreateScreen("RedEdge", ShapeFactory.Vignette, SortingOrder + 1, cam);
            Stop();
        }

        /// <param name="closeness">코앞에 들어선 정도. 0이면 아직 아니고, 1이면 도착 직전</param>
        public void SetCloseness(float closeness) =>
            target = closeness > 0f ? Mathf.Lerp(StartStrength, 1f, closeness) : 0f;

        public void Stop()
        {
            target = 0f;
            strength = 0f;
            pulseElapsed = 0f;
            Show();
        }

        void Update()
        {
            strength = Mathf.MoveTowards(strength, target, Time.deltaTime / FadeTime);

            // 멈춰 있을 때는 주기를 처음으로 돌려, 다음에 밝은 상태에서 시작하게 한다.
            pulseElapsed = strength > 0f ? pulseElapsed + Time.deltaTime : 0f;
            if (pulseElapsed >= pulseTime)
            {
                pulseElapsed -= pulseTime;
                pulseTime = Random.Range(MinPulseTime, MaxPulseTime);
            }
            Show();
        }

        void Show()
        {
            // 도는 동안은 화면보다 넓게 찍으므로 가장자리가 드러나지 않게 숨긴다.
            edge.enabled = dim.enabled = strength > 0f && !turn.IsTurning;
            // 화면은 선형 색 공간에서 섞여 옅은 빛도 진해 보이므로, 눈에 보이는 세기에 맞게 줄인다.
            float red = Mathf.Pow(strength * config.DangerRedStrength, Gamma);
            edge.color = new Color(EdgeColor.r, EdgeColor.g, EdgeColor.b, red);

            float pulse = 0.5f - 0.5f * Mathf.Cos(pulseElapsed / pulseTime * Mathf.PI * 2f);
            dim.color = new Color(0f, 0f, 0f, DimAlpha(pulse * strength * config.DangerDimAmount));
        }

        // 눈에 보이는 밝기가 amount만큼 줄어드는 투명도.
        static float DimAlpha(float amount) => 1f - Mathf.Pow(1f - amount, Gamma);

        SpriteRenderer CreateScreen(string screenName, Sprite sprite, int sortingOrder, Camera cam)
        {
            var sr = new GameObject(screenName).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(transform, false);
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            CameraView.Stretch(sr, cam);
            // 앞을 보든 뒤를 보든 화면에 붙어 있게 한다.
            sr.transform.SetParent(cam.transform, true);
            return sr;
        }
    }
}

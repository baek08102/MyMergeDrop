using UnityEngine;

namespace MergeDrop
{
    /// <summary>
    /// 게임오버 장면. 촛불이 꺼지고 모든 소리가 끊긴 정적 → 어둠 속에 작은 다문 얼굴(A) →
    /// 입을 벌린 얼굴(C)이 달려들어 → 화면을 꽉 채운 채 비명과 함께 세게 떨린다. 마지막 장면에서 멈춘다.
    /// </summary>
    public class JumpScare : MonoBehaviour
    {
        // 게임 안의 모든 그림보다 앞. 얼굴은 검은 판 위다.
        const int SortingOrder = 100;

        // 장면마다의 시간(초).
        const float SilenceTime = 0.5f;
        const float SmallFaceTime = 0.3f;
        const float RushTime = 0.15f;
        const float FillTime = 0.15f;
        const float HoldTime = 1f;

        // 얼굴의 높이. 화면 높이가 1이다. 다 달려들면 이마와 턱이 화면 밖으로 넘친다.
        const float SmallHeight = 0.22f;
        const float FullHeight = 1.35f;

        // 다 달려든 얼굴의 높이 자리. 가운데가 0이고, 눈이 화면 위쪽에 오도록 조금 내린다.
        const float FullY = -0.08f;

        // 비명과 함께 흔드는 세기(들켰을 때의 배수)와 시간(초).
        const float ShakeScale = 1.6f;
        const float ShakeTime = 0.9f;

        GameConfig config;
        Camera cam;
        GameSound sound;
        CameraShake shake;
        SpriteRenderer backdrop;
        SpriteRenderer face;
        Vector3 center;
        float viewHeight;
        float elapsed;
        bool hasScreamed;

        /// <summary>재생 중인지. 마지막 장면에 도착하면 false가 된다.</summary>
        public bool IsPlaying { get; private set; }

        public void Init(GameConfig gameConfig, Camera camera, GameSound gameSound, CameraShake cameraShake)
        {
            config = gameConfig;
            cam = camera;
            sound = gameSound;
            shake = cameraShake;

            backdrop = new GameObject("Backdrop").AddComponent<SpriteRenderer>();
            backdrop.transform.SetParent(transform, false);
            backdrop.sprite = ShapeFactory.Square;
            backdrop.color = Color.black;
            backdrop.sortingOrder = SortingOrder;

            face = new GameObject("Face").AddComponent<SpriteRenderer>();
            face.transform.SetParent(transform, false);
            face.sortingOrder = SortingOrder + 1;

            Hide();
        }

        /// <summary>장면을 처음부터 튼다. 촛불을 끈다.</summary>
        public void Play(Candle candle)
        {
            if (cam == null)
                return;

            candle.PutOut();

            // 지금 화면의 한가운데에 고정해 두어, 카메라가 떨리면 얼굴도 함께 떨려 보이게 한다.
            viewHeight = cam.orthographicSize * 2f;
            center = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
            transform.position = center;
            backdrop.transform.localScale = new Vector3(viewHeight * cam.aspect * 1.5f, viewHeight * 1.5f, 1f);

            elapsed = 0f;
            hasScreamed = false;
            IsPlaying = true;
            backdrop.enabled = face.enabled = false;
        }

        public void Hide()
        {
            IsPlaying = false;
            backdrop.enabled = false;
            face.enabled = false;
        }

        // 게임 배속과 상관없이 늘 같은 속도로 재생한다.
        void Update()
        {
            if (!IsPlaying)
                return;

            elapsed += Time.unscaledDeltaTime;
            float t = elapsed - SilenceTime;
            if (t < 0f)
                return;

            backdrop.enabled = face.enabled = true;
            if (t < SmallFaceTime)
            {
                Show(config.GhostFaceFrown, SmallHeight, 0f);
                return;
            }

            t -= SmallFaceTime;
            if (t < RushTime)
            {
                // 처음엔 느리게, 끝에서 확 덮친다.
                float rush = Mathf.Pow(t / RushTime, 2f);
                Show(config.GhostFaceJaw, Mathf.Lerp(SmallHeight, FullHeight, rush), Mathf.Lerp(0f, FullY, rush));
                return;
            }

            Show(config.GhostFaceJaw, FullHeight, FullY);
            if (!hasScreamed)
            {
                hasScreamed = true;
                sound.Scare(config.GameOverSound);
                shake.Jolt(ShakeScale, ShakeTime);
            }

            if (t - RushTime >= FillTime + HoldTime)
                IsPlaying = false;
        }

        // height와 y는 화면 높이가 1이다.
        void Show(Sprite sprite, float height, float y)
        {
            face.sprite = sprite;
            if (sprite == null)
                return;

            float scale = height * viewHeight / sprite.bounds.size.y;
            face.transform.localScale = new Vector3(scale, scale, 1f);
            face.transform.localPosition = new Vector3(0f, y * viewHeight, 0f);
        }
    }
}

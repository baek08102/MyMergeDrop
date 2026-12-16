using UnityEngine;

namespace MergeDrop
{
    /// <summary>귀신이 가까울 때 카메라를 떤다. 중간에서는 가끔 살짝, 코앞에서는 거의 쉬지 않고 세게.</summary>
    public class CameraShake : MonoBehaviour
    {
        // 설정의 세기는 세로 1080 화면의 픽셀 수다.
        const float ReferenceHeight = 1080f;

        // 흔들리는 빠르기.
        const float Frequency = 14f;

        // 한 번 크게 흔드는 시간.
        const float JoltTime = 0.6f;

        GameConfig config;
        Camera cam;
        Vector3 restPosition;
        float middle;
        float close;
        float burstTime;
        float burstElapsed;
        float restLeft;
        float joltLeft;

        /// <summary>떨림 때문에 카메라가 제자리에서 벗어난 정도.</summary>
        public Vector2 Offset { get; private set; }

        public void Init(GameConfig gameConfig, Camera camera)
        {
            config = gameConfig;
            cam = camera;
            if (cam != null)
                restPosition = cam.transform.position;
        }

        /// <param name="middleness">중간 거리에 들어선 정도 (0~1). 코앞에서는 1</param>
        /// <param name="closeness">코앞에 들어선 정도 (0~1)</param>
        public void SetDistance(float middleness, float closeness)
        {
            middle = middleness;
            close = closeness;
        }

        /// <summary>거리와 상관없이 한 번 크게 흔든다.</summary>
        public void Jolt() => joltLeft = JoltTime;

        /// <summary>바로 멈추고 카메라를 제자리로 돌린다.</summary>
        public void Stop()
        {
            middle = close = 0f;
            burstTime = restLeft = joltLeft = 0f;
            MoveCamera(Vector2.zero);
        }

        void LateUpdate()
        {
            if (joltLeft > 0f)
            {
                joltLeft -= Time.deltaTime;
                Shake(config.CaughtShake * Mathf.Clamp01(joltLeft / JoltTime));
                return;
            }

            if (middle <= 0f)
            {
                if (Offset != Vector2.zero)
                    Stop();
                return;
            }

            if (burstElapsed >= burstTime)
            {
                restLeft -= Time.deltaTime;
                if (restLeft > 0f)
                {
                    MoveCamera(Vector2.zero);
                    return;
                }
                StartBurst();
            }

            burstElapsed += Time.deltaTime;
            float envelope = Mathf.Sin(Mathf.Clamp01(burstElapsed / burstTime) * Mathf.PI);
            float pixels = close > 0f
                ? config.CloseShake * Mathf.Lerp(0.5f, 1f, close)
                : config.MiddleShake * Mathf.Lerp(0.35f, 1f, middle);
            Shake(envelope * pixels);
        }

        void Shake(float pixels)
        {
            float unitsPerPixel = cam != null ? cam.orthographicSize * 2f / ReferenceHeight : 0f;

            float time = Time.time * Frequency;
            var direction = new Vector2(Noise(time, 0.3f), Noise(time, 7.7f));
            MoveCamera(Vector2.ClampMagnitude(direction, 1f) * (pixels * unitsPerPixel));
        }

        // 한 번의 떨림과, 그 뒤에 쉬는 시간을 정한다.
        void StartBurst()
        {
            burstElapsed = 0f;
            bool isClose = close > 0f;
            burstTime = isClose ? Random.Range(0.9f, 1.6f) : Random.Range(0.35f, 0.6f);
            restLeft = isClose ? Random.Range(0.05f, 0.2f) : Random.Range(1f, 3f);
        }

        // 펄린 노이즈는 0.5 근처에 몰려 있어, 세기를 다 쓰도록 넓힌다.
        static float Noise(float time, float seed) => (Mathf.PerlinNoise(time, seed) - 0.5f) * 3f;

        void MoveCamera(Vector2 offset)
        {
            Offset = offset;
            if (cam != null)
                cam.transform.position = restPosition + (Vector3)offset;
        }
    }
}
